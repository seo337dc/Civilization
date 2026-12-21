using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Story close-ups: thin letterbox bars and a dialogue column on the right. Lines stack up there instead
    /// of the bottom subtitle, older ones dimmed, so the picture stays clear on the left.</summary>
    public partial class HUD
    {
        RectTransform sceneRoot, sceneLines, barTop, barBottom;
        CanvasGroup sceneGroup;
        Text scenePlace;
        readonly List<(Text text, CanvasGroup group)> sceneTexts = new();
        static Sprite sideShade;
        bool sceneOn;

        const float SceneColW = 540f, SceneLinesH = 600f, BarH = 92f;

        public bool InScene => sceneOn;

        void BuildScene(Transform root)
        {
            if (!sideShade) sideShade = MakeSprite("SideShade", 64, (u, v) => Mathf.SmoothStep(0f, 1f, (u + 1f) * 0.5f) * 0.82f);

            sceneRoot = new GameObject("Scene", typeof(RectTransform)).GetComponent<RectTransform>();
            sceneRoot.SetParent(root, false);
            Stretch(sceneRoot);
            sceneGroup = sceneRoot.gameObject.AddComponent<CanvasGroup>();
            sceneGroup.alpha = 0f;
            sceneRoot.gameObject.SetActive(false);

            barTop = MakeImage("BarTop", sceneRoot, Color.black).rectTransform;
            barTop.anchorMin = new Vector2(0f, 1f); barTop.anchorMax = Vector2.one; barTop.pivot = new Vector2(0.5f, 1f);
            barTop.sizeDelta = new Vector2(0f, BarH); barTop.anchoredPosition = Vector2.zero;
            barBottom = MakeImage("BarBottom", sceneRoot, Color.black).rectTransform;
            barBottom.anchorMin = Vector2.zero; barBottom.anchorMax = new Vector2(1f, 0f); barBottom.pivot = new Vector2(0.5f, 0f);
            barBottom.sizeDelta = new Vector2(0f, BarH); barBottom.anchoredPosition = Vector2.zero;

            var shade = MakeImage("Shade", sceneRoot, Color.black);
            shade.sprite = sideShade;
            var srt = shade.rectTransform;
            srt.anchorMin = new Vector2(1f, 0f); srt.anchorMax = Vector2.one; srt.pivot = new Vector2(1f, 0.5f);
            srt.sizeDelta = new Vector2(860f, -2f * BarH); srt.anchoredPosition = Vector2.zero;

            var col = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            col.SetParent(sceneRoot, false);
            Place(col, new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(SceneColW, SceneLinesH + 90f), new Vector2(1f, 0.5f));
            scenePlace = MakeText("Place", col, 24, TextAnchor.UpperLeft, new Color(1f, 0.82f, 0.55f));
            Place(scenePlace.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(SceneColW, 34), new Vector2(0f, 1f));
            var rule = MakeImage("Rule", col, new Color(0.83f, 0.7f, 0.5f, 0.9f));
            Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -44f), new Vector2(56f, 3f), new Vector2(0f, 1f));
            sceneLines = new GameObject("Lines", typeof(RectTransform)).GetComponent<RectTransform>();
            sceneLines.SetParent(col, false);
            Place(sceneLines, new Vector2(0f, 1f), new Vector2(0f, -76f), new Vector2(SceneColW, SceneLinesH), new Vector2(0f, 1f));
        }

        /// <summary>Opens the close-up layout: bars slide in, the right column shows where we are.</summary>
        public void BeginScene(string place)
        {
            ClearQueue();
            foreach (var t in sceneTexts) Destroy(t.text.gameObject);
            sceneTexts.Clear();
            scenePlace.text = place;
            sceneOn = true;
            sceneRoot.gameObject.SetActive(true);
            StartCoroutine(Fade(sceneGroup, 1f, 0.5f));
        }

        public void EndScene()
        {
            sceneOn = false;
            StartCoroutine(EndSceneRoutine());
        }

        IEnumerator EndSceneRoutine()
        {
            yield return Fade(sceneGroup, 0f, 0.5f);
            if (!sceneOn) sceneRoot.gameObject.SetActive(false);
        }

        /// <summary>Adds a line to the right column and waits while it is read.</summary>
        public IEnumerator SceneSay(string text, float duration = 3.2f)
        {
            foreach (var t in sceneTexts) t.group.alpha = 0.42f;
            var line = MakeText("Line", sceneLines, 31, TextAnchor.UpperLeft, Color.white);
            line.lineSpacing = 1.2f;
            line.text = text;
            var rt = line.rectTransform;
            Place(rt, new Vector2(0f, 1f), Vector2.zero, new Vector2(SceneColW, 40f), new Vector2(0f, 1f));
            rt.sizeDelta = new Vector2(SceneColW, line.preferredHeight);
            var g = line.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            sceneTexts.Add((line, g));

            // stack from the top; the oldest lines go once the column is full
            float total = 0f;
            foreach (var t in sceneTexts) total += t.text.rectTransform.sizeDelta.y + 22f;
            while (total > SceneLinesH && sceneTexts.Count > 1)
            {
                total -= sceneTexts[0].text.rectTransform.sizeDelta.y + 22f;
                Destroy(sceneTexts[0].text.gameObject);
                sceneTexts.RemoveAt(0);
            }
            float y = 0f;
            foreach (var t in sceneTexts)
            {
                t.text.rectTransform.anchoredPosition = new Vector2(0f, -y);
                y += t.text.rectTransform.sizeDelta.y + 22f;
            }

            Vector2 end = rt.anchoredPosition, start = end + new Vector2(18f, 0f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                g.alpha = e;
                rt.anchoredPosition = Vector2.Lerp(start, end, e);
                yield return null;
            }
            g.alpha = 1f;
            rt.anchoredPosition = end;
            yield return HoldLine(duration * TextPace, () => { });
        }
    }
}
