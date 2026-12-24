using UnityEngine;

namespace Civ
{
    /// <summary>A close-up job at the fire (rubbing the plough, blowing on the ember): takes the controls away,
    /// crouches the survivor at the spot and cuts to the <see cref="FireBench"/> close-up, then gives it all back.</summary>
    public abstract class FireTask : MonoBehaviour
    {
        public bool Running { get; protected set; }

        protected FirePit pit;
        protected EpisodeDirector director;
        protected HUD hud;
        protected PlayerController player;
        protected ThirdPersonCamera cam;

        /// <summary>Crouches in front of <paramref name="spot"/> looking along <paramref name="viewDir"/> and cuts to the
        /// close-up: eyes <paramref name="camBack"/> behind and <paramref name="camUp"/> above it, hands on the two grips.</summary>
        protected void Crouch(FirePit p, Vector3 spot, Vector3 viewDir, Transform gripL, Transform gripR, bool flipL = false, bool flipR = false,
            float camBack = 0.5f, float camUp = 0.7f, Vector3? lookAt = null)
        {
            pit = p;
            director = FindAnyObjectByType<EpisodeDirector>();
            hud = director.hud;
            player = director.player;
            cam = director.cam;
            Running = true;
            director.SetInputs(false);

            viewDir.y = 0f;
            if (viewDir.sqrMagnitude < 1e-4f) viewDir = Vector3.forward;
            viewDir.Normalize();
            if (player)
            {
                player.Teleport(new Vector3(spot.x, player.transform.position.y, spot.z) - viewDir * 0.75f, Quaternion.LookRotation(viewDir));
                player.GetUp = 0.65f;
            }

            Vector3 camPos = spot - viewDir * camBack + Vector3.up * camUp;
            Vector3 look = lookAt ?? spot + Vector3.up * 0.04f;
            if (p.bench)
            {
                p.bench.Hold(gripL, gripR, flipL, flipR);
                p.bench.Enter(director, camPos, look);
            }
            else if (cam)
            {
                cam.cinePos = camPos;
                cam.cineRot = Quaternion.LookRotation(look - camPos);
                cam.cinematic = true;
            }
        }

        /// <summary>Leaves the close-up, stands back up and hands the controls back.</summary>
        protected void StandUp()
        {
            Running = false;
            if (pit && pit.bench) { pit.bench.Exit(); return; }
            if (player) player.GetUp = -1f;
            if (cam) cam.cinematic = false;
            director.SetInputs(true);
        }
    }
}
