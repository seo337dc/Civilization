using UnityEngine;

namespace Civ
{
    /// <summary>A close-up job at the fire (rubbing the plough, blowing on the ember): takes the controls away,
    /// crouches the survivor beside the spot and puts the camera low at its side, then gives it all back.</summary>
    public abstract class FireTask : MonoBehaviour
    {
        public bool Running { get; protected set; }

        protected FirePit pit;
        protected EpisodeDirector director;
        protected HUD hud;
        protected PlayerController player;
        protected ThirdPersonCamera cam;

        /// <summary>Crouches beside <paramref name="spot"/>, on the side the player came from, and frames it from the side.</summary>
        protected void Crouch(FirePit p, Vector3 spot, Vector3 fallbackSide, float camDistance = 1.7f, float camHeight = 1.05f, float camBack = 0.35f)
        {
            pit = p;
            director = FindAnyObjectByType<EpisodeDirector>();
            hud = director.hud;
            player = director.player;
            cam = director.cam;
            Running = true;
            director.SetInputs(false);
            if (!player) return;

            Vector3 side = player.transform.position - spot;
            side.y = 0f;
            if (side.sqrMagnitude < 0.01f) side = fallbackSide;
            side.y = 0f;
            side.Normalize();
            player.Teleport(new Vector3(spot.x, player.transform.position.y, spot.z) + side * 0.75f, Quaternion.LookRotation(-side));
            player.GetUp = 0.65f;
            if (!cam) return;
            Vector3 right = Vector3.Cross(Vector3.up, side);
            // from the side, so the body does not hide what the hands are doing
            cam.cinePos = spot + right * camDistance + side * camBack + Vector3.up * camHeight;
            cam.cineRot = Quaternion.LookRotation(spot + Vector3.up * 0.15f - cam.cinePos);
            cam.cinematic = true;
        }

        /// <summary>Stands back up and hands the controls back.</summary>
        protected void StandUp()
        {
            Running = false;
            if (player) player.GetUp = -1f;
            if (cam) cam.cinematic = false;
            director.SetInputs(true);
        }
    }
}
