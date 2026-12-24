using System.Collections;
using UnityEngine;

namespace Civ
{
    /// <summary>The close-up work view at the fire. A short fade cuts from the world to a near first-person view of the
    /// board and the grass; the survivor's body is hidden and two close-up arms take its place, their hands wrapped
    /// around grip points on whatever is being worked (the plough stick, the grass nest), so the hands move with it.
    /// Leaving fades back to the world.</summary>
    public class FireBench : MonoBehaviour
    {
        [Tooltip("Elbow roots of the close-up arms. The forearm hangs along local -Y; the fist grips around local Z.")]
        public Transform armL, armR;
        [Tooltip("Soft light over the work while in the close-up, so it reads in the dusk.")]
        public Light fill;
        public float fadeOut = 0.22f, fadeIn = 0.35f;
        [Tooltip("Shoulders sit this far below the eyes, and this far apart from the middle.")]
        public float shoulderDrop = 0.3f, shoulderSpread = 0.17f;

        /// <summary>The close-up view is showing (the arms are out, the body is hidden).</summary>
        public bool Active { get; private set; }

        // where the grip sits in the arm's frame: hand 0.255 below the elbow, the held thing 0.075 below the wrist,
        // on the palm side (toward the body centre, -s along X)
        const float WristToGrip = 0.075f, ElbowToWrist = 0.255f, PalmOffset = 0.042f;

        Transform gripL, gripR;
        bool flipL, flipR;
        Vector3 shoulder, right;
        Renderer[] body;
        EpisodeDirector director;

        /// <summary>Which grip points the hands hold. A grip's forward is the axis of the thing held.
        /// Flip turns that hand around the axis (both hands on the same side of a stick, or facing each other around a nest).</summary>
        public void Hold(Transform left, Transform right, bool flipLeft = false, bool flipRight = false)
        {
            gripL = left;
            gripR = right;
            flipL = flipLeft;
            flipR = flipRight;
        }

        /// <summary>Fades into the close-up: eyes at <paramref name="camPos"/> looking at <paramref name="lookAt"/>;
        /// the arms reach in from shoulders just below and either side of the eyes.</summary>
        public void Enter(EpisodeDirector d, Vector3 camPos, Vector3 lookAt)
        {
            director = d;
            StopAllCoroutines();
            StartCoroutine(EnterRoutine(camPos, lookAt));
        }

        /// <summary>Fades back to the world and gives the controls back.</summary>
        public void Exit()
        {
            if (!director) return;
            StopAllCoroutines();
            StartCoroutine(ExitRoutine());
        }

        IEnumerator EnterRoutine(Vector3 camPos, Vector3 lookAt)
        {
            var hud = director.hud;
            if (hud) yield return hud.FadeTo(1f, fadeOut);
            ShowBody(false);
            var cam = director.cam;
            if (cam)
            {
                cam.cinematic = true;
                cam.cinePos = camPos;
                cam.cineRot = Quaternion.LookRotation(lookAt - camPos);
                cam.transform.SetPositionAndRotation(cam.cinePos, cam.cineRot);   // a cut, not a glide
            }
            Vector3 fwd = lookAt - camPos;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            right = Vector3.Cross(Vector3.up, fwd);
            shoulder = camPos + Vector3.down * shoulderDrop + fwd * 0.05f;
            if (fill)
            {
                fill.transform.position = camPos + Vector3.down * 0.05f;
                fill.enabled = true;
            }
            Active = true;
            LateUpdate();
            if (hud) yield return hud.FadeTo(0f, fadeIn);
        }

        IEnumerator ExitRoutine()
        {
            var hud = director.hud;
            if (hud && Active) yield return hud.FadeTo(1f, fadeOut);
            Active = false;
            ShowArms(false);
            if (fill) fill.enabled = false;
            ShowBody(true);
            if (director.player) director.player.GetUp = -1f;
            if (director.cam) director.cam.cinematic = false;
            director.SetInputs(true);
            if (hud) yield return hud.FadeTo(0f, fadeIn);
        }

        void ShowBody(bool on)
        {
            var player = director ? director.player : null;
            if (!player) return;
            if (body == null) body = player.GetComponentsInChildren<Renderer>(true);
            foreach (var r in body) if (r) r.enabled = on;
        }

        void ShowArms(bool on)
        {
            if (armL) armL.gameObject.SetActive(on && gripL);
            if (armR) armR.gameObject.SetActive(on && gripR);
        }

        void LateUpdate()
        {
            if (!Active) return;
            ShowArms(true);
            Place(armR, gripR, 1f, flipR);
            Place(armL, gripL, -1f, flipL);
        }

        /// <summary>Turns the arm so its fist closes around the grip's axis, with the forearm coming in from the shoulder.</summary>
        void Place(Transform arm, Transform grip, float s, bool flip)
        {
            if (!arm || !grip) return;
            Vector3 axis = flip ? -grip.forward : grip.forward;
            Vector3 reach = grip.position - (shoulder + right * (s * shoulderSpread));
            Vector3 along = reach - axis * Vector3.Dot(reach, axis);
            if (along.sqrMagnitude < 1e-5f) along = Vector3.down;
            var rot = Quaternion.LookRotation(axis, -along.normalized);   // local -Y (the forearm) points along the reach
            var gripLocal = new Vector3(-s * PalmOffset, -(ElbowToWrist + WristToGrip), 0f);
            arm.SetPositionAndRotation(grip.position - rot * gripLocal, rot);
        }
    }
}
