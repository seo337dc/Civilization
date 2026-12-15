using System;
using UnityEngine;

namespace Civ
{
    /// <summary>
    /// A point of interest / story interaction (E, optionally held). Fires <see cref="Examined"/> once.
    /// Plain ones just speak their <see cref="lines"/>; ones with an <see cref="id"/> are scripted by the director.
    /// </summary>
    public class Examine : MonoBehaviour, IInteractable, IMarked
    {
        public string id;
        [Tooltip("Name shown on the marker over the object.")]
        public string label;
        public string prompt = "살펴보기";
        [TextArea] public string[] lines;
        public GameObject glint;
        public float range = 2.6f;
        public float hold;
        public bool locked;
        public Vector3 focusOffset;
        [Tooltip("Hidden when used (e.g. the item that was picked up).")]
        public GameObject[] hideOnUse;
        [Tooltip("Shown when used (e.g. an opened cabinet door).")]
        public GameObject[] showOnUse;

        public bool Done { get; private set; }
        public static event Action<Examine> Examined;

        public bool IsAvailable => !Done && !locked;
        public float InteractRange => range;
        public Vector3 Position => transform.position + focusOffset;
        public float HoldDuration => hold;

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        Transform markParent;
        Vector3 markLocal;
        bool markFromGlint;

        public string Label => label;
        /// <summary>Where the glint sits (its rest position, ignoring the bob), else a bit above the focus point.</summary>
        public Vector3 MarkerPoint => markFromGlint
            ? (markParent ? markParent.TransformPoint(markLocal) : markLocal)
            : Position + Vector3.up * 0.8f;

        void Start()
        {
            if (glint)
            {
                markFromGlint = true;
                markParent = glint.transform.parent;
                markLocal = glint.transform.localPosition;
            }
            if (glint) glint.SetActive(!locked && !Done);
            if (showOnUse != null) foreach (var g in showOnUse) if (g) g.SetActive(false);
        }

        public void SetLocked(bool on)
        {
            locked = on;
            if (glint) glint.SetActive(!locked && !Done);
        }

        public string GetPrompt(Interactor who) => prompt;
        public bool CanUse(Interactor who) => IsAvailable;
        public void SetHoldProgress(float t) { }

        public void Interact(Interactor who)
        {
            if (!IsAvailable) return;
            Done = true;
            if (glint) glint.SetActive(false);
            if (hideOnUse != null) foreach (var g in hideOnUse) if (g) g.SetActive(false);
            if (showOnUse != null) foreach (var g in showOnUse) if (g) g.SetActive(true);
            Examined?.Invoke(this);
        }
    }
}
