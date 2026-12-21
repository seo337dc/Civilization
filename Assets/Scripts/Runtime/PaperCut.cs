using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>EP.0 close-up mini game: test the kitchen knife on an old flyer. Hold the left mouse button and pull
    /// the mouse down to draw the blade along the dashed line; the hand drifts sideways, so mouse left/right keeps the
    /// tip on the line. Off the line the blade snags and stops. When the cut reaches the edge the two halves part.</summary>
    public class PaperCut : MonoBehaviour
    {
        public Transform sheet;            // paper frame: x across, z along the cut, y up
        public Transform halfL, halfR;
        public Transform knife;            // pivot sits at the blade tip
        public GameObject guide;
        public Transform camAnchor, stand;
        public Material cutMaterial;
        public float halfLength = 0.21f;

        /// <summary>Autotest: cut by itself.</summary>
        public static bool Auto;

        public float Progress { get; private set; }
        public bool Snagged { get; private set; }

        const float SnagAt = 0.016f;
        public float rollDeg = 35f;
        const string Gold = "#e8c98a";

        void Start()
        {
            if (guide) guide.SetActive(false);
            if (knife) knife.gameObject.SetActive(false);
        }

        Vector3 CutPoint(float p, float off) => new(off, 0f, Mathf.Lerp(halfLength, -halfLength, p));

        void PlaceKnife(float p, float off, float lift, float shake)
        {
            // tip on the paper, the handle rising up and to the right (a right hand pulling it toward the body),
            // edge down, rolled so the flat of the blade faces the camera
            var tipDir = new Vector3(-0.55f, -0.5f, -0.65f).normalized;
            var spine = (Vector3.up - Vector3.Dot(Vector3.up, tipDir) * tipDir).normalized;
            var side = Vector3.Cross(tipDir, spine);
            var rot = Quaternion.AngleAxis(rollDeg, tipDir) * Quaternion.LookRotation(side, spine) * Quaternion.Euler(0f, 0f, shake);
            knife.localPosition = CutPoint(p, off) + Vector3.up * (0.0015f + lift) - tipDir * 0.002f;
            knife.localRotation = rot;
        }

        public IEnumerator Run(HUD hud)
        {
            Progress = 0f;
            float off = 0f, drift = 0f, seed = Random.value * 100f;
            if (guide) guide.SetActive(true);
            knife.gameObject.SetActive(true);

            var lineGo = new GameObject("Cut");
            lineGo.transform.SetParent(sheet, false);
            var line = lineGo.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            lineGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            line.widthMultiplier = 0.0028f;
            line.numCapVertices = 2;
            line.sharedMaterial = cutMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pts = new List<Vector3>();
            float lastPt = -1f;
            void AddPoint(float p, float o)
            {
                var c = CutPoint(p, o);
                // the line object is turned flat, so its local y is the sheet's z
                pts.Add(new Vector3(c.x, c.z, -0.0012f));
                line.positionCount = pts.Count;
                line.SetPositions(pts.ToArray());
                lastPt = p;
            }

            int shown = -1;
            void Hint(int state)
            {
                if (state == shown || !hud) return;
                shown = state;
                hud.ShowHint(state == 0
                    ? $"<color={Gold}>마우스 왼쪽</color> 누른 채 아래로 끌어 자르기        <color={Gold}>마우스 좌우</color> 칼끝을 선에 맞추기"
                    : $"<color=#ff9a7a>칼끝이 선을 벗어났다</color>        <color={Gold}>마우스 좌우</color>로 다시 선에 맞추자", 120f);
            }
            Hint(0);

            float shake = 0f;
            while (Progress < 1f)
            {
                float dt = Time.deltaTime;
                var mouse = Mouse.current;
                var kb = Keyboard.current;
                Vector2 d = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
                bool held = Auto || (mouse != null && mouse.leftButton.isPressed) ||
                            (kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed));
                float adv = 0f;
                if (Auto) { off = 0f; adv = dt * 0.45f; }
                else if (held)
                {
                    // the hand wanders a little while it pulls; the player steers it back
                    drift = (Mathf.PerlinNoise(seed, Time.time * 0.7f) - 0.5f) * 0.028f;
                    off += d.x * 0.00009f + drift * dt;
                    if (kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed)) off -= dt * 0.03f;
                    if (kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed)) off += dt * 0.03f;
                    off = Mathf.Clamp(off, -0.03f, 0.03f);
                    Snagged = Mathf.Abs(off) > SnagAt;
                    if (!Snagged)
                    {
                        adv = Mathf.Max(0f, -d.y) * 0.0024f;
                        if (kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed)) adv += dt * 0.28f;
                        adv = Mathf.Min(adv, dt * 0.9f);   // too fast and it would tear: cap the speed
                    }
                }
                else Snagged = Mathf.Abs(off) > SnagAt;

                Progress = Mathf.Min(1f, Progress + adv);
                if (adv > 0f && (lastPt < 0f || Progress - lastPt >= 0.012f || Progress >= 1f))
                {
                    if (lastPt < 0f) AddPoint(0f, off);
                    AddPoint(Progress, off);
                }

                shake = Snagged ? Mathf.Sin(Time.time * 60f) * 2.5f : Mathf.Lerp(shake, adv > 0f ? Mathf.Sin(Time.time * 35f) * 0.8f : 0f, dt * 10f);
                PlaceKnife(Progress, off, held ? 0f : 0.006f, shake);
                Hint(Snagged ? 1 : 0);
                yield return null;
            }
            Snagged = false;
            if (hud) hud.ShowHint("", 0.1f);
            if (guide) guide.SetActive(false);

            // the blade lifts away, the halves fall apart
            Vector3 k0 = knife.localPosition;
            Vector3 l0 = halfL.localPosition, r0 = halfR.localPosition;
            Quaternion lr0 = halfL.localRotation, rr0 = halfR.localRotation;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                knife.localPosition = k0 + new Vector3(0.03f, 0.14f, 0.05f) * e;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.6f));
                halfL.localPosition = l0 + new Vector3(-0.035f, 0f, 0.008f) * s;
                halfR.localPosition = r0 + new Vector3(0.03f, 0f, -0.006f) * s;
                halfL.localRotation = Quaternion.Euler(0f, -7f * s, 0f) * lr0;
                halfR.localRotation = Quaternion.Euler(0f, 5f * s, 0f) * rr0;
                if (s > 0.05f) lineGo.SetActive(false);
                yield return null;
            }
            knife.gameObject.SetActive(false);
        }
    }
}
