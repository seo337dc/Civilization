using System;
using UnityEngine;

namespace Civ
{
    /// <summary>The old backpack on the shop counter. Picking it up fires <see cref="PickedUp"/>.</summary>
    public class BackpackPickup : MonoBehaviour, IInteractable, IMarked
    {
        public static event Action<BackpackPickup> PickedUp;

        bool taken;

        public bool IsAvailable => !taken;
        public float InteractRange => 2.2f;
        public Vector3 Position => transform.position;
        public float HoldDuration => 0f;

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public string GetPrompt(Interactor who) => "줍기";
        public string Label => "낡은 배낭";
        public Vector3 MarkerPoint => transform.position + Vector3.up * 0.65f;
        public bool CanUse(Interactor who) => !taken;
        public void SetHoldProgress(float t) { }

        public void Interact(Interactor who)
        {
            if (taken) return;
            taken = true;
            PickedUp?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
