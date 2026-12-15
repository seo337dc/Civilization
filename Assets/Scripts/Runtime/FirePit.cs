using System;
using UnityEngine;

namespace Civ
{
    public class FirePit : MonoBehaviour, IInteractable, IMarked
    {
        public enum State { Empty, Built, Lit }

        public int needSticks = 5, needGrass = 3, needStones = 3;
        public float igniteSeconds = 4.5f, warmRadius = 5.5f, litIntensity = 4.5f;
        public GameObject marker, builtVisual;
        public ParticleSystem smoke, fire, embers;
        public Light fireLight;
        public ProceduralAudio sound;

        public State CurrentState { get; private set; } = State.Empty;
        public event Action<State> StateChanged;
        public static FirePit Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            if (builtVisual) builtVisual.SetActive(false);
            SetRate(smoke, 0f);
            SetRate(fire, 0f);
            SetRate(embers, 0f);
            if (fireLight)
            {
                fireLight.intensity = 0f;
                var f = fireLight.GetComponent<FireFlicker>();
                if (f) f.enabled = false;
            }
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public bool IsAvailable => CurrentState != State.Lit;
        public float InteractRange => 3f;
        public Vector3 Position => transform.position;
        public float HoldDuration => CurrentState == State.Built ? igniteSeconds : 0f;

        bool HasMaterials(Inventory inv) =>
            inv.Has(ItemIds.Stick, needSticks) && inv.Has(ItemIds.Grass, needGrass) && inv.Has(ItemIds.Stone, needStones);

        public bool CanUse(Interactor who) => CurrentState switch
        {
            State.Empty => HasMaterials(who.Inventory),
            State.Built => true,
            _ => false,
        };

        public string Label => "모닥불 자리";
        public Vector3 MarkerPoint => transform.position + Vector3.up * 1.0f;

        public string GetPrompt(Interactor who)
        {
            if (CurrentState == State.Built) return "길게 눌러 나무 비비기";
            if (CurrentState != State.Empty) return "";
            if (CanUse(who)) return "돌을 두르고 나뭇가지 쌓기";
            var inv = who.Inventory;
            return $"재료가 모자란다\n(나뭇가지 {inv.Count(ItemIds.Stick)}/{needSticks} · " +
                   $"마른 풀 {inv.Count(ItemIds.Grass)}/{needGrass} · 돌 {inv.Count(ItemIds.Stone)}/{needStones})";
        }

        public void Interact(Interactor who)
        {
            if (CurrentState == State.Empty && HasMaterials(who.Inventory))
            {
                who.Inventory.Remove(ItemIds.Stick, needSticks);
                who.Inventory.Remove(ItemIds.Grass, needGrass);
                who.Inventory.Remove(ItemIds.Stone, needStones);
                if (marker) marker.SetActive(false);
                if (builtVisual) builtVisual.SetActive(true);
                CurrentState = State.Built;
                StateChanged?.Invoke(CurrentState);
            }
            else if (CurrentState == State.Built)
            {
                Ignite();
            }
        }

        public void SetHoldProgress(float t)
        {
            if (CurrentState != State.Built) return;
            SetRate(smoke, Mathf.Lerp(0f, 22f, t));
            SetRate(embers, t > 0.6f ? 6f : 0f);
            if (fireLight) fireLight.intensity = t > 0.65f ? (t - 0.65f) / 0.35f * 1.2f : 0f;
            if (sound) sound.fireVolume = t * 0.25f;
        }

        void Ignite()
        {
            CurrentState = State.Lit;
            SetRate(fire, 48f);
            SetRate(embers, 9f);
            SetRate(smoke, 7f);
            if (fireLight)
            {
                var f = fireLight.GetComponent<FireFlicker>();
                if (f) { f.baseIntensity = litIntensity; f.enabled = true; }
                else fireLight.intensity = litIntensity;
            }
            if (sound) sound.fireVolume = 1f;
            StateChanged?.Invoke(CurrentState);
        }

        public static bool IsWarmAt(Vector3 p)
        {
            var fp = Instance;
            if (fp == null || fp.CurrentState != State.Lit) return false;
            Vector3 d = p - fp.transform.position;
            d.y = 0f;
            return d.sqrMagnitude < fp.warmRadius * fp.warmRadius;
        }

        static void SetRate(ParticleSystem ps, float rate)
        {
            if (!ps) return;
            var e = ps.emission;
            e.rateOverTime = rate;
            if (rate > 0f && !ps.isPlaying) ps.Play();
        }
    }
}
