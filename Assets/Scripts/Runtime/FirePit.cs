using System;
using UnityEngine;

namespace Civ
{
    /// <summary>The EP.1 fire, step by step:
    /// ring the stones and stack the sticks (Built) → cut a groove in the fireboard with the knife (Carved) →
    /// rub once the long, slow way and fail, then rub in short quick strokes (<see cref="FireRub"/>) until a red
    /// ember shows in the dust (Ember) → move it into a nest of dry grass and blow on it (<see cref="FireBlow"/>, Nest)
    /// → the grass bursts into flame under the sticks (Flame) → thin twigs first (Kindled) → thick sticks (Lit).
    /// Left alone, the burning grass dies back to a glow and has to be blown on again.
    /// Each stage has its own look, where the work is: black dust piling up at the end of the groove with a thin
    /// wisp (rubbing) → a red point breathing in the dust (ember) → white smoke out of the grass and no fire (early
    /// blowing) → a red glow spreading through the grass as it chars (late blowing) → the burning tuft tucked under
    /// the sticks, small quick flames and a lot of smoke (grass flame) → the twigs catch (kindled) → a real fire (lit).</summary>
    public class FirePit : MonoBehaviour, IInteractable, IMarked
    {
        public enum State { Empty, Built, Carved, Ember, Nest, Flame, Kindled, Lit }

        public int needSticks = 5, needGrass = 3, needStones = 3;
        public float carveSeconds = 2.5f, igniteSeconds = 4.5f, warmRadius = 5.5f, litIntensity = 4.5f;
        public float moveEmberSeconds = 1.6f, thinSeconds = 1.2f, thickSeconds = 1.8f;
        [Tooltip("How long the burning grass lasts before it has to be fed twigs.")]
        public float flameSeconds = 16f;
        public GameObject marker, builtVisual;
        [Tooltip("Dark strip on the fireboard; its X scale grows from 0 to grooveLength while carving.")]
        public Transform groove;
        public float grooveLength = 0.42f;
        [Tooltip("The plough stick, shown once the groove is cut.")]
        public GameObject plough;
        [Tooltip("The red point in the dust at the end of the groove.")]
        public GameObject ember;
        [Tooltip("The fist of dry grass the ember goes into; its glow and light follow the blowing.")]
        public GameObject nest;
        public Transform nestGlow;
        public Light nestLight;
        [Tooltip("Thin twigs laid on once the grass burns.")]
        public GameObject kindling;
        public ParticleSystem smoke, fire, embers;
        [Tooltip("Thin smoke at the end of the groove while rubbing and from the ember.")]
        public ParticleSystem wisp;
        [Tooltip("Smoke and small flames out of the grass nest itself.")]
        public ParticleSystem nestSmoke, nestFlame;
        [Tooltip("The black dust heap (grows while rubbing) and the red point in it.")]
        public Transform emberDust, emberGlow;
        public Light emberLight;
        [Tooltip("Where the burning tuft ends up, under the stacked sticks (local to the nest's parent).")]
        public Vector3 tuckedNest = new Vector3(0f, 0.05f, 0f);
        public Light fireLight;
        public ProceduralAudio sound;
        public FireRub rub;
        public FireBlow blow;
        [Tooltip("The close-up work view the fire tasks cut to.")]
        public FireBench bench;

        public State CurrentState { get; private set; } = State.Empty;
        /// <summary>True after the first, failed attempt: from then on E starts the stroke mini game.</summary>
        public bool Learned { get; private set; }
        /// <summary>The grass flame died back: the glow is in the pit now, not in the nest.</summary>
        public bool Smouldering { get; private set; }
        public event Action<State> StateChanged;
        public event Action FirstRubFailed, FlameDying, BurnedDown;
        public static FirePit Instance { get; private set; }

        float flameLeft, dustPile, glowNow;
        bool warnedDying;
        Renderer[] grass;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color DryGrass = new Color(0.66f, 0.55f, 0.3f), CharredGrass = new Color(0.42f, 0.16f, 0.05f), AshGrass = new Color(0.16f, 0.13f, 0.12f);

        void Awake()
        {
            Instance = this;
            if (builtVisual) builtVisual.SetActive(false);
            if (plough) plough.SetActive(false);
            if (ember) ember.SetActive(false);
            if (nest) nest.SetActive(false);
            if (kindling) kindling.SetActive(false);
            SetGroove(0f);
            SetRate(smoke, 0f);
            SetRate(fire, 0f);
            SetRate(embers, 0f);
            SetRate(wisp, 0f);
            SetRate(nestSmoke, 0f);
            SetRate(nestFlame, 0f);
            mpb = new MaterialPropertyBlock();
            if (nest)
            {
                var all = nest.GetComponentsInChildren<Renderer>(true);
                grass = System.Array.FindAll(all, r => !(r is ParticleSystemRenderer) && (!nestGlow || r.transform != nestGlow));
            }
            if (fireLight)
            {
                fireLight.intensity = 0f;
                var f = fireLight.GetComponent<FireFlicker>();
                if (f) f.enabled = false;
            }
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        bool Busy => (rub && rub.Running) || (blow && blow.Running);
        public bool IsAvailable => CurrentState != State.Lit && !Busy;
        public float InteractRange => 3f;
        public Vector3 Position => transform.position;

        public float HoldDuration => CurrentState switch
        {
            State.Built => carveSeconds,
            State.Carved => Learned ? 0f : igniteSeconds,
            State.Ember => moveEmberSeconds,
            State.Flame => thinSeconds,
            State.Kindled => thickSeconds,
            _ => 0f,
        };

        public bool HasMaterials(Inventory inv) =>
            inv.Has(ItemIds.Stick, needSticks) && inv.Has(ItemIds.Grass, needGrass) && inv.Has(ItemIds.Stone, needStones);

        public bool CanUse(Interactor who) => CurrentState switch
        {
            State.Empty => HasMaterials(who.Inventory),
            State.Built => who.Inventory.Has(ItemIds.Knife, 1),
            State.Lit => false,
            _ => !Busy,
        };

        public string Label => "모닥불 자리";
        public Vector3 MarkerPoint => transform.position + Vector3.up * 1.0f;

        public string GetPrompt(Interactor who)
        {
            switch (CurrentState)
            {
                case State.Built:
                    return who.Inventory.Has(ItemIds.Knife, 1) ? "칼로 밑판에 홈 파기" : "홈을 팔 칼이 없다";
                case State.Carved:
                    return Learned ? "다시 비비기" : "나무 비비기";
                case State.Ember:
                    return "불씨를 마른 풀로 옮기기";
                case State.Nest:
                    return "다시 불어 넣기";
                case State.Flame:
                    return "가는 가지부터 올리기";
                case State.Kindled:
                    return "굵은 가지 올리기";
                case State.Empty:
                    if (CanUse(who)) return "돌을 두르고 나뭇가지 쌓기";
                    var inv = who.Inventory;
                    return $"재료가 모자란다\n(나뭇가지 {inv.Count(ItemIds.Stick)}/{needSticks} · " +
                           $"마른 풀 {inv.Count(ItemIds.Grass)}/{needGrass} · 돌 {inv.Count(ItemIds.Stone)}/{needStones})";
            }
            return "";
        }

        public void Interact(Interactor who)
        {
            switch (CurrentState)
            {
                case State.Empty when HasMaterials(who.Inventory):
                    who.Inventory.Remove(ItemIds.Stick, needSticks);
                    who.Inventory.Remove(ItemIds.Grass, needGrass);
                    who.Inventory.Remove(ItemIds.Stone, needStones);
                    if (marker) marker.SetActive(false);
                    if (builtVisual) builtVisual.SetActive(true);
                    SetState(State.Built);
                    break;

                case State.Built:
                    SetGroove(1f);
                    if (plough) plough.SetActive(true);
                    SetState(State.Carved);
                    break;

                case State.Carved when !Learned:
                    // the long, slow push only warms the wood: a wisp of smoke and then nothing
                    Learned = true;
                    SetRate(wisp, 0f);
                    if (sound) sound.fireVolume = 0f;
                    FirstRubFailed?.Invoke();
                    break;

                case State.Carved when rub && !rub.Running:
                    rub.Begin(this);
                    break;

                case State.Ember:
                    // tip the ember off the board into the grass, then blow straight away
                    if (ember) ember.SetActive(false);
                    SetRate(wisp, 0f);
                    if (emberLight) emberLight.intensity = 0f;
                    if (nest) nest.SetActive(true);
                    SetGrassTint(DryGrass);
                    SetBlowGlow(0.15f, false);
                    SetState(State.Nest);
                    StartBlow(15f);
                    break;

                case State.Nest:
                    StartBlow(Smouldering ? 10f : 15f);
                    break;

                case State.Flame:
                    // the twigs catch from the grass: the main fire takes over and the tuft burns away under it
                    if (kindling) kindling.SetActive(true);
                    SetRate(nestFlame, 0f);
                    SetRate(nestSmoke, 0f);
                    if (nest) nest.SetActive(false);
                    if (nestLight) nestLight.intensity = 0f;
                    SetFlame(0.55f);
                    SetState(State.Kindled);
                    break;

                case State.Kindled:
                    Ignite();
                    break;
            }
        }

        void StartBlow(float glow)
        {
            if (!blow || blow.Running) return;
            Vector3 spot = Smouldering || !nest ? transform.position : nest.transform.position;
            blow.Begin(this, spot, glow);
        }

        public void SetHoldProgress(float t)
        {
            if (CurrentState == State.Built) SetGroove(t);
            else if (CurrentState == State.Carved && !Learned)
            {
                // never gets past a thin wisp, and only a pinch of dust
                ShowDust(Mathf.Min(t, 0.5f) * 0.4f);
                SetRate(wisp, Mathf.Min(t, 0.5f) * 6f);
                if (sound) sound.fireVolume = Mathf.Min(t, 0.5f) * 0.12f;
            }
        }

        /// <summary>Visuals while the stroke game runs: 0 cold … 1 about to catch.</summary>
        public void SetRubHeat(float h)
        {
            // the dust heap only grows; the wisp starts once the wood is hot and thickens toward the ember
            ShowDust(Mathf.Max(dustPile, 0.3f + h * 0.7f));
            SetRate(wisp, h < 0.3f ? 0f : (h - 0.3f) * 45f);
            if (emberLight) emberLight.intensity = h > 0.85f ? (h - 0.85f) * 1.2f : 0f;
            if (sound) sound.fireVolume = h * 0.3f;
        }

        /// <summary>Called by <see cref="FireRub"/> when the heat bar fills: a red point in the black dust, no flame.</summary>
        public void RubDone()
        {
            if (CurrentState != State.Carved) return;
            ShowDust(1f);
            if (emberGlow) emberGlow.gameObject.SetActive(true);
            SetRate(wisp, 2.5f);
            if (sound) sound.fireVolume = 0.05f;
            SetState(State.Ember);
        }

        /// <summary>Visuals while blowing: 0 a dull point … 1 about to flare.
        /// Below 0.45 it is only smoke out of the grass, thicker the more it gets; past that a red glow spreads and
        /// the grass chars; near the end little tongues of flame peek out.</summary>
        public void SetBlowGlow(float g, bool blowing)
        {
            glowNow = g;
            float lift = blowing ? 1.2f : 1f;
            float red = Mathf.InverseLerp(0.45f, 0.9f, g);
            if (nestGlow) nestGlow.localScale = Vector3.one * (red > 0f ? Mathf.Lerp(0.03f, 0.12f, red) * lift : 0.001f);
            if (nestLight) nestLight.intensity = red * 0.9f * lift;
            SetGrassTint(Smouldering ? Color.Lerp(AshGrass, CharredGrass, red) : Color.Lerp(DryGrass, CharredGrass, red));
            SetRate(nestSmoke, (Smouldering ? 1f : 3f) + g * 36f * (blowing ? 1.3f : 1f));
            SetRate(nestFlame, g > 0.85f ? (g - 0.85f) * 50f : 0f);
            if (Smouldering) SetRate(embers, red * 5f);
            if (sound) sound.fireVolume = 0.04f + g * 0.2f;
        }

        /// <summary>Called by <see cref="FireBlow"/>: the grass catches and he tucks it under the stacked sticks.</summary>
        public void BlowDone()
        {
            if (CurrentState != State.Nest) return;
            bool wasSmouldering = Smouldering;
            Smouldering = false;
            flameLeft = flameSeconds;
            warnedDying = false;
            SetRate(embers, 0f);
            SetGrassFlame(1f);
            if (!wasSmouldering) StartCoroutine(TuckNest());
            SetState(State.Flame);
        }

        /// <summary>The burning tuft goes in under the sticks in a short arc.</summary>
        System.Collections.IEnumerator TuckNest()
        {
            if (!nest) yield break;
            var t = nest.transform;
            Vector3 from = t.localPosition;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.8f)
            {
                float e = Mathf.SmoothStep(0f, 1f, k);
                t.localPosition = Vector3.Lerp(from, tuckedNest, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.12f;
                yield return null;
            }
            t.localPosition = tuckedNest;
        }

        /// <summary>The burning grass under the sticks, 0 out … 1 fresh: small quick flames and a lot of smoke.</summary>
        void SetGrassFlame(float k)
        {
            SetRate(nestFlame, 45f * k);
            SetRate(nestSmoke, 10f + 22f * k);
            if (nestGlow) nestGlow.localScale = Vector3.one * Mathf.Lerp(0.03f, 0.1f, k);
            if (nestLight) nestLight.intensity = 0f;
            SetGrassTint(Color.Lerp(AshGrass, CharredGrass, k));
            if (fireLight)
            {
                var fl = fireLight.GetComponent<FireFlicker>();
                if (fl) { fl.baseIntensity = litIntensity * 0.3f * k; fl.enabled = k > 0f; }
                else fireLight.intensity = litIntensity * 0.3f * k;
            }
            if (sound) sound.fireVolume = Mathf.Lerp(0.05f, 0.3f, k);
        }

        /// <summary>The black dust heap at the end of the groove: 0 none … 1 a full pinch.</summary>
        void ShowDust(float amount)
        {
            dustPile = Mathf.Clamp01(amount);
            if (ember && !ember.activeSelf && dustPile > 0f)
            {
                ember.SetActive(true);
                if (emberGlow) emberGlow.gameObject.SetActive(false);
            }
            if (emberDust) emberDust.localScale = new Vector3(0.07f, 0.025f, 0.06f) * Mathf.Lerp(0.15f, 1f, dustPile);
        }

        void SetGrassTint(Color c)
        {
            if (grass == null || mpb == null) return;
            mpb.SetColor(BaseColor, c);
            foreach (var r in grass) if (r) r.SetPropertyBlock(mpb);
        }

        void Update()
        {
            if (CurrentState == State.Ember)
            {
                // the ember breathes: brighter, dimmer, never steady
                float b = 0.65f + 0.35f * Mathf.Sin(Time.time * 2.3f) + (Mathf.PerlinNoise(Time.time * 3f, 0.3f) - 0.5f) * 0.3f;
                if (emberGlow) emberGlow.localScale = new Vector3(0.022f, 0.016f, 0.022f) * Mathf.Lerp(0.75f, 1.25f, b);
                if (emberLight) emberLight.intensity = 0.35f * b;
                return;
            }
            if (CurrentState != State.Flame) return;
            flameLeft -= Time.deltaTime;
            // the grass burns fast: the last few seconds it shrinks back
            float k = Mathf.Clamp01(flameLeft / 6f);
            SetGrassFlame(Mathf.Max(0.12f, k));
            if (!warnedDying && flameLeft < 6f) { warnedDying = true; FlameDying?.Invoke(); }
            if (flameLeft > 0f) return;

            // burned down to a glow in the ash
            SetGrassFlame(0f);
            Smouldering = true;
            SetBlowGlow(0.1f, false);
            SetState(State.Nest);
            BurnedDown?.Invoke();
        }

        /// <summary>A small fire, 0 out … 1 full.</summary>
        void SetFlame(float f)
        {
            SetRate(fire, 48f * f);
            SetRate(embers, 9f * f);
            SetRate(smoke, 4f + 10f * f);
            if (fireLight)
            {
                var fl = fireLight.GetComponent<FireFlicker>();
                if (fl) { fl.baseIntensity = litIntensity * f; fl.enabled = true; }
                else fireLight.intensity = litIntensity * f;
            }
            if (sound) sound.fireVolume = Mathf.Lerp(0.15f, 1f, f);
        }

        void SetGroove(float t)
        {
            if (!groove) return;
            var s = groove.localScale;
            s.x = Mathf.Max(0.001f, grooveLength * Mathf.Clamp01(t));
            groove.localScale = s;
        }

        void SetState(State s)
        {
            CurrentState = s;
            StateChanged?.Invoke(s);
        }

        void Ignite()
        {
            SetRate(nestFlame, 0f);
            SetRate(nestSmoke, 0f);
            SetFlame(1f);
            SetRate(smoke, 7f);
            SetState(State.Lit);
        }

        /// <summary>Rain on the fire at the end: it shrinks and hisses but holds.</summary>
        public void Douse(float k)
        {
            if (CurrentState != State.Lit) return;
            SetFlame(Mathf.Lerp(1f, 0.55f, k));
            SetRate(smoke, 7f + 14f * k);
        }

        public static bool IsWarmAt(Vector3 p)
        {
            var fp = Instance;
            if (fp == null || fp.CurrentState != State.Lit) return false;
            Vector3 d = p - fp.transform.position;
            d.y = 0f;
            return d.sqrMagnitude < fp.warmRadius * fp.warmRadius;
        }

        static void SetRate(ParticleSystem ps, float rate)
        {
            if (!ps) return;
            var e = ps.emission;
            e.rateOverTime = rate;
            if (rate > 0f && !ps.isPlaying) ps.Play();
        }
    }
}
