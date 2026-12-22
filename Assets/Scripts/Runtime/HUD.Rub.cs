using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Heat bar for the fire plough stroke game (<see cref="FireRub"/>): A and D pills on either side,
    /// the bar warming from dull red to glowing orange, a small cue for a steady rhythm or a wrong stroke.</summary>
    public partial class HUD
    {
        RectTransform rubRoot, rubFill, rubA, rubD;
        CanvasGroup rubGroup;
        Image rubFillImg;
        Text rubCue;
        const float RubBarW = 560f;

        void BuildRub(Transform root)
        {
            EnsureSprites();
            rubRoot = MakeRect("Rub", root);
            Place(rubRoot, new Vector2(0.5f, 0f), new Vector2(0, 300), new Vector2(900, 150));
            rubGroup = Hidden(rubRoot);
            rubGroup.blocksRaycasts = false;

            var title = MakeText("Title", rubRoot, 28, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.62f));
            title.text = "짧게, 빠르게, 일정하게";
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(800, 40));

            var bg = MakeImage("Bar", rubRoot, new Color(0f, 0f, 0f, 0.6f));
            bg.sprite = capSprite;
            Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(RubBarW + 8f, 26));
            rubFillImg = MakeImage("Fill", bg.transform, new Color(0.55f, 0.16f, 0.08f));
            rubFill = rubFillImg.rectTransform;
            Place(rubFill, new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(0, 18), new Vector2(0f, 0.5f));

            rubA = KeyPill(rubRoot, "A", "", 22);
            Place(rubA, new Vector2(0.5f, 0.5f), new Vector2(-RubBarW * 0.5f - 40f, 0), rubA.sizeDelta);
            rubD = KeyPill(rubRoot, "D", "", 22);
            Place(rubD, new Vector2(0.5f, 0.5f), new Vector2(RubBarW * 0.5f + 40f, 0), rubD.sizeDelta);

            rubCue = MakeText("Cue", rubRoot, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
            Place(rubCue.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(800, 34));

            var esc = KeyPill(rubRoot, "Esc", "그만두기", 20);
            Place(esc, new Vector2(1f, 0f), new Vector2(0, 0), esc.sizeDelta, new Vector2(1f, 0f));
        }

        public void ShowRub(bool on)
        {
            rubGroup.alpha = on ? 1f : 0f;
            if (on) SetRub(0f, false, -1, 0f);
        }

        /// <param name="heat">0..1</param>
        /// <param name="side">last stroke: 0 = A, 1 = D, -1 none yet</param>
        /// <param name="wrong">1 right after the same side was pressed twice, fading to 0</param>
        public void SetRub(float heat, bool steady, int side, float wrong)
        {
            rubFill.sizeDelta = new Vector2(RubBarW * Mathf.Clamp01(heat), 18f);
            rubFillImg.color = Color.Lerp(new Color(0.55f, 0.16f, 0.08f), new Color(1f, 0.72f, 0.3f), heat);
            rubA.localScale = Vector3.one * (side == 0 ? 1.12f : 1f);
            rubD.localScale = Vector3.one * (side == 1 ? 1.12f : 1f);

            if (wrong > 0f) { rubCue.text = "<color=#ff9a7a>같은 쪽을 두 번 밀었다</color>"; return; }
            if (side < 0) { rubCue.text = "A와 D를 번갈아 눌러 막대를 밀자"; return; }
            rubCue.text = steady ? "<color=#a8d98c>좋아, 그 박자</color>" : (heat > 0.7f ? "연기가 짙어진다" : "");
        }
    }
}
