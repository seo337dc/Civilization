using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>The fire plough stroke game. A and D (or the arrow keys) push the stick to either end of the
    /// groove. Alternating strokes at a quick, even pace build heat; a slow stroke barely warms the wood,
    /// pressing the same side twice scrapes heat off, and stopping lets it cool. Esc gives up and stands.</summary>
    public class FireRub : MonoBehaviour
    {
        /// <summary>AutoTest: strokes itself at a steady pace.</summary>
        public static bool Auto;

        [Tooltip("Moves along the groove; the plough stick hangs off it.")]
        public Transform ploughPivot;
        public float strokeHalf = 0.16f;
        public float gainSteady = 3.4f, gainUneven = 2f, gainSlow = 0.6f, sameSidePenalty = 4f;
        public float cool = 5f, coolIdle = 16f;

        public bool Running { get; private set; }
        public float Heat { get; private set; }   // 0..100
        public bool Steady { get; private set; }
        public event Action Started, Cooling;

        FirePit pit;
        EpisodeDirector director;
        HUD hud;
        PlayerController player;
        ThirdPersonCamera cam;
        int lastSide = -1, strokes;
        float lastTime, lastInterval, autoNext, ploughX, flash;
        bool warnedCool;

        public void Begin(FirePit p)
        {
            pit = p;
            director = FindAnyObjectByType<EpisodeDirector>();
            hud = director.hud;
            player = director.player;
            cam = director.cam;

            Heat = 0f;
            lastSide = -1;
            strokes = 0;
            lastInterval = 0f;
            warnedCool = false;
            Running = true;
            director.SetInputs(false);

            // crouch beside the board, camera low and close
            if (player && ploughPivot)
            {
                Vector3 board = ploughPivot.position;
                Vector3 side = player.transform.position - board;
                side.y = 0f;
                if (side.sqrMagnitude < 0.01f) side = -ploughPivot.forward;
                side.Normalize();
                player.Teleport(new Vector3(board.x, player.transform.position.y, board.z) + side * 0.75f, Quaternion.LookRotation(-side));
                player.GetUp = 0.65f;
                if (cam)
                {
                    Vector3 right = Vector3.Cross(Vector3.up, side);
                    // from the side, so the body does not hide the board and the stick
                    cam.cinePos = board + right * 1.7f + side * 0.35f + Vector3.up * 1.05f;
                    cam.cineRot = Quaternion.LookRotation(board + Vector3.up * 0.15f - cam.cinePos);
                    cam.cinematic = true;
                }
            }
            if (hud) hud.ShowRub(true);
            Started?.Invoke();
        }

        void Stop(bool success)
        {
            Running = false;
            if (hud) hud.ShowRub(false);
            if (success) { pit.RubDone(); return; }   // the ending takes over camera and pose
            pit.SetRubHeat(0f);
            if (player) player.GetUp = -1f;
            if (cam) cam.cinematic = false;
            director.SetInputs(true);
        }

        void Update()
        {
            if (!Running) return;
            var kb = Keyboard.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame && !Auto) { Stop(false); return; }

            int side = -1;
            if (Auto)
            {
                if (Time.time >= autoNext) { side = lastSide == 0 ? 1 : 0; autoNext = Time.time + 0.2f; }
            }
            else if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) side = 0;
                else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) side = 1;
            }

            if (side >= 0)
            {
                Stroke(side);
                if (Heat >= 100f) { pit.SetRubHeat(1f); Stop(true); return; }
            }

            bool idle = Time.time - lastTime > 0.55f;
            Heat = Mathf.Max(0f, Heat - (idle ? coolIdle : cool) * Time.deltaTime);
            if (idle) Steady = false;
            if (idle && Heat > 35f && !warnedCool) { warnedCool = true; Cooling?.Invoke(); }

            // the stick chases the side last pressed
            float target = lastSide < 0 ? 0f : (lastSide == 0 ? -strokeHalf : strokeHalf);
            ploughX = Mathf.MoveTowards(ploughX, target, Time.deltaTime * 3.2f);
            if (ploughPivot) { var lp = ploughPivot.localPosition; lp.x = ploughX; ploughPivot.localPosition = lp; }

            flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            pit.SetRubHeat(Heat / 100f);
            if (hud) hud.SetRub(Heat / 100f, Steady, lastSide, flash);
        }

        void Stroke(int side)
        {
            float now = Time.time, dt = now - lastTime;
            if (side == lastSide)
            {
                // same side twice: the stick skids back over cooled wood
                Heat -= sameSidePenalty;
                Steady = false;
                flash = 1f;
            }
            else
            {
                if (strokes == 0 || dt > 0.6f) { Heat += gainSlow; Steady = false; }
                else
                {
                    Steady = lastInterval > 0f && Mathf.Abs(dt - lastInterval) < lastInterval * 0.35f;
                    Heat += Steady ? gainSteady : gainUneven;
                }
                if (strokes > 0) lastInterval = dt;
                strokes++;
            }
            Heat = Mathf.Clamp(Heat, 0f, 100f);
            lastSide = side;
            lastTime = now;
        }
    }
}
