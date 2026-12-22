using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>The item card: a turning model with its name and a line about it, or a whole scene spoken inside it.</summary>
    public partial class HUD
    {
        RectTransform cardRoot, cardView;
        CanvasGroup cardGroup;
        RawImage cardImage;
        Text cardName, cardDesc, cardHeader;
        Image cardGlow;
        int cardClosedFrame = -10;

        void BuildCard(Transform root)
        {
            cardRoot = MakeRect("ItemCard", root);
            Stretch(cardRoot);
            cardGroup = Hidden(cardRoot);
            cardRoot.gameObject.SetActive(false);

            var dim = MakeImage("Dim", cardRoot, new Color(0f, 0f, 0f, 0.72f));
            Stretch(dim.rectTransform);

            cardHeader = MakeText("Header", cardRoot, 26, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.55f));
            cardHeader.text = "새로 얻은 물건";
            Place(cardHeader.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 428), new Vector2(800, 40));

            // the viewport: the stage camera's picture, framed by two thin amber rules
            cardView = MakeRect("View", cardRoot);
            Place(cardView, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1125, 600));
            cardView.gameObject.AddComponent<RectMask2D>();
            cardImage = MakeRect("Model", cardView).gameObject.AddComponent<RawImage>();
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

            cardOk = KeyPill(cardRoot, "E", "확인");
            Pin(cardOk, new Vector2(0.5f, 0.5f), new Vector2(560, -440), new Vector2(1f, 0.5f));
            cardSkip = KeyPill(cardRoot, "Space", "넘기기");
            Pin(cardSkip, new Vector2(0.5f, 0.5f), new Vector2(560, -440), new Vector2(1f, 0.5f));
            var turn = KeyPill(cardRoot, "드래그", "돌려 보기");
            Pin(turn, new Vector2(0.5f, 0.5f), new Vector2(560 - Mathf.Max(cardOk.sizeDelta.x, cardSkip.sizeDelta.x) - 14, -440), new Vector2(1f, 0.5f));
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
            Note(text);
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
                var kb = Keyboard.current;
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
                var kb = Keyboard.current;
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
    }
}
