using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>Opening/ending sequences and the sunset → night lighting progression.</summary>
    public class GameDirector : EpisodeDirector
    {
        public Warmth warmth;
        public QuestManager quest;
        public FirePit firePit;
        public ProceduralAudio sound;
        [Tooltip("Rain over the clearing, off until the very end.")]
        public ParticleSystem rain;
        public float rainRate = 1400f;

        [Header("Timing")]
        public float duskDuration = 480f;
        public float nightDuration = 16f;

        float dusk, night, orbitAngle;
        bool duskRunning, ended, canRestart;
        int coldStage;   // 0 fine, 1 numb fingers (60%), 2 heavy legs (30%), 3 blurred head (10%)
        /// <summary>The ending has played out to the end screen.</summary>
        public bool Finished => canRestart;
        float skyExposure0 = 1.2f;

        void Start()
        {
            CopySky();
            if (sky && sky.HasProperty("_Exposure")) skyExposure0 = sky.GetFloat("_Exposure");
            ApplyLighting();
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            SetInputs(false);
            warmth.Paused = true;
            warmth.value = warmth.max * 0.72f;   // already chilled from the walk out of the mart
            hud.SetFade(1f);
            yield return new WaitForSeconds(1.2f);
            // picks up right where EP.0 ends (out of the mart at dusk), so no recap and no control hints again
            StartCoroutine(hud.FadeTo(0f, 3f));
            yield return new WaitForSeconds(1.2f);
            yield return hud.SayAndWait(Rich.Narrate("해가 능선 아래로 떨어지자 바람이 칼처럼 차가워진다."), 3.6f);
            yield return hud.SayAndWait("가만히 있으면 얼어. 바람부터 피하자.", 3f);
            hud.BeginTranscript();

            SetInputs(true);
            warmth.Paused = false;
            hud.statsVisible = true;
            duskRunning = true;
            quest.BeginShelter();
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
            player.Teleport(new Vector3(f.x, player.transform.position.y, f.z) + dir * 1.5f, Quaternion.LookRotation(-dir));
            player.Sitting = true;

            orbitAngle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg + 70f;
            UpdateOrbit();
            cam.cinematic = true;

            yield return hud.SayAndWait("됐다. 이제 제대로 탄다.", 3f);
            yield return hud.SayAndWait("…따뜻하다.", 3f);
            yield return hud.SayAndWait("맨 처음 불을 피운 사람도 이렇게 손이 떨렸을까.", 4.5f);
            yield return hud.SayAndWait("꺼뜨리지 말자. 여기서 다시 시작하는 거야.", 3.5f);
            yield return new WaitForSeconds(1.5f);

            // and then the first drop: the fire is made, now it has to be kept
            yield return hud.SayAndWait(Rich.Narrate("손등에 차가운 게 톡 떨어진다."), 3f);
            StartCoroutine(RainIn(7f));
            yield return hud.SayAndWait("……비?", 2.4f);
            yield return new WaitForSeconds(2.5f);
            yield return hud.SayAndWait(Rich.Narrate("빗줄기가 굵어진다. 불꽃이 쉭쉭 소리를 내며 움츠러든다."), 4f);
            yield return hud.SayAndWait("안 돼. 이건 못 꺼뜨려.", 3f);
            yield return new WaitForSeconds(1f);
            yield return hud.FadeTo(1f, 2.5f);
            yield return hud.ShowFooter("<size=22><color=#9a9a9a>R  다시 하기        Esc  종료</color></size>");
            canRestart = true;
        }

        IEnumerator RainIn(float seconds)
        {
            if (rain) rain.Play();
            float wind0 = sound ? sound.windVolume : 0.6f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = t * t;
                if (rain) { var e = rain.emission; e.rateOverTime = rainRate * k; }
                if (sound) { sound.rainVolume = k * 0.8f; sound.windVolume = Mathf.Lerp(wind0, 0.8f, k); }
                firePit.Douse(k);
                yield return null;
            }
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

            if (!ended && warmth && !warmth.Paused) UpdateCold();
            else if (cam) cam.sway = Mathf.MoveTowards(cam.sway, 0f, Time.deltaTime);

            var kb = Keyboard.current;
            if (canRestart && kb != null) RestartOrQuit(kb);
        }

        /// <summary>The cold in three steps: numb fingers, heavy legs (Warmth slows the walk), then a foggy head
        /// (the view sways and HUD.UpdateWarmth hazes the screen). Each step speaks once; the wind sound follows shelter.</summary>
        void UpdateCold()
        {
            float n = warmth.Normalized;
            if (coldStage < 1 && n < 0.6f) { coldStage = 1; hud.Say("손끝이 저려 온다.", 2.6f); }
            if (coldStage < 2 && n < 0.3f) { coldStage = 2; hud.Say("다리가 무거워. 서둘러야 해.", 2.8f); }
            if (coldStage < 3 && n < 0.1f) { coldStage = 3; hud.Say(Rich.Narrate("눈앞이 뿌옇게 흐려진다."), 3f); }
            if (cam) cam.sway = Mathf.MoveTowards(cam.sway, Mathf.InverseLerp(0.1f, 0f, n), Time.deltaTime * 0.5f);
            if (sound)
            {
                float want = Mathf.Clamp(0.3f + 0.25f * warmth.ColdScale, 0.25f, 1f);
                sound.windVolume = Mathf.MoveTowards(sound.windVolume, want, Time.deltaTime * 0.4f);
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
    }
}
