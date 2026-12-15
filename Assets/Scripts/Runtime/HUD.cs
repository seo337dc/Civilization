using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Builds the whole UI at runtime (subtitles, objective, prompt, warmth, fades, title card).</summary>
    public class HUD : MonoBehaviour
    {
        public Interactor interactor;
        public Warmth warmth;
        public bool statsVisible;

        Text subtitle, objTitle, objBody, prompt, hint, titleSmall, titleBig, footer, warmLabel;
        CanvasGroup subtitleGroup, objGroup, promptGroup, hintGroup, titleGroup, footerGroup, warmGroup;
        RectTransform holdFill, warmFill;
        GameObject holdBar;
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

            // interaction prompt (center-low)
            prompt = MakeText("Prompt", root, 30, TextAnchor.MiddleCenter, Color.white);
            Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(1400, 50));
            promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            promptGroup.alpha = 0f;
            var bar = MakeImage("HoldBar", root, new Color(0f, 0f, 0f, 0.5f));
            Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(300, 10));
            holdBar = bar.gameObject;
            var hf = MakeImage("Fill", bar.transform, new Color(1f, 0.7f, 0.35f));
            holdFill = hf.rectTransform;
            holdFill.anchorMin = Vector2.zero;
            holdFill.anchorMax = new Vector2(0f, 1f);
            holdFill.offsetMin = holdFill.offsetMax = Vector2.zero;
            holdBar.SetActive(false);

            // control hint (bottom-left)
            hint = MakeText("Hint", root, 24, TextAnchor.LowerLeft, new Color(0.9f, 0.9f, 0.9f));
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(50, 40), new Vector2(1200, 40), new Vector2(0f, 0f));
            hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;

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
            UpdatePrompt();
            UpdateWarmth();
        }

        void UpdatePrompt()
        {
            var cur = interactor ? interactor.Current : null;
            string text = cur?.GetPrompt(interactor);
            bool show = !string.IsNullOrEmpty(text);
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, show ? 1f : 0f, Time.deltaTime * 6f);
            if (!show) { holdBar.SetActive(false); return; }

            bool usable = cur.CanUse(interactor);
            prompt.text = usable
                ? $"<color=#ffcf8a><b>[E]</b></color>  {text}"
                : $"<color=#bdbdbd>{text}</color>";
            bool hold = usable && cur.HoldDuration > 0f;
            holdBar.SetActive(hold);
            if (hold) holdFill.anchorMax = new Vector2(Mathf.Clamp01(interactor.HoldProgress), 1f);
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

        // ---------------------------------------------------------------- API

        public void Say(string text, float duration = 3.5f)
        {
            queue.Enqueue((text, duration));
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
                var (text, dur) = queue.Dequeue();
                subtitle.text = text;
                yield return Fade(subtitleGroup, 1f, 0.4f);
                yield return new WaitForSeconds(dur);
                yield return Fade(subtitleGroup, 0f, 0.4f);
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

        public IEnumerator ShowFooter(string text, float seconds = 1.5f)
        {
            footer.text = text;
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
