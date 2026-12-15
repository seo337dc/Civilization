using System;
using UnityEngine;

namespace Civ
{
    public class Pickup : MonoBehaviour, IInteractable
    {
        public string itemId = ItemIds.Stick;
        public int amount = 1;

        public bool IsAvailable => true;
        public float InteractRange => 2.0f;
        public Vector3 Position => transform.position;
        public float HoldDuration => 0f;

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public string GetPrompt(Interactor who) => $"{ItemIds.DisplayName(itemId)} 줍기";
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
