using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Panel for blowing the ember into a flame (<see cref="FireBlow"/>): the glow bar warming from
    /// dark red to yellow, a thin breath bar under it, the Space key and a short cue.</summary>
    public partial class HUD
    {
        RectTransform blowRoot, blowFill, blowBreath, blowKey;
        CanvasGroup blowGroup;
        Image blowFillImg, blowBreathImg;
        Text blowCue;
        const float BlowBarW = 560f;

        void BuildBlow(Transform root)
        {
            EnsureSprites();
            blowRoot = MakeRect("Blow", root);
            Place(blowRoot, new Vector2(0.5f, 0f), new Vector2(0, 300), new Vector2(900, 170));
            blowGroup = Hidden(blowRoot);
            blowGroup.blocksRaycasts = false;

            var title = MakeText("Title", blowRoot, 28, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.62f));
            title.text = "길고 가늘게 불어 넣자";
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(800, 40));

            var bg = MakeImage("Glow", blowRoot, new Color(0f, 0f, 0f, 0.6f));
            bg.sprite = capSprite;
            Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(BlowBarW + 8f, 26));
            blowFillImg = MakeImage("Fill", bg.transform, new Color(0.45f, 0.08f, 0.04f));
            blowFill = blowFillImg.rectTransform;
            Place(blowFill, new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(0, 18), new Vector2(0f, 0.5f));

            var bb = MakeImage("Breath", blowRoot, new Color(0f, 0f, 0f, 0.5f));
            bb.sprite = capSprite;
            Place(bb.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(BlowBarW * 0.5f + 6f, 10));
            blowBreathImg = MakeImage("Fill", bb.transform, new Color(0.75f, 0.85f, 0.95f, 0.85f));
            blowBreath = blowBreathImg.rectTransform;
            Place(blowBreath, new Vector2(0f, 0.5f), new Vector2(3, 0), new Vector2(0, 5), new Vector2(0f, 0.5f));
            var bl = MakeText("BreathLabel", blowRoot, 18, TextAnchor.MiddleRight, new Color(0.75f, 0.8f, 0.85f));
            bl.text = "숨";
            Place(bl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-BlowBarW * 0.25f - 30f, -18), new Vector2(40, 24));

            blowKey = KeyPill(blowRoot, "Space", "길게 눌러 불기", 22);
            Place(blowKey, new Vector2(0.5f, 0.5f), new Vector2(BlowBarW * 0.5f + 120f, 8), blowKey.sizeDelta);

            blowCue = MakeText("Cue", blowRoot, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
            Place(blowCue.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(800, 34));

            var esc = KeyPill(blowRoot, "Esc", "그만두기", 20);
            Place(esc, new Vector2(1f, 0f), new Vector2(0, 0), esc.sizeDelta, new Vector2(1f, 0f));
        }

        public void ShowBlow(bool on)
        {
            blowGroup.alpha = on ? 1f : 0f;
            if (on) SetBlow(0f, 1f, false, 0f);
        }

        /// <param name="glow">0..1</param>
        /// <param name="breath">0..1 breath left</param>
        /// <param name="choked">1 right after straining with no breath left, fading to 0</param>
        public void SetBlow(float glow, float breath, bool blowing, float choked)
        {
            blowFill.sizeDelta = new Vector2(BlowBarW * Mathf.Clamp01(glow), 18f);
            blowFillImg.color = Color.Lerp(new Color(0.45f, 0.08f, 0.04f), new Color(1f, 0.85f, 0.35f), glow);
            blowBreath.sizeDelta = new Vector2(BlowBarW * 0.5f * Mathf.Clamp01(breath), 5f);
            blowBreathImg.color = breath < 0.2f ? new Color(1f, 0.6f, 0.5f, 0.9f) : new Color(0.75f, 0.85f, 0.95f, 0.85f);
            blowKey.localScale = Vector3.one * (blowing ? 1.08f : 1f);

            if (choked > 0f) { blowCue.text = "<color=#ff9a7a>숨이 찼다. 놓고 들이마시자</color>"; return; }
            // the same order the fire shows it: smoke first, then the red glow, then flame about to come
            if (blowing)
            {
                blowCue.text = glow < 0.45f ? "연기가 피어오른다" : glow < 0.85f ? "붉은 빛이 번진다" : "<color=#a8d98c>곧 붙는다</color>";
                return;
            }
            blowCue.text = breath > 0.99f ? "Space를 길게 눌러 숨을 불어 넣자" : "숨을 고르고 다시";
        }
    }
}
