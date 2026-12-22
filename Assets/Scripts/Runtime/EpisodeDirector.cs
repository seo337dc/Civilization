using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Civ
{
    /// <summary>What every episode's director needs: the player and camera it takes over, the sky it changes,
    /// and the keys on the end screen.</summary>
    public abstract class EpisodeDirector : MonoBehaviour
    {
        public PlayerController player;
        public Interactor interactor;
        public ThirdPersonCamera cam;
        public HUD hud;
        public Light sun;

        /// <summary>The scene's own copy of the sky (see <see cref="CopySky"/>).</summary>
        protected Material sky;

        /// <summary>Hands control to the player, or takes it away for a scene.</summary>
        public void SetInputs(bool on)
        {
            player.InputEnabled = on;
            interactor.InputEnabled = on;
            cam.InputEnabled = on;
        }

        /// <summary>Swaps the skybox for a copy, so darkening it in play does not change the asset.</summary>
        protected void CopySky()
        {
            if (!RenderSettings.skybox) return;
            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
        }

        /// <summary>Cuts the camera to a fixed shot.</summary>
        protected void CutTo(Transform shot)
        {
            cam.cinematic = true;
            cam.cineLerp = 6f;
            cam.cinePos = shot.position;
            cam.cineRot = shot.rotation;
            cam.transform.SetPositionAndRotation(cam.cinePos, cam.cineRot);
        }

        /// <summary>Gives the camera back to the player, looking the way he faces.</summary>
        protected void EndShot()
        {
            cam.cinematic = false;
            cam.cineLockCursor = false;
            cam.cineLerp = 0.9f;
            cam.yaw = player.transform.eulerAngles.y;
            cam.pitch = 12f;
        }

        /// <summary>End screen: R plays the episode again, Esc quits.</summary>
        protected static void RestartOrQuit(Keyboard kb)
        {
            if (kb.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            else if (kb.escapeKey.wasPressedThisFrame) Quit();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
