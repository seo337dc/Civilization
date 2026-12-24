using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
        Image warmFillImg, fade, frost, haze;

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
            haze = MakeImage("Haze", root, new Color(0.82f, 0.84f, 0.88f, 0f));   // the freezing blur, below 10%
            Stretch(haze.rectTransform);
            haze.raycastTarget = false;

            // subtitle
            subtitle = MakeText("Subtitle", root, 44, TextAnchor.MiddleCenter, Color.white);
            Place(subtitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1500, 120));
            subtitleGroup = Hidden(subtitle);

            // objective (top-right)
            var obj = MakeRect("Objective", root);
            Place(obj, new Vector2(1f, 1f), new Vector2(-50, -50), new Vector2(620, 260), new Vector2(1f, 1f));
            objGroup = Hidden(obj);
            objTitle = MakeText("Title", obj, 30, TextAnchor.UpperRight, new Color(1f, 0.86f, 0.62f));
            Place(objTitle.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(620, 44), new Vector2(1f, 1f));
            objBody = MakeText("Body", obj, 25, TextAnchor.UpperRight, new Color(0.92f, 0.92f, 0.92f));
            Place(objBody.rectTransform, new Vector2(1f, 1f), new Vector2(0, -50), new Vector2(620, 200), new Vector2(1f, 1f));
            objBody.lineSpacing = 1.15f;

            // warmth (top-left)
            var warm = MakeRect("Warmth", root);
            Place(warm, new Vector2(0f, 1f), new Vector2(50, -50), new Vector2(360, 70), new Vector2(0f, 1f));
            warmGroup = Hidden(warm);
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
            markerRoot = MakeRect("Markers", root);
            Stretch(markerRoot);
            BuildFocus();

            // control hint (bottom-left)
            hint = MakeText("Hint", root, 24, TextAnchor.LowerLeft, new Color(0.9f, 0.9f, 0.9f));
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(50, 40), new Vector2(1200, 40), new Vector2(0f, 0f));
            hintGroup = Hidden(hint);

            BuildBag(root);
            BuildCard(root);
            BuildScene(root);
            BuildJournal(root);
            BuildRub(root);
            BuildBlow(root);

            // fade overlay + title card on top
            fade = MakeImage("Fade", root, Color.black);
            Stretch(fade.rectTransform);

            var title = MakeRect("TitleCard", root);
            Stretch(title);
            titleGroup = Hidden(title);
            titleSmall = MakeText("Small", title, 34, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.45f));
            Place(titleSmall.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1200, 60));
            titleBig = MakeText("Big", title, 96, TextAnchor.MiddleCenter, Color.white);
            Place(titleBig.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1400, 130));

            BuildSeriesTitle(root);

            footer = MakeText("Footer", root, 28, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
            Place(footer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(1400, 160));
            footerGroup = Hidden(footer);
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

        static RectTransform MakeRect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Adds a CanvasGroup that starts out invisible.</summary>
        static CanvasGroup Hidden(Component c)
        {
            var g = c.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            return g;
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

        /// <summary>Places something that already has its size (a key pill).</summary>
        static void Pin(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2? pivot = null) => Place(rt, anchor, pos, rt.sizeDelta, pivot ?? anchor);

        // ---------------------------------------------------------------- full-screen windows (bag, record)

        bool WindowsAllowed => interactor && interactor.InputEnabled && interactor.isActiveAndEnabled && !ItemShowcase.Busy;

        /// <summary>Dimmed backdrop and a framed panel with a title. Stays off until it is opened.</summary>
        static (RectTransform root, CanvasGroup group, RectTransform panel, Text title) MakeWindow(string name, Transform parent, Vector2 size, float dim, float opacity)
        {
            var root = MakeRect(name, parent);
            Stretch(root);
            var group = Hidden(root);
            root.gameObject.SetActive(false);
            Stretch(MakeImage("Dim", root, new Color(0f, 0f, 0f, dim)).rectTransform);
            var panel = MakeImage("Panel", root, new Color(0.11f, 0.1f, 0.09f, opacity)).rectTransform;
            Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var edge = MakeImage("Edge", panel, new Color(0.83f, 0.7f, 0.5f, 0.9f));
            Place(edge.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size.x, 3), new Vector2(0.5f, 1f));
            var title = MakeText("Title", panel, 36, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.62f));
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(48, -30), new Vector2(700, 50), new Vector2(0f, 1f));
            return (root, group, panel, title);
        }

        /// <summary>Key hints along the bottom of a window.</summary>
        static void WindowKeys(RectTransform panel, string openKey, string moveKeys, float y)
        {
            var close = KeyPill(panel, openKey, "닫기");
            Pin(close, new Vector2(1f, 0f), new Vector2(-48, y));
            Pin(KeyPill(panel, "Esc", "닫기"), new Vector2(1f, 0f), new Vector2(-48 - close.sizeDelta.x - 14, y));
            Pin(KeyPill(panel, moveKeys, "고르기"), new Vector2(0f, 0f), new Vector2(48, y));
        }

        /// <summary>Whether a window should be open after this frame's keys: its own key toggles it, Esc closes it,
        /// and so does a cutscene taking over.</summary>
        static bool WindowWanted(bool open, bool canOpen, Key key)
        {
            if (open && !canOpen) return false;
            var kb = Keyboard.current;
            if (kb == null) return open;
            if (canOpen && kb[key].wasPressedThisFrame) return !open;
            return open && !kb.escapeKey.wasPressedThisFrame;
        }

        /// <summary>Fades a window toward open or closed and switches it off once it is gone. Returns <paramref name="open"/>.</summary>
        static bool FadeWindow(CanvasGroup g, bool open)
        {
            g.alpha = Mathf.MoveTowards(g.alpha, open ? 1f : 0f, Time.deltaTime * 8f);
            if (!open && g.alpha <= 0f && g.gameObject.activeSelf) g.gameObject.SetActive(false);
            return open;
        }

        // ---------------------------------------------------------------- per-frame

        void Update()
        {
            UpdateMarkers();
            UpdateBag();
            UpdateJournal();
            UpdateWarmth();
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
            float hazeTarget = statsVisible ? Mathf.InverseLerp(0.1f, 0f, n) * (0.08f + Mathf.Sin(Time.time * 1.3f) * 0.04f) : 0f;
            var h = haze.color;
            h.a = Mathf.MoveTowards(h.a, hazeTarget, Time.deltaTime * 0.25f);
            haze.color = h;
        }

        void OnDestroy() { if (bagOpen || journalOpen) UIState.Modal = false; }

        // ---------------------------------------------------------------- API

        /// <summary>How long a line stays up, as a share of the duration the script asks for (lower reads faster).</summary>
        public static float TextPace = 0.6f;

        /// <summary>Space skips the line on screen. Ignored while a window is open and on the press that closed one
        /// (Space also closes the item card).</summary>
        bool SkipPressed()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.spaceKey.wasPressedThisFrame) return false;
            int f = Time.frameCount;
            if (blowGroup && blowGroup.alpha > 0f) return false;   // Space is the breath while blowing on the ember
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
            Note(text);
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
            seriesRoot = MakeRect("SeriesTitle", root);
            Stretch(seriesRoot);
            seriesGroup = Hidden(seriesRoot);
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
