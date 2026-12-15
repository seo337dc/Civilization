using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>Item ids and their Korean display names.</summary>
    public static class ItemIds
    {
        public const string Stick = "stick";
        public const string Grass = "grass";
        public const string Stone = "stone";
        public const string Salt = "salt";
        public const string Knife = "knife";

        public static string DisplayName(string id) => id switch
        {
            Stick => "나뭇가지",
            Grass => "마른 풀",
            Stone => "돌",
            Salt => "소금 병",
            Knife => "주방칼",
            _ => id,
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

    public static class Interactables
    {
        public static readonly List<IInteractable> All = new();
        public static void Register(IInteractable i) { if (!All.Contains(i)) All.Add(i); }
        public static void Unregister(IInteractable i) => All.Remove(i);
    }

}
