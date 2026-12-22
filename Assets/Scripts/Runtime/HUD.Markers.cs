using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Civ
{
    /// <summary>Rings over things that can be used, the name and key over the targeted one, and story destinations.</summary>
    public partial class HUD
    {
        const float DotRange = 10f, LineLen = 58f;
        RectTransform markerRoot, focus, focusRow, keyCap;
        CanvasGroup focusGroup;
        Image focusRing, focusCore, focusLine, holdRing;
        Text focusLabel, focusAction;
        readonly List<Image> dots = new();
        IInteractable focusTarget;
        float focusPop;
        Camera cam;

        void BuildFocus()
        {
            EnsureSprites();
            focus = MakeRect("Focus", markerRoot);
            focus.anchorMin = focus.anchorMax = Vector2.zero;
            focus.sizeDelta = Vector2.zero;
            focusGroup = Hidden(focus);

            focusRing = MakeImage("Ring", focus, Color.white);
            focusRing.sprite = ringSprite;
            Place(focusRing.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            focusCore = MakeImage("Core", focus, Color.white);
            focusCore.sprite = discSprite;
            Place(focusCore.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9));
            focusLine = MakeImage("Line", focus, new Color(1f, 1f, 1f, 0.75f));
            Place(focusLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 15 + LineLen * 0.5f), new Vector2(2, LineLen));

            // key + action row just above the line, name above that
            focusRow = MakeRect("Row", focus);
            Place(focusRow, new Vector2(0.5f, 0.5f), new Vector2(0, 15 + LineLen + 26), new Vector2(0, 44));

            keyCap = MakeRect("Key", focusRow);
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
                        var r = MakeRect("Waypoint", markerRoot);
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
    }
}
