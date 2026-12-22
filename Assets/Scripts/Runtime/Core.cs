using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>Shared UI state. While a full-screen window (the bag) is open, movement, interaction and mouse look pause.</summary>
    public static class UIState
    {
        public static bool Modal;
        /// <summary>Frame a window closed on, so the same Esc press does not also release the cursor.</summary>
        public static int ClosedFrame = -1;

        public static void SetModal(bool on)
        {
            Modal = on;
            if (!on) ClosedFrame = Time.frameCount;
        }
    }

    /// <summary>Rich-text colours used in the story lines.</summary>
    public static class Rich
    {
        public const string Gold = "#e8c98a";
        /// <summary>A line of the narrator, as opposed to one he says himself.</summary>
        public static string Narrate(string s) => $"<color={Gold}><i>{s}</i></color>";
    }

    /// <summary>WASD or the arrow keys.</summary>
    public static class Arrows
    {
        static Keyboard Kb => Keyboard.current;
        static bool Held(Key a, Key b) => Kb != null && (Kb[a].isPressed || Kb[b].isPressed);
        static bool Pressed(Key a, Key b) => Kb != null && (Kb[a].wasPressedThisFrame || Kb[b].wasPressedThisFrame);

        public static bool Up => Held(Key.W, Key.UpArrow);
        public static bool Down => Held(Key.S, Key.DownArrow);
        public static bool Left => Held(Key.A, Key.LeftArrow);
        public static bool Right => Held(Key.D, Key.RightArrow);
        public static bool UpPressed => Pressed(Key.W, Key.UpArrow);
        public static bool DownPressed => Pressed(Key.S, Key.DownArrow);
        public static bool LeftPressed => Pressed(Key.A, Key.LeftArrow);
        public static bool RightPressed => Pressed(Key.D, Key.RightArrow);
    }

    /// <summary>Item ids and their Korean display names.</summary>
    public static class ItemIds
    {
        public const string Stick = "stick";
        public const string Grass = "grass";
        public const string Stone = "stone";
        public const string Salt = "salt";
        public const string Knife = "knife";
        public const string Backpack = "backpack";
        /// <summary>The poisoned can in the mart: shown on the card and kept in the record, never carried.</summary>
        public const string Can = "can";
        /// <summary>The empty chip bag in the mart: looked at, then dropped.</summary>
        public const string Snack = "snack";

        /// <summary>The line over the card: things he keeps, or things he only looked at.</summary>
        public static string Header(string id) => id == Can || id == Snack ? "살펴본 물건" : "새로 얻은 물건";

        public static string DisplayName(string id) => id switch
        {
            Can => "썩은 통조림",
            Snack => "빈 과자 봉지",
            Stick => "나뭇가지",
            Grass => "마른 풀",
            Stone => "돌",
            Salt => "소금 병",
            Knife => "주방칼",
            Backpack => "낡은 배낭",
            _ => id,
        };

        public static string Describe(string id) => id switch
        {
            Snack => "마트 과자 진열대에 걸려 있던 감자칩 봉지. 먹을 건 없다.",
            Can => "마트 쓰러진 선반 밑에서 찾은 햄 통조림. 밀봉이 깨져 먹을 수 없다.",
            Stick => "주워 모은 마른 가지. 땔감으로 쌓고, 비벼서 불씨도 낸다.",
            Grass => "바짝 마른 풀. 비벼 낸 불씨를 받아 키우는 데 쓴다.",
            Stone => "주먹만 한 돌. 모닥불 둘레에 둘러 불이 번지지 않게 막는다.",
            Salt => "마트 양념 수납장에서 건진 소금. 고기를 절이면 오래 둘 수 있다.",
            Knife => "마트 선반 밑에서 건진 주방칼. 베고 깎는 데 두루 쓴다.",
            Backpack => "가게 계산대 위에 있던 배낭. 끈과 지퍼가 멀쩡해 짐을 넣고 다닐 수 있다.",
            _ => "",
        };
    }

    /// <summary>Korean-capable font. Uses the OS font for the prototype.
    /// TODO: replace with a bundled OFL font (e.g. Noto Sans KR) before distributing.</summary>
    public static class GameFont
    {
        static Font font;

        public static Font Get()
        {
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Noto Sans KR", "Arial" }, 32);
            return font;
        }
    }

    public interface IInteractable
    {
        bool IsAvailable { get; }
        float InteractRange { get; }
        Vector3 Position { get; }
        /// <summary>0 = instant press, otherwise seconds the key must be held.</summary>
        float HoldDuration { get; }
        string GetPrompt(Interactor who);
        bool CanUse(Interactor who);
        void Interact(Interactor who);
        void SetHoldProgress(float t);
    }

    /// <summary>Optional: a name and an anchor point for the on-screen marker floating over the object.</summary>
    public interface IMarked
    {
        string Label { get; }
        Vector3 MarkerPoint { get; }
    }

    public static class Interactables
    {
        public static readonly List<IInteractable> All = new();
        public static void Register(IInteractable i) { if (!All.Contains(i)) All.Add(i); }
        public static void Unregister(IInteractable i) => All.Remove(i);
    }
}
