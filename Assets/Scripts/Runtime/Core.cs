using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>Item ids and their Korean display names.</summary>
    /// <summary>Shared UI state. While a full-screen window (the bag) is open, movement, interaction and mouse look pause.</summary>
    public static class UIState
    {
        public static bool Modal;
        /// <summary>Frame a window closed on, so the same Esc press does not also release the cursor.</summary>
        public static int ClosedFrame = -1;
    }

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
            Snack => "감자칩 봉지. 쥐들이 바닥을 갉아 먹었다. 남은 건 부스러기뿐이다.",
            Can => "햄 그림이 흐릿한 통조림. 이음매가 녹슬어 밀봉이 깨졌다. 묵직해도 먹을 수 없다.",
            Stick => "바싹 마른 가지. 불쏘시개로 쓰기 좋다.",
            Grass => "손으로 비비면 부스러진다. 불씨를 받기에 딱 좋다.",
            Stone => "주먹만 한 돌. 불자리를 두르는 데 쓴다.",
            Salt => "마트 수납장에서 찾았다. 습기만 피하면 썩지 않는다.",
            Knife => "날이 아직 멀쩡하다. 덩굴을 자르고 나무를 깎을 수 있다.",
            Backpack => "가게 계산대 위에 있던 배낭. 낡았어도 끈과 지퍼는 아직 멀쩡하다.",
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
