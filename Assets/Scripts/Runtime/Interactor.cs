using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    [RequireComponent(typeof(Inventory))]
    public class Interactor : MonoBehaviour
    {
        public bool InputEnabled = true;
        public Inventory Inventory { get; private set; }
        public IInteractable Current { get; private set; }
        public float HoldProgress { get; private set; }

        void Awake() => Inventory = GetComponent<Inventory>();

        void Update()
        {
            var best = InputEnabled && !UIState.Modal ? FindBest() : null;
            if (best != Current)
            {
                Current?.SetHoldProgress(0f);
                HoldProgress = 0f;
                Current = best;
            }

            var kb = Keyboard.current;
            if (Current == null || kb == null) return;
            if (!Current.CanUse(this)) { HoldProgress = 0f; return; }

            if (Current.HoldDuration <= 0f)
            {
                if (kb.eKey.wasPressedThisFrame) Current.Interact(this);
                return;
            }

            if (kb.eKey.isPressed)
                HoldProgress += Time.deltaTime / Current.HoldDuration;
            else
                HoldProgress = Mathf.Max(0f, HoldProgress - Time.deltaTime * 0.6f);

            Current.SetHoldProgress(HoldProgress);
            if (HoldProgress >= 1f)
            {
                HoldProgress = 0f;
                var target = Current;
                target.Interact(this);
            }
        }

        IInteractable FindBest()
        {
            float bestScore = float.MaxValue;
            IInteractable result = null;
            Vector3 p = transform.position;
            Vector3 fwd = transform.forward;
            foreach (var it in Interactables.All)
            {
                if (!it.IsAvailable) continue;
                Vector3 d = it.Position - p;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > it.InteractRange) continue;
                float facing = dist > 0.01f ? Vector3.Dot(fwd, d / dist) : 1f;
                float score = dist - facing * 0.6f;
                if (score < bestScore) { bestScore = score; result = it; }
            }
            return result;
        }
    }
}
