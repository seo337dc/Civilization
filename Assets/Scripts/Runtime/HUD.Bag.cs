using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>The bag window (I): a grid of what he carries and the details of the chosen item.</summary>
    public partial class HUD
    {
        const int BagCols = 5, BagRows = 3;
        RectTransform bagRoot, bagPill;
        CanvasGroup bagGroup, bagPillGroup;
        readonly List<(RectTransform rt, Image frame, Image icon, Text count)> slots = new();
        Text bagTitle, detailName, detailCount, detailDesc, bagEmpty;
        Image detailIcon;
        readonly List<string> bagItems = new();
        int bagSel;
        bool bagOpen;

        /// <summary>B-style key pill: a light keycap with a dark letter, then a word.</summary>
        static RectTransform KeyPill(Transform parent, string key, string word, int size = 22)
        {
            var row = MakeRect("Pill", parent);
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
            Pin(bagPill, new Vector2(1f, 0f), new Vector2(-50, 40));
            bagPillGroup = Hidden(bagPill);

            RectTransform panel;
            (bagRoot, bagGroup, panel, bagTitle) = MakeWindow("Bag", root, new Vector2(1180, 640), 0.55f, 0.94f);

            // grid
            const float cell = 118f, gap = 14f;
            var grid = MakeRect("Grid", panel);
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
            var detail = MakeRect("Detail", panel);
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

            WindowKeys(panel, "I", "WASD", 34);
        }

        public void SetBagOpen(bool open)
        {
            if (open == bagOpen) return;
            bagOpen = open;
            UIState.SetModal(open);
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
            bool canOpen = inv && inv.HasBag && WindowsAllowed && !journalOpen;
            bagPillGroup.alpha = Mathf.MoveTowards(bagPillGroup.alpha, canOpen && !bagOpen ? 1f : 0f, Time.deltaTime * 3f);
            SetBagOpen(WindowWanted(bagOpen, canOpen, Key.I));
            if (!FadeWindow(bagGroup, bagOpen)) return;

            int prev = bagSel, n = bagItems.Count;
            if (n > 0)
            {
                if (Arrows.RightPressed) bagSel = Mathf.Min(n - 1, bagSel + 1);
                if (Arrows.LeftPressed) bagSel = Mathf.Max(0, bagSel - 1);
                if (Arrows.DownPressed) bagSel = Mathf.Min(n - 1, bagSel + BagCols);
                if (Arrows.UpPressed) bagSel = Mathf.Max(0, bagSel - BagCols);
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                for (int i = 0; i < n && i < slots.Count; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rt, mp, null)) bagSel = i;
            }
            if (bagSel != prev || Time.frameCount % 15 == 0) RefreshBag();
        }
    }
}
