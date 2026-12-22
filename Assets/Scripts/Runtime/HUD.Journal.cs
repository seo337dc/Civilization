using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>The record window (J): pages on the left, the captured picture and the lines of the chosen page on the
    /// right. Same look as the bag window. A small "기록에 남겼다" pill pops up whenever a page is added.</summary>
    public partial class HUD
    {
        RectTransform jRoot, jPill, jToast;
        CanvasGroup jGroup, jPillGroup, jToastGroup;
        Text jTitle, jPlace, jLines, jEmpty;
        RawImage jPicture;
        Image jFrame;
        readonly List<(RectTransform rt, Image bg, Text title, Text place)> jRows = new();
        int jSel, jSeen;
        float jToastUntil;
        bool journalOpen;

        const int JRows = 8;

        public bool JournalOpen => journalOpen;

        // lines spoken since the current scene began, for the record
        readonly List<string> transcript = new();

        /// <summary>Remembers a spoken line for the record (the latest 24).</summary>
        void Note(string text)
        {
            transcript.Add(text);
            if (transcript.Count > 24) transcript.RemoveAt(0);
        }

        /// <summary>Starts a new scene for the record: lines said from now on belong to it.</summary>
        public void BeginTranscript() => transcript.Clear();

        /// <summary>The lines said since <see cref="BeginTranscript"/> (or the last take), and starts afresh.</summary>
        public List<string> TakeTranscript()
        {
            var l = new List<string>(transcript);
            transcript.Clear();
            return l;
        }

        void BuildJournal(Transform root)
        {
            EnsureSprites();
            jSeen = Journal.Entries.Count;   // pages from the last episode are not news
            jPill = KeyPill(root, "J", "기록");
            Pin(jPill, new Vector2(1f, 0f), new Vector2(-50f - bagPill.sizeDelta.x - 14f, 40f));
            jPillGroup = Hidden(jPill);

            jToast = KeyPill(root, "J", "기록에 남겼다");
            Pin(jToast, new Vector2(1f, 0f), new Vector2(-50f, 100f));
            jToastGroup = Hidden(jToast);

            RectTransform panel;
            (jRoot, jGroup, panel, jTitle) = MakeWindow("Journal", root, new Vector2(1180, 840), 0.6f, 0.95f);

            for (int i = 0; i < JRows; i++)
            {
                var bg = MakeImage("Row", panel, new Color(1f, 1f, 1f, 0.05f));
                bg.sprite = capSprite;
                var rt = bg.rectTransform;
                Place(rt, new Vector2(0f, 1f), new Vector2(48, -110 - i * 78), new Vector2(320, 68), new Vector2(0f, 1f));
                var t = MakeText("Title", rt, 25, TextAnchor.UpperLeft, Color.white);
                Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(18, -8), new Vector2(290, 32), new Vector2(0f, 1f));
                var p = MakeText("Place", rt, 18, TextAnchor.UpperLeft, new Color(0.65f, 0.65f, 0.65f));
                Place(p.rectTransform, new Vector2(0f, 1f), new Vector2(18, -40), new Vector2(290, 24), new Vector2(0f, 1f));
                jRows.Add((rt, bg, t, p));
            }

            jFrame = MakeImage("Frame", panel, new Color(0.83f, 0.7f, 0.5f, 0.35f));
            Place(jFrame.rectTransform, new Vector2(0f, 1f), new Vector2(444, -108), new Vector2(644, 364), new Vector2(0f, 1f));
            jPicture = MakeRect("Picture", panel).gameObject.AddComponent<RawImage>();
            jPicture.raycastTarget = false;
            Place(jPicture.rectTransform, new Vector2(0f, 1f), new Vector2(446, -110), new Vector2(640, 360), new Vector2(0f, 1f));
            jPlace = MakeText("Place", panel, 21, TextAnchor.UpperLeft, new Color(0.83f, 0.7f, 0.5f));
            Place(jPlace.rectTransform, new Vector2(0f, 1f), new Vector2(400, -486), new Vector2(732, 30), new Vector2(0f, 1f));
            jLines = MakeText("Lines", panel, 23, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.9f));
            jLines.lineSpacing = 1.22f;
            jLines.verticalOverflow = VerticalWrapMode.Truncate;
            jLines.resizeTextForBestFit = true;
            jLines.resizeTextMinSize = 17;
            jLines.resizeTextMaxSize = 23;
            Place(jLines.rectTransform, new Vector2(0f, 1f), new Vector2(400, -522), new Vector2(732, 244), new Vector2(0f, 1f));
            jEmpty = MakeText("Empty", panel, 26, TextAnchor.MiddleCenter, new Color(0.7f, 0.7f, 0.7f));
            jEmpty.text = "아직 남긴 기록이 없다.";
            Stretch(jEmpty.rectTransform);

            WindowKeys(panel, "J", "W S", 30);
        }

        public void SetJournalOpen(bool open)
        {
            if (open == journalOpen) return;
            journalOpen = open;
            UIState.SetModal(open);
            if (open)
            {
                jSel = Mathf.Max(0, Journal.Entries.Count - 1);
                jRoot.gameObject.SetActive(true);
                RefreshJournal();
            }
        }

        /// <summary>Turns the open record to a page (autotest, or a story beat pointing at a page).</summary>
        public void ShowJournalPage(string id)
        {
            int i = Journal.Entries.FindIndex(e => e.id == id);
            if (i < 0 || !journalOpen) return;
            jSel = i;
            RefreshJournal();
        }

        void RefreshJournal()
        {
            var list = Journal.Entries;
            int n = list.Count;
            jSel = Mathf.Clamp(jSel, 0, Mathf.Max(0, n - 1));
            jTitle.text = $"기록  <size=24><color=#9a9a9a>{n}장</color></size>";
            int first = Mathf.Clamp(jSel - JRows + 1, 0, Mathf.Max(0, n - JRows));
            for (int i = 0; i < JRows; i++)
            {
                var r = jRows[i];
                int k = first + i;
                bool has = k < n;
                r.rt.gameObject.SetActive(has);
                if (!has) continue;
                r.title.text = list[k].title;
                r.place.text = list[k].place;
                bool sel = k == jSel;
                r.bg.color = sel ? new Color(1f, 0.85f, 0.6f, 0.24f) : new Color(1f, 1f, 1f, 0.06f);
            }
            jEmpty.enabled = n == 0;
            jPicture.enabled = jPlace.enabled = jLines.enabled = n > 0;
            if (n == 0) return;
            var e = list[jSel];
            jPicture.texture = e.picture;
            jPicture.color = e.picture ? Color.white : new Color(0.2f, 0.2f, 0.2f);
            jPlace.text = $"{e.place}    <color=#7a7a7a>{e.time}</color>";
            jLines.text = string.Join("\n", e.lines);
            LayoutJournalPage(e.lines.Count);
        }

        /// <summary>A long page gives up some of its picture so every line still fits under it.</summary>
        void LayoutJournalPage(int lineCount)
        {
            float h = Mathf.Max(171f, 360f - Mathf.Max(0, lineCount - 9) * 30f), w = h * 16f / 9f;
            float x = 446f + (640f - w) * 0.5f;
            jPicture.rectTransform.anchoredPosition = new Vector2(x, -110f);
            jPicture.rectTransform.sizeDelta = new Vector2(w, h);
            jFrame.rectTransform.anchoredPosition = new Vector2(x - 2f, -108f);
            jFrame.rectTransform.sizeDelta = new Vector2(w + 4f, h + 4f);
            float placeY = 110f + h + 16f, linesY = placeY + 36f;
            jPlace.rectTransform.anchoredPosition = new Vector2(400f, -placeY);
            jLines.rectTransform.anchoredPosition = new Vector2(400f, -linesY);
            jLines.rectTransform.sizeDelta = new Vector2(732f, 766f - linesY);
        }

        void UpdateJournal()
        {
            int n = Journal.Entries.Count;
            if (n > jSeen) jToastUntil = Time.time + 3.5f;
            jSeen = n;
            jToastGroup.alpha = Mathf.MoveTowards(jToastGroup.alpha, Time.time < jToastUntil && !journalOpen ? 1f : 0f, Time.deltaTime * 3f);

            bool canOpen = n > 0 && WindowsAllowed && !bagOpen;
            jPillGroup.alpha = Mathf.MoveTowards(jPillGroup.alpha, canOpen && !journalOpen && !sceneOn ? 1f : 0f, Time.deltaTime * 3f);
            SetJournalOpen(WindowWanted(journalOpen, canOpen, Key.J));
            if (!FadeWindow(jGroup, journalOpen)) return;

            int prev = jSel;
            if (n > 0)
            {
                if (Arrows.DownPressed) jSel = Mathf.Min(n - 1, jSel + 1);
                if (Arrows.UpPressed) jSel = Mathf.Max(0, jSel - 1);
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                int first = Mathf.Clamp(jSel - JRows + 1, 0, Mathf.Max(0, n - JRows));
                for (int i = 0; i < JRows && first + i < n; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(jRows[i].rt, mp, null)) jSel = first + i;
            }
            if (jSel != prev) RefreshJournal();
        }
    }
}
