using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Builds the whole UI at runtime (subtitles, objective, prompt, warmth, fades, title card).</summary>
    public partial class HUD : MonoBehaviour
    {
        public Interactor interactor;
        public Warmth warmth;
        public bool statsVisible;

        Text subtitle, objTitle, objBody, hint, titleSmall, titleBig, footer, warmLabel;
        CanvasGroup subtitleGroup, objGroup, hintGroup, titleGroup, footerGroup, warmGroup;
        RectTransform warmFill;
        Image warmFillImg, fade, frost;

        readonly Queue<(string text, float dur)> queue = new();
        bool speaking;
        Coroutine hintRoutine;

        public bool IsSpeaking => speaking || queue.Count > 0;

        void Awake() => Build();

        // ---------------------------------------------------------------- build

        void Build()
        {
            var cgo = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = cgo.transform;

            frost = MakeImage("Frost", root, new Color(0.55f, 0.72f, 0.9f, 0f));
            Stretch(frost.rectTransform);

            // subtitle
            subtitle = MakeText("Subtitle", root, 44, TextAnchor.MiddleCenter, Color.white);
            Place(subtitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1500, 120));
            subtitleGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
            subtitleGroup.alpha = 0f;

            // objective (top-right)
            var obj = new GameObject("Objective", typeof(RectTransform)).GetComponent<RectTransform>();
            obj.SetParent(root, false);
            Place(obj, new Vector2(1f, 1f), new Vector2(-50, -50), new Vector2(620, 260), new Vector2(1f, 1f));
            objGroup = obj.gameObject.AddComponent<CanvasGroup>();
            objGroup.alpha = 0f;
            objTitle = MakeText("Title", obj, 30, TextAnchor.UpperRight, new Color(1f, 0.86f, 0.62f));
            Place(objTitle.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(620, 44), new Vector2(1f, 1f));
            objBody = MakeText("Body", obj, 25, TextAnchor.UpperRight, new Color(0.92f, 0.92f, 0.92f));
            Place(objBody.rectTransform, new Vector2(1f, 1f), new Vector2(0, -50), new Vector2(620, 200), new Vector2(1f, 1f));
            objBody.lineSpacing = 1.15f;

            // warmth (top-left)
            var warm = new GameObject("Warmth", typeof(RectTransform)).GetComponent<RectTransform>();
            warm.SetParent(root, false);
            Place(warm, new Vector2(0f, 1f), new Vector2(50, -50), new Vector2(360, 70), new Vector2(0f, 1f));
            warmGroup = warm.gameObject.AddComponent<CanvasGroup>();
            warmGroup.alpha = 0f;
            warmLabel = MakeText("Label", warm, 24, TextAnchor.UpperLeft, new Color(0.95f, 0.9f, 0.85f));
            warmLabel.text = "체온";
            Place(warmLabel.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(360, 34), new Vector2(0f, 1f));
            var warmBg = MakeImage("Bg", warm, new Color(0f, 0f, 0f, 0.45f));
            Place(warmBg.rectTransform, new Vector2(0f, 1f), new Vector2(0, -40), new Vector2(320, 12), new Vector2(0f, 1f));
            warmFillImg = MakeImage("Fill", warmBg.transform, new Color(1f, 0.62f, 0.3f));
            warmFill = warmFillImg.rectTransform;
            warmFill.anchorMin = Vector2.zero;
            warmFill.anchorMax = Vector2.one;
            warmFill.offsetMin = warmFill.offsetMax = Vector2.zero;

            // interaction markers: a ring over nearby interactables, name + key over the targeted one
            markerRoot = new GameObject("Markers", typeof(RectTransform)).GetComponent<RectTransform>();
            markerRoot.SetParent(root, false);
            Stretch(markerRoot);
            BuildFocus();

            // control hint (bottom-left)
            hint = MakeText("Hint", root, 24, TextAnchor.LowerLeft, new Color(0.9f, 0.9f, 0.9f));
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(50, 40), new Vector2(1200, 40), new Vector2(0f, 0f));
            hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;

            BuildBag(root);
            BuildCard(root);
            BuildScene(root);
            BuildJournal(root);

            // fade overlay + title card on top
            fade = MakeImage("Fade", root, Color.black);
            Stretch(fade.rectTransform);

            var title = new GameObject("TitleCard", typeof(RectTransform)).GetComponent<RectTransform>();
            title.SetParent(root, false);
            Stretch(title);
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            titleSmall = MakeText("Small", title, 34, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.45f));
            Place(titleSmall.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1200, 60));
            titleBig = MakeText("Big", title, 96, TextAnchor.MiddleCenter, Color.white);
            Place(titleBig.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1400, 130));

            BuildSeriesTitle(root);

            footer = MakeText("Footer", root, 28, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
            Place(footer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(1400, 160));
            footerGroup = footer.gameObject.AddComponent<CanvasGroup>();
            footerGroup.alpha = 0f;
        }

        static Text MakeText(string name, Transform parent, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = GameFont.Get();
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        static Image MakeImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // ---------------------------------------------------------------- per-frame

        void Update()
        {
            UpdateMarkers();
            UpdateBag();
            UpdateJournal();
            UpdateWarmth();
        }

        // ---------------------------------------------------------------- interaction markers

        const float DotRange = 10f, LineLen = 58f;
        RectTransform markerRoot, focus, focusRow, keyCap;
        CanvasGroup focusGroup;
        Image focusRing, focusCore, focusLine, holdRing;
        Text focusLabel, focusAction;
        readonly List<Image> dots = new();
        IInteractable focusTarget;
        float focusPop;
        Camera cam;
        static Sprite ringSprite, discSprite, capSprite, glowSprite;

        static Sprite MakeSprite(string name, int n, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(u, v)) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void EnsureSprites()
        {
            if (ringSprite) return;
            float Edge(float d, float w) => 1f - Mathf.SmoothStep(0f, 1f, d / w);
            ringSprite = MakeSprite("Ring", 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return Edge(Mathf.Abs(r - 0.84f) - 0.07f, 0.03f);
            });
            discSprite = MakeSprite("Disc", 64, (u, v) => Edge(Mathf.Sqrt(u * u + v * v) - 0.92f, 0.06f));
            glowSprite = MakeSprite("Glow", 128, (u, v) => { float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v)); return (1f - r) * (1f - r); });
            capSprite = MakeSprite("KeyCap", 96, (u, v) =>
            {
                const float rad = 0.32f;
                float qx = Mathf.Max(Mathf.Abs(u) - (0.94f - rad), 0f), qy = Mathf.Max(Mathf.Abs(v) - (0.94f - rad), 0f);
                return Edge(Mathf.Sqrt(qx * qx + qy * qy) - rad, 0.04f);
            });
        }

        void BuildFocus()
        {
            EnsureSprites();
            focus = new GameObject("Focus", typeof(RectTransform)).GetComponent<RectTransform>();
            focus.SetParent(markerRoot, false);
            focus.anchorMin = focus.anchorMax = Vector2.zero;
            focus.sizeDelta = Vector2.zero;
            focusGroup = focus.gameObject.AddComponent<CanvasGroup>();
            focusGroup.alpha = 0f;

            focusRing = MakeImage("Ring", focus, Color.white);
            focusRing.sprite = ringSprite;
            Place(focusRing.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            focusCore = MakeImage("Core", focus, Color.white);
            focusCore.sprite = discSprite;
            Place(focusCore.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9));
            focusLine = MakeImage("Line", focus, new Color(1f, 1f, 1f, 0.75f));
            Place(focusLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 15 + LineLen * 0.5f), new Vector2(2, LineLen));

            // key + action row just above the line, name above that
            focusRow = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
            focusRow.SetParent(focus, false);
            Place(focusRow, new Vector2(0.5f, 0.5f), new Vector2(0, 15 + LineLen + 26), new Vector2(0, 44));

            keyCap = new GameObject("Key", typeof(RectTransform)).GetComponent<RectTransform>();
            keyCap.SetParent(focusRow, false);
            Place(keyCap, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            holdRing = MakeImage("Hold", keyCap, new Color(1f, 0.81f, 0.54f));
            holdRing.sprite = ringSprite;
            holdRing.type = Image.Type.Filled;
            holdRing.fillMethod = Image.FillMethod.Radial360;
            holdRing.fillOrigin = (int)Image.Origin360.Top;
            holdRing.fillClockwise = true;
            Place(holdRing.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 62));
            var cap = MakeImage("Cap", keyCap, new Color(0.91f, 0.86f, 0.78f));
            cap.sprite = capSprite;
            Stretch(cap.rectTransform);
            var keyText = MakeText("E", keyCap, 24, TextAnchor.MiddleCenter, new Color(0.1f, 0.1f, 0.1f));
            keyText.text = "<b>E</b>";
            Object.Destroy(keyText.GetComponent<Shadow>());
            Stretch(keyText.rectTransform);

            focusAction = MakeText("Action", focusRow, 26, TextAnchor.MiddleLeft, new Color(0.93f, 0.93f, 0.93f));
            focusAction.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(focusAction.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 80), new Vector2(0f, 0.5f));

            focusLabel = MakeText("Label", focus, 32, TextAnchor.LowerCenter, Color.white);
            focusLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(focusLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 15 + LineLen + 52), new Vector2(10, 44), new Vector2(0.5f, 0f));
        }

        Image GetDot(int i)
        {
            while (dots.Count <= i)
            {
                var d = MakeImage("Dot", markerRoot, Color.white);
                d.sprite = ringSprite;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = Vector2.zero;
                d.rectTransform.sizeDelta = new Vector2(20, 20);
                dots.Add(d);
            }
            return dots[i];
        }

        /// <summary>Picked-up items are destroyed mid-frame; a destroyed component still compares != null as an interface.</summary>
        static bool Alive(IInteractable it) => it != null && !(it is Object o && !o);

        static Vector3 MarkerPoint(IInteractable it) =>
            it is IMarked m ? m.MarkerPoint : it.Position + Vector3.up * 0.8f;

        bool ToScreen(Vector3 world, out Vector2 screen)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            screen = sp;
            return sp.z > 0.2f && sp.x > -40f && sp.x < Screen.width + 40f && sp.y > -40f && sp.y < Screen.height + 40f;
        }

        void UpdateMarkers()
        {
            if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
            bool active = cam && interactor && interactor.InputEnabled && interactor.isActiveAndEnabled && !UIState.Modal;
            var cur = active ? interactor.Current : null;
            if (!Alive(cur)) cur = null;
            string action = cur?.GetPrompt(interactor);
            if (string.IsNullOrEmpty(action)) cur = null;

            // rings over everything nearby that can be used
            int used = 0;
            if (active)
            {
                Vector3 p = interactor.transform.position;
                foreach (var it in Interactables.All)
                {
                    if (it == cur || !Alive(it) || !it.IsAvailable) continue;
                    float dist = Vector3.Distance(p, it.Position);
                    if (dist > DotRange) continue;
                    if (!ToScreen(MarkerPoint(it), out var sp)) continue;
                    var d = GetDot(used++);
                    d.gameObject.SetActive(true);
                    d.rectTransform.position = sp;
                    float a = Mathf.InverseLerp(DotRange, DotRange - 3f, dist) * 0.75f;
                    float pulse = 1f + Mathf.Sin(Time.time * 2.2f + it.Position.x) * 0.08f;
                    d.rectTransform.localScale = Vector3.one * pulse;
                    d.color = new Color(1f, 1f, 1f, a);
                }
            }
            for (int i = used; i < dots.Count; i++) dots[i].gameObject.SetActive(false);
            UpdateWaypoints(active);

            // the targeted one: pops up at once (~0.12 s), no staged reveal
            if (cur != focusTarget) { focusTarget = cur; focusPop = 0f; }
            bool show = cur != null && ToScreen(MarkerPoint(cur), out _);
            focusGroup.alpha = Mathf.MoveTowards(focusGroup.alpha, show ? 1f : 0f, Time.deltaTime * (show ? 9f : 6f));
            if (!show) return;

            focusPop = Mathf.Min(1f, focusPop + Time.deltaTime / 0.12f);
            float e = 1f - (1f - focusPop) * (1f - focusPop);
            focus.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);

            ToScreen(MarkerPoint(cur), out var at);
            float s = focus.lossyScale.x > 0f ? focus.lossyScale.x : 1f;
            float topRoom = (15f + LineLen + 52f + 50f) * s;
            at.x = Mathf.Clamp(at.x, 160f * s, Screen.width - 160f * s);
            at.y = Mathf.Clamp(at.y, 40f * s, Screen.height - topRoom);
            focus.position = at;

            bool usable = cur.CanUse(interactor);
            string label = cur is IMarked m ? m.Label : null;
            focusLabel.text = label ?? "";
            focusLabel.color = usable ? Color.white : new Color(0.8f, 0.8f, 0.8f);
            focusAction.text = action;
            focusAction.color = usable ? new Color(0.93f, 0.93f, 0.93f) : new Color(0.72f, 0.72f, 0.72f);
            focusRing.color = usable ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            focusCore.enabled = usable;

            keyCap.gameObject.SetActive(usable);
            bool hold = usable && cur.HoldDuration > 0f;
            holdRing.enabled = hold;
            if (hold) holdRing.fillAmount = Mathf.Clamp01(interactor.HoldProgress);

            // centre the [key][gap][action] row; with no key, centre the text alone
            float w = focusAction.preferredWidth;
            float total = usable ? 40f + 14f + w : w;
            float left = -total * 0.5f;
            keyCap.anchoredPosition = new Vector2(left + 20f, 0f);
            focusAction.rectTransform.anchoredPosition = new Vector2(usable ? left + 54f : left, 0f);
            // multi-line actions (e.g. missing materials) push the name up
            float extra = Mathf.Max(0f, focusAction.preferredHeight - 34f);
            focusLabel.rectTransform.anchoredPosition = new Vector2(0f, 15f + LineLen + 52f + extra * 0.5f);
            focusLabel.enabled = !string.IsNullOrEmpty(label);
        }

        void UpdateWarmth()
        {
            warmGroup.alpha = Mathf.MoveTowards(warmGroup.alpha, statsVisible ? 1f : 0f, Time.deltaTime * 2f);
            if (!warmth) return;
            float n = warmth.Normalized;
            warmFill.anchorMax = new Vector2(n, 1f);
            warmFillImg.color = Color.Lerp(new Color(0.55f, 0.75f, 1f), new Color(1f, 0.62f, 0.3f), Mathf.InverseLerp(0.15f, 0.7f, n));
            float frostTarget = statsVisible ? Mathf.InverseLerp(0.3f, 0f, n) * 0.35f : 0f;
            var c = frost.color;
            c.a = Mathf.MoveTowards(c.a, frostTarget, Time.deltaTime * 0.3f);
            frost.color = c;
        }

        // ---------------------------------------------------------------- waypoints (story destinations)

        readonly List<(RectTransform root, Image ring, Text label)> wps = new();

        void UpdateWaypoints(bool active)
        {
            int used = 0;
            if (active)
            {
                Vector3 p = interactor.transform.position;
                foreach (var w in Waypoint.All)
                {
                    if (!w) continue;
                    Vector3 wp = w.transform.position;
                    if (!ToScreen(wp, out var sp)) continue;
                    float dist = Vector3.Distance(p, wp);
                    if (dist < 2.5f) continue;
                    while (wps.Count <= used)
                    {
                        var r = new GameObject("Waypoint", typeof(RectTransform)).GetComponent<RectTransform>();
                        r.SetParent(markerRoot, false);
                        r.anchorMin = r.anchorMax = Vector2.zero;
                        r.sizeDelta = Vector2.zero;
                        var ring = MakeImage("Ring", r, Color.white);
                        ring.sprite = ringSprite;
                        Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
                        var core = MakeImage("Core", r, new Color(1f, 0.85f, 0.6f));
                        core.sprite = discSprite;
                        Place(core.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));
                        var t = MakeText("Label", r, 22, TextAnchor.LowerCenter, new Color(1f, 0.9f, 0.75f));
                        t.horizontalOverflow = HorizontalWrapMode.Overflow;
                        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(10, 30), new Vector2(0.5f, 0f));
                        wps.Add((r, ring, t));
                    }
                    var e = wps[used++];
                    e.root.gameObject.SetActive(true);
                    e.root.position = sp;
                    float a = Mathf.InverseLerp(2.5f, 5f, dist);
                    float pulse = 1f + Mathf.Sin(Time.time * 2f) * 0.1f;
                    e.ring.rectTransform.localScale = Vector3.one * pulse;
                    e.ring.color = new Color(1f, 0.86f, 0.62f, 0.9f * a);
                    e.label.text = $"{w.label}  <size=18><color=#bdbdbd>{Mathf.RoundToInt(dist)}m</color></size>";
                    e.label.color = new Color(1f, 0.9f, 0.75f, a);
                }
            }
            for (int i = used; i < wps.Count; i++) wps[i].root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- bag window (I)

        const int BagCols = 5, BagRows = 3;
        RectTransform bagRoot, bagPill;
        CanvasGroup bagGroup, bagPillGroup;
        readonly List<(RectTransform rt, Image frame, Image icon, Text count)> slots = new();
        Text bagTitle, detailName, detailCount, detailDesc, bagEmpty;
        Image detailIcon;
        readonly List<string> bagItems = new();
        int bagSel;
        bool bagOpen;
        static readonly Dictionary<string, Sprite> icons = new();

        public bool BagOpen => bagOpen;

        /// <summary>B-style key pill: a light keycap with a dark letter, then a word.</summary>
        RectTransform KeyPill(Transform parent, string key, string word, int size = 22)
        {
            var row = new GameObject("Pill", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            var bg = MakeImage("Bg", row, new Color(0f, 0f, 0f, 0.55f));
            bg.sprite = capSprite;
            bg.type = Image.Type.Simple;
            Stretch(bg.rectTransform);
            float kw = Mathf.Max(34f, key.Length * 14f + 18f);
            var cap = MakeImage("Cap", row, new Color(0.91f, 0.86f, 0.78f));
            cap.sprite = capSprite;
            Place(cap.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(kw, 32), new Vector2(0f, 0.5f));
            var kt = MakeText("Key", cap.transform, 18, TextAnchor.MiddleCenter, new Color(0.1f, 0.1f, 0.1f));
            kt.text = $"<b>{key}</b>";
            Object.Destroy(kt.GetComponent<Shadow>());
            Stretch(kt.rectTransform);
            var wt = MakeText("Word", row, size, TextAnchor.MiddleLeft, new Color(0.93f, 0.93f, 0.93f));
            wt.text = word;
            wt.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(wt.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f + kw + 10f, 0f), new Vector2(10, 40), new Vector2(0f, 0.5f));
            row.sizeDelta = new Vector2(6f + kw + 10f + wt.preferredWidth + 16f, 44f);
            return row;
        }

        void BuildBag(Transform root)
        {
            EnsureSprites();

            // small reminder at bottom-right once the bag is ours
            bagPill = KeyPill(root, "I", "가방");
            bagPill.anchorMin = bagPill.anchorMax = new Vector2(1f, 0f);
            bagPill.pivot = new Vector2(1f, 0f);
            bagPill.anchoredPosition = new Vector2(-50, 40);
            bagPillGroup = bagPill.gameObject.AddComponent<CanvasGroup>();
            bagPillGroup.alpha = 0f;

            bagRoot = new GameObject("Bag", typeof(RectTransform)).GetComponent<RectTransform>();
            bagRoot.SetParent(root, false);
            Stretch(bagRoot);
            bagGroup = bagRoot.gameObject.AddComponent<CanvasGroup>();
            bagGroup.alpha = 0f;
            bagRoot.gameObject.SetActive(false);

            var dim = MakeImage("Dim", bagRoot, new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);

            var panel = MakeImage("Panel", bagRoot, new Color(0.11f, 0.1f, 0.09f, 0.94f)).rectTransform;
            Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 640));
            var edge = MakeImage("Edge", panel, new Color(0.83f, 0.7f, 0.5f, 0.9f));
            Place(edge.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1180, 3), new Vector2(0.5f, 1f));

            bagTitle = MakeText("Title", panel, 36, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.62f));
            Place(bagTitle.rectTransform, new Vector2(0f, 1f), new Vector2(48, -30), new Vector2(700, 50), new Vector2(0f, 1f));

            // grid
            const float cell = 118f, gap = 14f;
            var grid = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(panel, false);
            Place(grid, new Vector2(0f, 1f), new Vector2(48, -110), new Vector2(BagCols * cell + (BagCols - 1) * gap, BagRows * cell + (BagRows - 1) * gap), new Vector2(0f, 1f));
            for (int r = 0; r < BagRows; r++)
            for (int c = 0; c < BagCols; c++)
            {
                var frame = MakeImage("Slot", grid, new Color(1f, 1f, 1f, 0.06f));
                frame.sprite = capSprite;
                var rt = frame.rectTransform;
                Place(rt, new Vector2(0f, 1f), new Vector2(c * (cell + gap), -r * (cell + gap)), new Vector2(cell, cell), new Vector2(0f, 1f));
                var icon = MakeImage("Icon", rt, Color.white);
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(84, 84));
                var cnt = MakeText("Count", rt, 22, TextAnchor.LowerRight, Color.white);
                Place(cnt.rectTransform, new Vector2(1f, 0f), new Vector2(-10, 6), new Vector2(80, 30), new Vector2(1f, 0f));
                slots.Add((rt, frame, icon, cnt));
            }

            // detail column
            var detail = new GameObject("Detail", typeof(RectTransform)).GetComponent<RectTransform>();
            detail.SetParent(panel, false);
            Place(detail, new Vector2(1f, 1f), new Vector2(-48, -110), new Vector2(380, 400), new Vector2(1f, 1f));
            var dbg = MakeImage("Bg", detail, new Color(1f, 1f, 1f, 0.04f));
            dbg.sprite = capSprite;
            Stretch(dbg.rectTransform);
            detailIcon = MakeImage("Icon", detail, Color.white);
            Place(detailIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(150, 150), new Vector2(0.5f, 1f));
            detailName = MakeText("Name", detail, 32, TextAnchor.UpperLeft, Color.white);
            Place(detailName.rectTransform, new Vector2(0f, 1f), new Vector2(28, -196), new Vector2(324, 44), new Vector2(0f, 1f));
            detailCount = MakeText("Count", detail, 22, TextAnchor.UpperLeft, new Color(0.83f, 0.7f, 0.5f));
            Place(detailCount.rectTransform, new Vector2(0f, 1f), new Vector2(28, -242), new Vector2(324, 30), new Vector2(0f, 1f));
            detailDesc = MakeText("Desc", detail, 24, TextAnchor.UpperLeft, new Color(0.86f, 0.86f, 0.86f));
            detailDesc.lineSpacing = 1.2f;
            Place(detailDesc.rectTransform, new Vector2(0f, 1f), new Vector2(28, -284), new Vector2(324, 110), new Vector2(0f, 1f));
            bagEmpty = MakeText("Empty", detail, 26, TextAnchor.MiddleCenter, new Color(0.7f, 0.7f, 0.7f));
            bagEmpty.text = "아직 비어 있다.";
            Stretch(bagEmpty.rectTransform);

            // key hints along the bottom
            var close = KeyPill(panel, "I", "닫기");
            close.anchorMin = close.anchorMax = new Vector2(1f, 0f);
            close.pivot = new Vector2(1f, 0f);
            close.anchoredPosition = new Vector2(-48, 34);
            var esc = KeyPill(panel, "Esc", "닫기");
            esc.anchorMin = esc.anchorMax = new Vector2(1f, 0f);
            esc.pivot = new Vector2(1f, 0f);
            esc.anchoredPosition = new Vector2(-48 - close.sizeDelta.x - 14, 34);
            var move = KeyPill(panel, "WASD", "고르기");
            move.anchorMin = move.anchorMax = new Vector2(0f, 0f);
            move.pivot = new Vector2(0f, 0f);
            move.anchoredPosition = new Vector2(48, 34);
        }

        public void SetBagOpen(bool open)
        {
            if (open == bagOpen) return;
            bagOpen = open;
            UIState.Modal = open;
            if (!open) UIState.ClosedFrame = Time.frameCount;
            if (open)
            {
                bagRoot.gameObject.SetActive(true);
                RefreshBag();
            }
        }

        void RefreshBag()
        {
            bagItems.Clear();
            var inv = interactor ? interactor.Inventory : null;
            if (inv) bagItems.AddRange(inv.Held());
            bagSel = Mathf.Clamp(bagSel, 0, Mathf.Max(0, bagItems.Count - 1));
            bagTitle.text = $"낡은 배낭  <size=24><color=#9a9a9a>{bagItems.Count}칸 사용 중</color></size>";

            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                bool has = i < bagItems.Count;
                s.icon.enabled = has;
                s.count.text = has && inv.Count(bagItems[i]) > 1 ? $"<b>{inv.Count(bagItems[i])}</b>" : "";
                if (has) s.icon.sprite = Icon(bagItems[i]);
                bool sel = has && i == bagSel;
                s.frame.color = sel ? new Color(1f, 0.85f, 0.6f, 0.28f) : new Color(1f, 1f, 1f, has ? 0.1f : 0.05f);
                s.rt.localScale = Vector3.one * (sel ? 1.04f : 1f);
            }

            bool any = bagItems.Count > 0;
            bagEmpty.enabled = !any;
            detailIcon.enabled = detailName.enabled = detailCount.enabled = detailDesc.enabled = any;
            if (!any) return;
            string cur = bagItems[bagSel];
            detailIcon.sprite = Icon(cur);
            detailName.text = ItemIds.DisplayName(cur);
            detailCount.text = $"{inv.Count(cur)}개";
            detailDesc.text = ItemIds.Describe(cur);
        }

        void UpdateBag()
        {
            var inv = interactor ? interactor.Inventory : null;
            bool canOpen = inv && inv.HasBag && interactor.InputEnabled && interactor.isActiveAndEnabled && !ItemShowcase.Busy && !journalOpen;
            bagPillGroup.alpha = Mathf.MoveTowards(bagPillGroup.alpha, canOpen && !bagOpen ? 1f : 0f, Time.deltaTime * 3f);

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (bagOpen && !canOpen) SetBagOpen(false); // a cutscene took over
            else if (kb != null && kb.iKey.wasPressedThisFrame && (canOpen || bagOpen)) SetBagOpen(!bagOpen);
            else if (bagOpen && kb != null && kb.escapeKey.wasPressedThisFrame) SetBagOpen(false);

            bagGroup.alpha = Mathf.MoveTowards(bagGroup.alpha, bagOpen ? 1f : 0f, Time.deltaTime * 8f);
            if (!bagOpen)
            {
                if (bagGroup.alpha <= 0f && bagRoot.gameObject.activeSelf) bagRoot.gameObject.SetActive(false);
                return;
            }

            int prev = bagSel, n = bagItems.Count;
            if (kb != null && n > 0)
            {
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) bagSel = Mathf.Min(n - 1, bagSel + 1);
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) bagSel = Mathf.Max(0, bagSel - 1);
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) bagSel = Mathf.Min(n - 1, bagSel + BagCols);
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) bagSel = Mathf.Max(0, bagSel - BagCols);
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                for (int i = 0; i < n && i < slots.Count; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rt, mp, null)) bagSel = i;
            }
            if (bagSel != prev || Time.frameCount % 15 == 0) RefreshBag();
        }

        void OnDestroy() { if (bagOpen || journalOpen) UIState.Modal = false; }

        // procedural item icons (drawn once, cached)
        static Sprite Icon(string id)
        {
            if (icons.TryGetValue(id, out var s)) return s;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Icon_" + id, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = IconPixel(id, u, v);
            }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            icons[id] = s;
            return s;
        }

        static float Seg(float u, float v, float ax, float ay, float bx, float by)
        {
            float px = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float qx = px - dx * h, qy = py - dy * h;
            return Mathf.Sqrt(qx * qx + qy * qy);
        }

        static float Fill(float d, float aa = 0.025f) => 1f - Mathf.SmoothStep(0f, 1f, (d + aa) / (aa * 2f));

        static Color Over(Color under, Color c, float a)
        {
            a = Mathf.Clamp01(a) * c.a;
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return new Color(0, 0, 0, 0);
            var rgb = (new Color(c.r, c.g, c.b) * a + new Color(under.r, under.g, under.b) * under.a * (1f - a)) / outA;
            return new Color(rgb.r, rgb.g, rgb.b, outA);
        }

        static Color IconPixel(string id, float u, float v)
        {
            var o = new Color(0, 0, 0, 0);
            float shade = 0.85f + 0.15f * v;
            switch (id)
            {
                case ItemIds.Stick:
                {
                    var bark = new Color(0.55f, 0.38f, 0.22f) * shade;
                    o = Over(o, bark, Fill(Seg(u, v, -0.7f, -0.6f, 0.72f, 0.55f) - 0.09f));
                    o = Over(o, bark, Fill(Seg(u, v, 0.05f, -0.02f, 0.05f, 0.62f) - 0.055f));
                    o = Over(o, bark, Fill(Seg(u, v, -0.35f, -0.32f, -0.58f, 0.02f) - 0.045f));
                    o = Over(o, new Color(0.78f, 0.62f, 0.42f), Fill(Seg(u, v, 0.64f, 0.48f, 0.72f, 0.55f) - 0.06f));
                    break;
                }
                case ItemIds.Grass:
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float bx = -0.32f + i * 0.08f, tx = bx + Mathf.Sin(i * 2.3f) * 0.45f, ty = 0.5f + Mathf.Cos(i * 1.7f) * 0.3f;
                        var col = Color.Lerp(new Color(0.72f, 0.62f, 0.36f), new Color(0.56f, 0.5f, 0.3f), (i % 3) / 2f);
                        float t = Mathf.InverseLerp(-0.7f, ty, v);
                        o = Over(o, col * (0.8f + 0.25f * t), Fill(Seg(u, v, bx, -0.7f, tx, ty) - Mathf.Lerp(0.04f, 0.012f, t)));
                    }
                    o = Over(o, new Color(0.4f, 0.32f, 0.2f), Fill(Seg(u, v, -0.38f, -0.48f, 0.38f, -0.48f) - 0.05f));
                    break;
                }
                case ItemIds.Stone:
                {
                    float d = Mathf.Sqrt(u * u / 0.62f + (v + 0.1f) * (v + 0.1f) / 0.36f) - 1f;
                    float n = Mathf.Sin(u * 13f) * Mathf.Sin(v * 11f) * 0.05f;
                    var col = new Color(0.52f, 0.52f, 0.5f) * (0.8f + 0.3f * (v + 0.5f) - (u - 0.2f) * 0.1f + n);
                    o = Over(o, col, Fill(d * 0.5f));
                    break;
                }
                case ItemIds.Salt:
                {
                    // round-shouldered bottle with a red cap and a pale label
                    float body = Mathf.Max(Mathf.Abs(u) - 0.36f, Mathf.Abs(v + 0.2f) - 0.5f);
                    float shoulder = Mathf.Sqrt(u * u + (v - 0.28f) * (v - 0.28f)) - 0.36f;
                    float neck = Mathf.Max(Mathf.Abs(u) - 0.16f, Mathf.Abs(v - 0.62f) - 0.1f);
                    float glass = Mathf.Min(Mathf.Min(body, Mathf.Max(shoulder, -(v - 0.28f))), neck);
                    o = Over(o, new Color(0.86f, 0.88f, 0.9f) * (0.82f + 0.2f * Mathf.Cos(u * 2f)), Fill(glass));
                    o = Over(o, new Color(0.72f, 0.2f, 0.16f), Fill(Mathf.Max(Mathf.Abs(u) - 0.2f, Mathf.Abs(v - 0.78f) - 0.09f)));
                    o = Over(o, new Color(0.25f, 0.45f, 0.7f), Fill(Mathf.Max(Mathf.Abs(u) - 0.36f, Mathf.Abs(v + 0.18f) - 0.17f)));
                    o = Over(o, new Color(1f, 1f, 1f, 0.5f), Fill(Seg(u, v, -0.24f, -0.55f, -0.24f, 0.2f) - 0.03f));
                    break;
                }
                case ItemIds.Knife:
                {
                    // diagonal blade with a dark handle and rivets
                    float c = 0.7071f;
                    float a = (u + v) * c, b = (v - u) * c; // a along the knife
                    float blade = Mathf.Max(Mathf.Abs(a - 0.2f) - 0.55f, Mathf.Max(-b - 0.02f, b - Mathf.Lerp(0.2f, 0.02f, Mathf.InverseLerp(-0.3f, 0.75f, a))));
                    o = Over(o, new Color(0.78f, 0.8f, 0.82f) * (0.85f + 0.3f * b), Fill(blade));
                    o = Over(o, new Color(0.95f, 0.96f, 0.98f), Fill(Mathf.Max(Mathf.Abs(a - 0.2f) - 0.5f, Mathf.Abs(b + 0.005f) - 0.012f)));
                    float handle = Mathf.Max(Mathf.Abs(a + 0.62f) - 0.3f, Mathf.Abs(b - 0.07f) - 0.1f);
                    o = Over(o, new Color(0.18f, 0.12f, 0.09f), Fill(handle));
                    for (int i = 0; i < 2; i++)
                        o = Over(o, new Color(0.75f, 0.72f, 0.65f), Fill(Mathf.Sqrt((a + 0.74f - i * 0.24f) * (a + 0.74f - i * 0.24f) + (b - 0.07f) * (b - 0.07f)) - 0.03f));
                    break;
                }
                default:
                    o = Over(o, new Color(0.7f, 0.7f, 0.7f), Fill(Mathf.Sqrt(u * u + v * v) - 0.5f));
                    break;
            }
            return o;
        }

        // ---------------------------------------------------------------- new item card (first time an item is obtained)

        RectTransform cardRoot, cardView;
        CanvasGroup cardGroup;
        RawImage cardImage;
        Text cardName, cardDesc, cardHeader;
        Image cardGlow;

        void BuildCard(Transform root)
        {
            cardRoot = new GameObject("ItemCard", typeof(RectTransform)).GetComponent<RectTransform>();
            cardRoot.SetParent(root, false);
            Stretch(cardRoot);
            cardGroup = cardRoot.gameObject.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0f;
            cardRoot.gameObject.SetActive(false);

            var dim = MakeImage("Dim", cardRoot, new Color(0f, 0f, 0f, 0.72f));
            Stretch(dim.rectTransform);

            var header = cardHeader = MakeText("Header", cardRoot, 26, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.55f));
            header.text = "새로 얻은 물건";
            Place(header.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 428), new Vector2(800, 40));

            // the viewport: the stage camera's picture, framed by two thin amber rules
            cardView = new GameObject("View", typeof(RectTransform)).GetComponent<RectTransform>();
            cardView.SetParent(cardRoot, false);
            Place(cardView, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1125, 600));
            cardView.gameObject.AddComponent<RectMask2D>();
            cardImage = new GameObject("Model", typeof(RectTransform)).AddComponent<RawImage>();
            cardImage.transform.SetParent(cardView, false);
            cardImage.raycastTarget = false;
            Stretch(cardImage.rectTransform);
            cardGlow = MakeImage("Glow", cardView, new Color(1f, 0.85f, 0.6f, 0.06f));
            cardGlow.sprite = glowSprite;
            Place(cardGlow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 900));
            foreach (float y in new[] { 0f, 1f })
            {
                var rule = MakeImage("Rule", cardView, new Color(0.83f, 0.7f, 0.5f, 0.8f));
                Place(rule.rectTransform, new Vector2(0.5f, y), Vector2.zero, new Vector2(1125, 2), new Vector2(0.5f, y));
            }

            cardName = MakeText("Name", cardRoot, 46, TextAnchor.MiddleCenter, Color.white);
            Place(cardName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -258), new Vector2(1100, 60));
            cardDesc = MakeText("Desc", cardRoot, 27, TextAnchor.UpperCenter, new Color(0.86f, 0.86f, 0.86f));
            cardDesc.lineSpacing = 1.2f;
            Place(cardDesc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -322), new Vector2(1000, 90), new Vector2(0.5f, 1f));

            // the line being said while the director holds the card open (takes the description's place)
            cardLine = MakeText("Line", cardRoot, 30, TextAnchor.UpperCenter, Color.white);
            cardLine.lineSpacing = 1.2f;
            Place(cardLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -318), new Vector2(1100, 96), new Vector2(0.5f, 1f));
            cardLineGroup = cardLine.gameObject.AddComponent<CanvasGroup>();

            var ok = cardOk = KeyPill(cardRoot, "E", "확인");
            ok.anchorMin = ok.anchorMax = new Vector2(0.5f, 0.5f);
            ok.pivot = new Vector2(1f, 0.5f);
            ok.anchoredPosition = new Vector2(560, -440);
            var skip = cardSkip = KeyPill(cardRoot, "Space", "넘기기");
            skip.anchorMin = skip.anchorMax = new Vector2(0.5f, 0.5f);
            skip.pivot = new Vector2(1f, 0.5f);
            skip.anchoredPosition = new Vector2(560, -440);
            var turn = KeyPill(cardRoot, "드래그", "돌려 보기");
            turn.anchorMin = turn.anchorMax = new Vector2(0.5f, 0.5f);
            turn.pivot = new Vector2(1f, 0.5f);
            turn.anchoredPosition = new Vector2(560 - Mathf.Max(ok.sizeDelta.x, skip.sizeDelta.x) - 14, -440);
        }

        Text cardLine;
        CanvasGroup cardLineGroup;
        RectTransform cardOk, cardSkip;

        /// <summary>While true the item card stays open and shows the scene's lines in place of the description
        /// (see <see cref="ItemShowcase.OpenHeld"/>). Close keys do nothing until it is released.</summary>
        public bool CardHeld { get; set; }
        /// <summary>True once the card has faded in, until it starts to close.</summary>
        public bool CardShowing { get; private set; }

        void SetCardHeldLook(bool held)
        {
            cardDesc.gameObject.SetActive(!held);
            cardLine.gameObject.SetActive(held);
            cardOk.gameObject.SetActive(!held);
            cardSkip.gameObject.SetActive(held);
        }

        /// <summary>Says a line inside the open card. It goes into the transcript like any other line; Space skips it.</summary>
        public IEnumerator CardSay(string text, float duration = 3.2f)
        {
            transcript.Add(text);
            if (transcript.Count > 24) transcript.RemoveAt(0);
            cardLine.text = text;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                cardLineGroup.alpha = t / 0.18f;
                yield return null;
            }
            cardLineGroup.alpha = 1f;
            for (float t = 0f; t < duration * TextPace; t += Time.deltaTime)
            {
                yield return null;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.spaceKey.wasPressedThisFrame) break;
            }
        }

        /// <summary>Leaves a line standing in the card until something else replaces it (a choice to make).</summary>
        public void CardPrompt(string text)
        {
            cardLine.text = text;
            cardLineGroup.alpha = 1f;
        }

        /// <summary>Shows the card for one item and returns when the player closes it (E, Space, Enter or Esc).</summary>
        public IEnumerator ShowItemCard(string id, Texture view)
        {
            cardImage.texture = view;
            cardHeader.text = ItemIds.Header(id);
            cardName.text = ItemIds.DisplayName(id);
            cardDesc.text = ItemIds.Describe(id);
            cardLine.text = "";
            bool held = CardHeld;
            SetCardHeldLook(held);
            cardRoot.gameObject.SetActive(true);
            subtitle.enabled = false;   // any line still playing waits underneath
            float t0 = Time.unscaledTime;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
            {
                float e = 1f - (1f - t) * (1f - t);
                cardGroup.alpha = t;
                cardView.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
                yield return null;
            }
            cardGroup.alpha = 1f;
            cardView.localScale = Vector3.one;
            CardShowing = true;
            while (true)
            {
                yield return null;
                cardGlow.color = new Color(1f, 0.85f, 0.6f, 0.09f + Mathf.Sin(Time.unscaledTime * 1.6f) * 0.02f);
                if (held != CardHeld)
                {
                    held = CardHeld;
                    SetCardHeldLook(held);
                    if (!held) t0 = Time.unscaledTime - 0.3f;   // the description shows; a short pause before it can close
                }
                if (held) continue;
                float age = Time.unscaledTime - t0;
                if (age < 0.7f) continue;
                if (ItemShowcase.AutoClose && age > 1.6f) break;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                    break;
            }
            CardShowing = false;
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.2f)
            {
                cardGroup.alpha = t;
                yield return null;
            }
            cardGroup.alpha = 0f;
            cardRoot.gameObject.SetActive(false);
            cardClosedFrame = Time.frameCount;
            subtitle.enabled = true;
        }

        // ---------------------------------------------------------------- API

        /// <summary>How long a line stays up, as a share of the duration the script asks for (lower reads faster).</summary>
        public static float TextPace = 0.6f;

        int cardClosedFrame = -10;

        /// <summary>Space skips the line on screen. Ignored while a window is open and on the press that closed one
        /// (Space also closes the item card).</summary>
        bool SkipPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.spaceKey.wasPressedThisFrame) return false;
            int f = Time.frameCount;
            return !UIState.Modal && f > cardClosedFrame + 1 && f > UIState.ClosedFrame + 1;
        }

        /// <summary>Waits while a line is read; returns early (true) if the player skips it.</summary>
        IEnumerator HoldLine(float seconds, System.Action onSkip)
        {
            for (float t = 0f; t < seconds;)
            {
                yield return null;
                if (cardRoot.gameObject.activeSelf) continue;   // an item card covers it: the line waits
                t += Time.deltaTime;
                if (SkipPressed()) { onSkip(); yield break; }
            }
        }

        public void Say(string text, float duration = 3.5f)
        {
            queue.Enqueue((text, duration));
            transcript.Add(text);
            if (transcript.Count > 24) transcript.RemoveAt(0);
            if (!speaking) StartCoroutine(RunQueue());
        }

        /// <summary>Drops queued lines (the current line still finishes).</summary>
        public void ClearQueue() => queue.Clear();

        public IEnumerator SayAndWait(string text, float duration = 3.5f)
        {
            Say(text, duration);
            while (IsSpeaking) yield return null;
        }

        IEnumerator RunQueue()
        {
            speaking = true;
            while (queue.Count > 0)
            {
                while (cardRoot.gameObject.activeSelf) yield return null;
                if (queue.Count == 0) break;   // cleared while it waited
                var (text, dur) = queue.Dequeue();
                subtitle.text = text;
                yield return Fade(subtitleGroup, 1f, 0.25f);
                bool skipped = false;
                yield return HoldLine(dur * TextPace, () => skipped = true);
                yield return Fade(subtitleGroup, 0f, skipped ? 0.1f : 0.25f);
            }
            speaking = false;
        }

        public void SetObjective(string title, string body)
        {
            bool show = !string.IsNullOrEmpty(title);
            if (show)
            {
                objTitle.text = title;
                objBody.text = body ?? "";
            }
            StartCoroutine(Fade(objGroup, show ? 1f : 0f, 0.5f));
        }

        public void ShowHint(string text, float seconds)
        {
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = StartCoroutine(HintRoutine(text, seconds));
        }

        IEnumerator HintRoutine(string text, float seconds)
        {
            hint.text = text;
            yield return Fade(hintGroup, 1f, 0.6f);
            yield return new WaitForSeconds(seconds);
            yield return Fade(hintGroup, 0f, 1f);
        }

        public void SetFade(float alpha)
        {
            var c = fade.color;
            c.a = alpha;
            fade.color = c;
        }

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float start = fade.color.a;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetFade(Mathf.Lerp(start, alpha, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetFade(alpha);
        }

        public IEnumerator ShowTitle(string small, string big, float seconds = 1.5f)
        {
            titleSmall.text = small;
            titleBig.text = big;
            yield return Fade(titleGroup, 1f, seconds);
        }

        // ------------------------------------------------------------------ series title 「문명」

        CanvasGroup seriesGroup;
        RectTransform seriesRoot;
        public bool SeriesTitleUp => seriesGroup && seriesGroup.alpha >= 1f;

        /// <summary>The big weathered 「문명」 laid straight over the picture, with the arc name under it.</summary>
        void BuildSeriesTitle(Transform root)
        {
            seriesRoot = new GameObject("SeriesTitle", typeof(RectTransform)).GetComponent<RectTransform>();
            seriesRoot.SetParent(root, false);
            Stretch(seriesRoot);
            seriesGroup = seriesRoot.gameObject.AddComponent<CanvasGroup>();
            seriesGroup.alpha = 0f;
            seriesGroup.blocksRaycasts = false;

            var big = MakeText("Big", seriesRoot, 168, TextAnchor.MiddleCenter, new Color(0.84f, 0.84f, 0.82f, 0.86f));
            big.fontStyle = FontStyle.Bold;
            big.text = "「문명」";
            Place(big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1400, 230));
            Weather(big, 3f);

            var sub = MakeText("Sub", seriesRoot, 58, TextAnchor.MiddleCenter, new Color(0.92f, 0.86f, 0.76f, 0.92f));
            sub.fontStyle = FontStyle.Bold;
            sub.text = "남유기";
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -88), new Vector2(1000, 80));
            Weather(sub, 2f);

            var tag = MakeText("Tagline", seriesRoot, 30, TextAnchor.MiddleCenter, new Color(0.8f, 0.8f, 0.78f, 0.9f));
            tag.text = "생존을 위해 남쪽을 떠나는 여행";
            Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(1000, 50));
            Weather(tag, 1.5f);
        }

        static void Weather(Text t, float d)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.05f, 0.07f, 0.55f);
            o.effectDistance = new Vector2(d, -d);
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.5f);
            s.effectDistance = new Vector2(d * 2f, -d * 2f);
        }

        /// <summary>Fades the series title in over the scene while it settles from a slight zoom.</summary>
        public IEnumerator ShowSeriesTitle(float seconds = 2.5f)
        {
            float from = seriesGroup.alpha;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                seriesGroup.alpha = Mathf.Lerp(from, 1f, k);
                seriesRoot.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, k);
                yield return null;
            }
            seriesGroup.alpha = 1f;
            seriesRoot.localScale = Vector3.one;
        }

        public IEnumerator ShowFooter(string text, float seconds = 1.5f, float y = -180f)
        {
            footer.text = text;
            footer.rectTransform.anchoredPosition = new Vector2(0f, y);
            yield return Fade(footerGroup, 1f, seconds);
        }

        static IEnumerator Fade(CanvasGroup g, float to, float seconds)
        {
            float from = g.alpha;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            g.alpha = to;
        }
    }
}
