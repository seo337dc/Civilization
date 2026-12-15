using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>Debug controls + readout for the CharacterTest scene.</summary>
    public class CharacterTestHUD : MonoBehaviour
    {
        public PlayerController player;
        public ThirdPersonCamera cam;

        Vector3 startPos;
        Quaternion startRot;
        bool slow;
        GUIStyle style, box;

        void Start()
        {
            startPos = player.transform.position;
            startRot = player.transform.rotation;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tKey.wasPressedThisFrame)
                {
                    slow = !slow;
                    Time.timeScale = slow ? 0.25f : 1f;
                }
                if (kb.qKey.wasPressedThisFrame) player.Sitting = !player.Sitting;
                if (kb.rKey.wasPressedThisFrame)
                {
                    var cc = player.GetComponent<CharacterController>();
                    cc.enabled = false;
                    player.transform.SetPositionAndRotation(startPos, startRot);
                    cc.enabled = true;
                    player.Sitting = false;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && cam)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    cam.distance = Mathf.Clamp(cam.distance - Mathf.Sign(scroll) * 0.4f, 1.2f, 10f);
            }
        }

        void OnDisable() => Time.timeScale = 1f;

        void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { font = GameFont.Get(), fontSize = 18, richText = true };
                style.normal.textColor = Color.white;
                box = new GUIStyle(GUI.skin.box);
            }
            string text =
                "<b>캐릭터 테스트</b>\n" +
                "WASD 이동 · Shift 달리기 · Space 점프\n" +
                "Q 앉기 토글 · T 슬로모션 · R 위치 초기화\n" +
                "마우스 휠 줌 · Esc 커서 해제 / 클릭 고정\n\n" +
                $"상태: <color=#ffcf8a>{(player.Sitting ? "Sitting" : player.Jump.ToString())}</color>   " +
                $"속도: <color=#ffcf8a>{player.CurrentSpeed:0.0} m/s</color>   " +
                $"슬로모션: <color=#ffcf8a>{(slow ? "ON (0.25x)" : "OFF")}</color>";
            var rect = new Rect(16, 16, 520, 150);
            GUI.Box(rect, GUIContent.none, box);
            GUI.Label(new Rect(rect.x + 12, rect.y + 8, rect.width - 24, rect.height - 16), text, style);
        }
    }
}
