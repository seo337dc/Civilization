using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Civ
{
    /// <summary>The first time the hero gets an item, the game stops for a moment and shows it whole: a slowly turning
    /// model on a dark card with its name and a line about it. The models sit on a hidden stage far below the map,
    /// on their own layer, filmed by a camera that renders into the HUD.</summary>
    public class ItemShowcase : MonoBehaviour
    {
        public const int Layer = 31;

        public HUD hud;
        public Interactor interactor;
        public Camera stageCam;
        public Transform pivot;

        public static ItemShowcase Instance { get; private set; }
        /// <summary>True from the moment an item is queued until its card is closed.</summary>
        public static bool Busy { get; private set; }
        /// <summary>Autotest: close each card by itself.</summary>
        public static bool AutoClose;

        readonly Queue<string> queue = new();
        readonly HashSet<string> seen = new();
        RenderTexture rt;
        bool running, dragging;
        float yaw, pitch, spin;

        void Awake() => Instance = this;

        void Start()
        {
            var main = Camera.main;
            if (main) main.cullingMask &= ~(1 << Layer);
            if (stageCam)
            {
                stageCam.cullingMask = 1 << Layer;
                stageCam.enabled = false;
                var data = stageCam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
            }
            if (pivot) foreach (Transform c in pivot) c.gameObject.SetActive(false);
            if (interactor && interactor.Inventory)
            {
                foreach (var id in interactor.Inventory.Held()) seen.Add(id);
                interactor.Inventory.Changed += OnChanged;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Busy = false; }
            if (running) UIState.Modal = false;
            if (interactor && interactor.Inventory) interactor.Inventory.Changed -= OnChanged;
            if (rt) rt.Release();
        }

        void OnChanged(string id, int count)
        {
            if (count > 0 && seen.Add(id)) Enqueue(id);
        }

        public void Enqueue(string id)
        {
            seen.Add(id);
            if (!pivot || !pivot.Find(id)) return;
            queue.Enqueue(id);
            Busy = true;
            if (!running) StartCoroutine(Run());
        }

        /// <summary>Show an item that does not go into the bag (the bag itself) and wait until the card is closed.</summary>
        public static IEnumerator Present(string id)
        {
            if (!Instance) yield break;
            Instance.Enqueue(id);
            yield return WaitIdle();
        }

        public static IEnumerator WaitIdle()
        {
            while (Busy) yield return null;
        }

        /// <summary>Opens the card for an item and keeps it open: the scene's lines then play inside it
        /// (<see cref="HUD.CardSay"/>) until <see cref="Release"/>. Returns once the card is on screen.</summary>
        public static IEnumerator OpenHeld(string id)
        {
            var s = Instance;
            if (!s || !s.hud || !s.pivot || !s.pivot.Find(id)) yield break;
            s.hud.CardHeld = true;
            s.Enqueue(id);
            while (Busy && !s.hud.CardShowing) yield return null;
        }

        /// <summary>Lets the held card show its description and be closed, and waits until it is.</summary>
        public static IEnumerator Release()
        {
            if (Instance && Instance.hud) Instance.hud.CardHeld = false;
            yield return WaitIdle();
        }

        // ------------------------------------------------------------ the record
        // Every first find also becomes a page in the record: the picture of the model as the card shows it, and
        // the lines spoken around it (HUD keeps them since the scene began). When the lines come after the card
        // (the backpack), the director defers the page and calls RecordNow once they have been said.

        readonly HashSet<string> deferred = new();
        readonly Dictionary<string, Texture2D> pending = new();

        public static void DeferRecord(string id) { if (Instance) Instance.deferred.Add(id); }

        public static void RecordNow(string id)
        {
            if (!Instance || !Instance.pending.TryGetValue(id, out var pic)) return;
            Instance.pending.Remove(id);
            Instance.deferred.Remove(id);
            Instance.Record(id, pic);
        }

        void Record(string id, Texture2D picture)
        {
            var lines = hud ? hud.TakeTranscript() : new List<string>();
            lines.Add($"<color=#a8a8a8>{ItemIds.Describe(id)}</color>");
            Journal.Add("item_" + id, ItemIds.DisplayName(id), ItemIds.Header(id), lines, picture);
        }

        IEnumerator Run()
        {
            running = true;
            UIState.Modal = true;
            if (!rt)
            {
                rt = new RenderTexture(1500, 800, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "ItemShowcaseRT" };
                rt.Create();
            }
            stageCam.targetTexture = rt;
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                var item = pivot.Find(id);
                if (!item) continue;
                item.gameObject.SetActive(true);
                Frame(item);
                yaw = -25f; pitch = 0f; spin = 0f;
                pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var picture = Journal.Capture(stageCam);
                stageCam.targetTexture = rt;
                stageCam.enabled = true;
                current = id;
                bool cardDone = false;
                StartCoroutine(ShowCard(id, () => cardDone = true));
                // lines handed over with SayInCard (they arrive in the same frame as the pickup) play inside the card
                yield return null;
                if (cardLines.TryGetValue(id, out var lines))
                {
                    cardLines.Remove(id);
                    hud.CardHeld = true;
                    while (!hud.CardShowing && !cardDone) yield return null;
                    foreach (var (text, dur) in lines) yield return hud.CardSay(text, dur);
                    hud.CardHeld = false;
                }
                while (!cardDone) yield return null;
                current = null;
                if (cardLines.TryGetValue(id, out var late))   // came in too late for the card: say them normally
                {
                    cardLines.Remove(id);
                    foreach (var (text, dur) in late) hud.Say(text, dur);
                }
                item.gameObject.SetActive(false);
                if (deferred.Contains(id)) pending[id] = picture;
                else Record(id, picture);
            }
            stageCam.enabled = false;
            UIState.Modal = false;
            UIState.ClosedFrame = Time.frameCount;
            running = false;
            Busy = false;
        }

        IEnumerator ShowCard(string id, System.Action done)
        {
            yield return hud.ShowItemCard(id, rt);
            done();
        }

        string current;
        readonly Dictionary<string, List<(string, float)>> cardLines = new();

        /// <summary>A line about an item that has just been picked up: said inside its card if the card is coming
        /// up (or is up), otherwise as an ordinary subtitle.</summary>
        public static void SayInCard(string id, string text, float duration = 3f)
        {
            var s = Instance;
            // (the bag may tell the quest before it tells us: an unseen item with a model is about to get its card)
            bool coming = s && s.pivot && !s.seen.Contains(id) && s.pivot.Find(id);
            if (s && s.hud && (s.current == id || s.queue.Contains(id) || coming))
            {
                if (!s.cardLines.TryGetValue(id, out var list)) s.cardLines[id] = list = new List<(string, float)>();
                list.Add((text, duration));
                return;
            }
            if (s && s.hud) s.hud.Say(text, duration);
        }

        /// <summary>Points the stage camera so the whole model fits, with some air around it.</summary>
        void Frame(Transform item)
        {
            var rs = item.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float radius = Mathf.Max(0.05f, b.extents.magnitude);
            float halfFov = stageCam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float dist = radius / Mathf.Sin(halfFov) * 0.92f;
            stageCam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 2f);
            stageCam.farClipPlane = dist + radius * 3f;
            var c = pivot.position;
            stageCam.transform.position = c + new Vector3(0f, radius * 0.25f, -dist);
            stageCam.transform.LookAt(c);
        }

        void Update()
        {
            if (!running || !pivot) return;
            float dt = Time.unscaledDeltaTime;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            float input = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input += 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input -= 1f;
            }
            dragging = mouse != null && mouse.leftButton.isPressed;
            if (dragging)
            {
                var d = mouse.delta.ReadValue();
                yaw -= d.x * 0.35f;
                pitch = Mathf.Clamp(pitch + d.y * 0.25f, -40f, 40f);
                spin = 0f;
            }
            else if (input != 0f) { yaw += input * 120f * dt; spin = 0f; }
            else
            {
                spin = Mathf.MoveTowards(spin, 22f, dt * 30f);     // eases back into a slow turn
                yaw += spin * dt;
                pitch = Mathf.MoveTowards(pitch, 0f, dt * 15f);
            }
            pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
