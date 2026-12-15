using System;
using UnityEngine;

namespace Civ
{
    public class Pickup : MonoBehaviour, IInteractable, IMarked
    {
        public string itemId = ItemIds.Stick;
        public int amount = 1;

        public bool IsAvailable => true;
        public float InteractRange => 2.0f;
        public Vector3 Position => transform.position;
        public float HoldDuration => 0f;

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public string GetPrompt(Interactor who) => "줍기";
        public string Label => ItemIds.DisplayName(itemId);
        public Vector3 MarkerPoint => transform.position + Vector3.up * 0.65f;
        public bool CanUse(Interactor who) => true;
        public void SetHoldProgress(float t) { }

        public void Interact(Interactor who)
        {
            who.Inventory.Add(itemId, amount);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
