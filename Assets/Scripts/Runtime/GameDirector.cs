using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Civ
{
    /// <summary>Opening/ending sequences and the sunset → night lighting progression.</summary>
    public class GameDirector : MonoBehaviour
    {
        public Light sun;
        public PlayerController player;
        public Interactor interactor;
        public Warmth warmth;
        public ThirdPersonCamera cam;
        public HUD hud;
        public QuestManager quest;
        public FirePit firePit;
        public ProceduralAudio sound;

        [Header("Timing")]
        public float duskDuration = 480f;
        public float nightDuration = 16f;

        float dusk, night, orbitAngle;
        bool duskRunning, ended, canRestart, saidCold;
        Material sky;
        float skyExposure0 = 1.2f;

        void Start()
        {
            if (RenderSettings.skybox)
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
                if (sky.HasProperty("_Exposure")) skyExposure0 = sky.GetFloat("_Exposure");
            }
            if (interactor && interactor.Inventory) interactor.Inventory.HasBag = true; // EP.1 picks up where EP.0 ended: the bag is already on his back
            ApplyLighting();
            StartCoroutine(Intro());
        }

        void SetInputs(bool on)
        {
            player.InputEnabled = on;
            interactor.InputEnabled = on;
            cam.InputEnabled = on;
        }

        IEnumerator Intro()
        {
            SetInputs(false);
            warmth.Paused = true;
            hud.SetFade(1f);
            yield return new WaitForSeconds(1.2f);
            yield return hud.SayAndWait("세상이 멸망했습니다.", 3f);
            StartCoroutine(hud.FadeTo(0f, 5f));
            yield return hud.SayAndWait("도시는 침묵했고, 사람들은 사라졌습니다.", 3.5f);
            yield return hud.SayAndWait("남은 건… 나 하나.", 3f);
            yield return hud.SayAndWait("해가 지기 전에, 불을 피워야 한다.", 3.5f);
            hud.BeginTranscript();

            SetInputs(true);
            warmth.Paused = false;
            hud.statsVisible = true;
            duskRunning = true;
            quest.BeginGather();
            hud.ShowHint("WASD 이동    마우스 시점    Shift 달리기    Space 점프    E 상호작용    Esc 커서 해제", 12f);
        }

        public void PlayEnding()
        {
            if (ended) return;
            ended = true;
            StartCoroutine(Ending());
        }

        IEnumerator Ending()
        {
            SetInputs(false);
            warmth.Paused = true;
            warmth.value = warmth.max;
            hud.statsVisible = false;
            hud.ClearQueue();
            yield return new WaitForSeconds(1.2f);

            // sit the survivor down facing the fire
            Vector3 f = firePit.transform.position;
            Vector3 dir = player.transform.position - f;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(f.x, player.transform.position.y, f.z) + dir * 1.5f;
            player.transform.rotation = Quaternion.LookRotation(-dir);
            cc.enabled = true;
            player.Sitting = true;

            orbitAngle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg + 70f;
            UpdateOrbit();
            cam.cinematic = true;

            yield return hud.SayAndWait("불이 붙었다.", 3f);
            yield return hud.SayAndWait("…따뜻하다.", 3f);
            yield return hud.SayAndWait("아주 먼 옛날, 처음 불을 손에 넣은 누군가도 이런 기분이었을까.", 4.5f);
            yield return hud.SayAndWait("이 작은 불부터, 다시 시작이다.", 3.5f);
            yield return new WaitForSeconds(2f);
            yield return hud.FadeTo(1f, 3f);
            yield return hud.ShowTitle("EP.1", "첫 번째 불", 2f);
            yield return new WaitForSeconds(2.5f);
            yield return hud.ShowFooter("다음 이야기 · EP.2\n\n<size=22><color=#9a9a9a>R  다시 하기        Esc  종료</color></size>");
            canRestart = true;
        }

        void Update()
        {
            if (duskRunning) dusk = Mathf.Clamp01(dusk + Time.deltaTime / duskDuration);
            if (ended) night = Mathf.Clamp01(night + Time.deltaTime / nightDuration);
            ApplyLighting();

            if (ended && cam.cinematic)
            {
                orbitAngle += Time.deltaTime * 3f;
                UpdateOrbit();
            }

            if (!ended && !saidCold && warmth && !warmth.Paused && warmth.Normalized < 0.3f)
            {
                saidCold = true;
                hud.Say("몸이 식어간다… 서둘러야 해.");
            }

            var kb = Keyboard.current;
            if (canRestart && kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                else if (kb.escapeKey.wasPressedThisFrame) Quit();
            }
        }

        void UpdateOrbit()
        {
            Vector3 f = firePit.transform.position;
            float a = orbitAngle * Mathf.Deg2Rad;
            cam.cinePos = f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.2f + Vector3.up * 2.1f;
            cam.cineRot = Quaternion.LookRotation(f + Vector3.up * 0.7f - cam.cinePos);
        }

        void ApplyLighting()
        {
            float pitch = Mathf.Lerp(Mathf.Lerp(12f, 5f, dusk), -8f, night);
            sun.transform.rotation = Quaternion.Euler(pitch, 180f, 0f);

            Color c = Color.Lerp(new Color(1f, 0.72f, 0.46f), new Color(1f, 0.5f, 0.28f), dusk);
            sun.color = Color.Lerp(c, new Color(0.4f, 0.5f, 0.75f), night);
            sun.intensity = Mathf.Lerp(Mathf.Lerp(2.6f, 1.6f, dusk), 0.06f, night);
            sun.shadows = night > 0.6f ? LightShadows.None : LightShadows.Soft;

            RenderSettings.ambientSkyColor = Blend(new Color(0.85f, 0.76f, 0.72f), new Color(0.66f, 0.54f, 0.55f), new Color(0.05f, 0.06f, 0.11f));
            RenderSettings.ambientEquatorColor = Blend(new Color(0.8f, 0.62f, 0.48f), new Color(0.66f, 0.45f, 0.36f), new Color(0.04f, 0.04f, 0.07f));
            RenderSettings.ambientGroundColor = Blend(new Color(0.34f, 0.28f, 0.22f), new Color(0.26f, 0.2f, 0.16f), new Color(0.02f, 0.02f, 0.03f));
            RenderSettings.fogColor = Blend(new Color(0.8f, 0.6f, 0.44f), new Color(0.64f, 0.42f, 0.32f), new Color(0.03f, 0.04f, 0.07f));

            if (sky && sky.HasProperty("_Exposure"))
                sky.SetFloat("_Exposure", Mathf.Lerp(skyExposure0, 0.08f, night));
        }

        Color Blend(Color day, Color dusky, Color nightC) => Color.Lerp(Color.Lerp(day, dusky, dusk), nightC, night);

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
