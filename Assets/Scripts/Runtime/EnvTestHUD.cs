using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>
    /// Environment test scene controls: walk the street as the survivor or fly freely, switch lighting, toggle fog.
    /// F fly / walk · T time of day · G fog · H help.
    /// </summary>
    public class EnvTestHUD : MonoBehaviour
    {
        public PlayerController player;
        public ThirdPersonCamera cam;
        public Light sun;

        bool fly, showHelp = true;
        int preset;
        float flyYaw, flyPitch, fps, fpsTimer;
        int frames;

        struct Preset
        {
            public string name;
            public Vector3 sunEuler;
            public Color sun, sky, equator, ground, fog;
            public float intensity, fogStart, fogEnd;
        }

        static readonly Preset[] Presets =
        {
            new Preset { name = "아침 (EP.0)", sunEuler = new Vector3(24f, 205f, 0f), sun = new Color(1f, 0.88f, 0.74f), intensity = 2.4f,
                sky = new Color(0.74f, 0.79f, 0.86f), equator = new Color(0.56f, 0.58f, 0.6f), ground = new Color(0.26f, 0.25f, 0.23f),
                fog = new Color(0.72f, 0.75f, 0.78f), fogStart = 15f, fogEnd = 270f },
            new Preset { name = "노을 (EP.1)", sunEuler = new Vector3(12f, 180f, 0f), sun = new Color(1f, 0.72f, 0.46f), intensity = 2.6f,
                sky = new Color(0.85f, 0.76f, 0.72f), equator = new Color(0.8f, 0.62f, 0.48f), ground = new Color(0.34f, 0.28f, 0.22f),
                fog = new Color(0.8f, 0.6f, 0.44f), fogStart = 18f, fogEnd = 230f },
            new Preset { name = "한낮", sunEuler = new Vector3(55f, 150f, 0f), sun = new Color(1f, 0.96f, 0.9f), intensity = 2.2f,
                sky = new Color(0.7f, 0.76f, 0.84f), equator = new Color(0.58f, 0.6f, 0.62f), ground = new Color(0.3f, 0.29f, 0.27f),
                fog = new Color(0.74f, 0.78f, 0.82f), fogStart = 30f, fogEnd = 320f },
            new Preset { name = "해 질 녘 붉은 빛 (EP.0 탈출)", sunEuler = new Vector3(4f, 182f, 0f), sun = new Color(1f, 0.38f, 0.2f), intensity = 1.3f,
                sky = new Color(0.5f, 0.36f, 0.4f), equator = new Color(0.52f, 0.32f, 0.26f), ground = new Color(0.12f, 0.09f, 0.09f),
                fog = new Color(0.55f, 0.32f, 0.26f), fogStart = 12f, fogEnd = 200f },
        };

        void Start()
        {
            ApplyPreset(0);
        }

        void ApplyPreset(int i)
        {
            preset = (i + Presets.Length) % Presets.Length;
            var p = Presets[preset];
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(p.sunEuler);
                sun.color = p.sun;
                sun.intensity = p.intensity;
            }
            RenderSettings.ambientSkyColor = p.sky;
            RenderSettings.ambientEquatorColor = p.equator;
            RenderSettings.ambientGroundColor = p.ground;
            RenderSettings.fogColor = p.fog;
            RenderSettings.fogStartDistance = p.fogStart;
            RenderSettings.fogEndDistance = p.fogEnd;
            DynamicGI.UpdateEnvironment();
        }

        void SetFly(bool on)
        {
            fly = on;
            if (player) player.InputEnabled = !on;
            if (cam)
            {
                cam.enabled = !on;
                var e = cam.transform.eulerAngles;
                flyYaw = e.y;
                flyPitch = e.x > 180f ? e.x - 360f : e.x;
            }
            Cursor.lockState = on ? CursorLockMode.Locked : Cursor.lockState;
            Cursor.visible = !on;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            if (kb.fKey.wasPressedThisFrame) SetFly(!fly);
            if (kb.tKey.wasPressedThisFrame) ApplyPreset(preset + 1);
            if (kb.gKey.wasPressedThisFrame) RenderSettings.fog = !RenderSettings.fog;
            if (kb.hKey.wasPressedThisFrame) showHelp = !showHelp;
            if (kb.escapeKey.wasPressedThisFrame && fly) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && fly) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

            frames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f) { fps = frames / fpsTimer; frames = 0; fpsTimer = 0f; }

            if (!fly || !cam) return;
            var t = cam.transform;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = mouse.delta.ReadValue() * 0.12f;
                flyYaw += d.x;
                flyPitch = Mathf.Clamp(flyPitch - d.y, -89f, 89f);
            }
            t.rotation = Quaternion.Euler(flyPitch, flyYaw, 0f);
            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed) move += t.forward;
            if (kb.sKey.isPressed) move -= t.forward;
            if (kb.dKey.isPressed) move += t.right;
            if (kb.aKey.isPressed) move -= t.right;
            if (kb.eKey.isPressed || kb.spaceKey.isPressed) move += Vector3.up;
            if (kb.qKey.isPressed || kb.leftCtrlKey.isPressed) move -= Vector3.up;
            float speed = kb.leftShiftKey.isPressed ? 30f : 8f;
            t.position += move * speed * Time.deltaTime;
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            style.normal.textColor = Color.white;
            string pos = cam ? cam.transform.position.ToString("F1") : "";
            string head = $"FPS {fps:F0}   |   {(fly ? "자유 비행" : "걷기")}   |   {Presets[preset].name}   |   안개 {(RenderSettings.fog ? "켜짐" : "꺼짐")}   |   카메라 {pos}";
            GUI.Label(new Rect(12, 8, 1200, 24), head, style);
            if (!showHelp) return;
            string help = fly
                ? "F 걷기로 전환   ·   WASD 이동   ·   E/Space 위   Q/Ctrl 아래   ·   Shift 빠르게   ·   마우스 시점 (클릭으로 잠금, Esc 해제)\nT 시간대 바꾸기   ·   G 안개 켜기/끄기   ·   H 도움말 숨기기"
                : "F 자유 비행으로 전환   ·   WASD 이동   ·   Shift 달리기   ·   Space 점프   ·   마우스 시점 (클릭으로 잠금, Esc 해제)\nT 시간대 바꾸기   ·   G 안개 켜기/끄기   ·   H 도움말 숨기기";
            GUI.Label(new Rect(12, 32, 1400, 48), help, style);
        }
    }
}
