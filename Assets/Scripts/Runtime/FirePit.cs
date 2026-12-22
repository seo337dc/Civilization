using System;
using UnityEngine;

namespace Civ
{
    /// <summary>The EP.1 fire: ring the stones and stack the sticks (Built), cut a groove in the fireboard
    /// with the knife (Carved), rub once the long, slow way and fail, then rub again in short quick strokes
    /// (<see cref="FireRub"/>) until it catches (Lit).</summary>
    public class FirePit : MonoBehaviour, IInteractable, IMarked
    {
        public enum State { Empty, Built, Carved, Lit }

        public int needSticks = 5, needGrass = 3, needStones = 3;
        public float carveSeconds = 2.5f, igniteSeconds = 4.5f, warmRadius = 5.5f, litIntensity = 4.5f;
        public GameObject marker, builtVisual;
        [Tooltip("Dark strip on the fireboard; its X scale grows from 0 to grooveLength while carving.")]
        public Transform groove;
        public float grooveLength = 0.42f;
        [Tooltip("The plough stick, shown once the groove is cut.")]
        public GameObject plough;
        public ParticleSystem smoke, fire, embers;
        public Light fireLight;
        public ProceduralAudio sound;
        public FireRub rub;

        public State CurrentState { get; private set; } = State.Empty;
        /// <summary>True after the first, failed attempt: from then on E starts the stroke mini game.</summary>
        public bool Learned { get; private set; }
        public event Action<State> StateChanged;
        public event Action FirstRubFailed;
        public static FirePit Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            if (builtVisual) builtVisual.SetActive(false);
            if (plough) plough.SetActive(false);
            SetGroove(0f);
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

        bool Rubbing => rub && rub.Running;
        public bool IsAvailable => CurrentState != State.Lit && !Rubbing;
        public float InteractRange => 3f;
        public Vector3 Position => transform.position;

        public float HoldDuration => CurrentState switch
        {
            State.Built => carveSeconds,
            State.Carved => Learned ? 0f : igniteSeconds,
            _ => 0f,
        };

        public bool HasMaterials(Inventory inv) =>
            inv.Has(ItemIds.Stick, needSticks) && inv.Has(ItemIds.Grass, needGrass) && inv.Has(ItemIds.Stone, needStones);

        public bool CanUse(Interactor who) => CurrentState switch
        {
            State.Empty => HasMaterials(who.Inventory),
            State.Built => who.Inventory.Has(ItemIds.Knife, 1),
            State.Carved => !Rubbing,
            _ => false,
        };

        public string Label => "모닥불 자리";
        public Vector3 MarkerPoint => transform.position + Vector3.up * 1.0f;

        public string GetPrompt(Interactor who)
        {
            switch (CurrentState)
            {
                case State.Built:
                    return who.Inventory.Has(ItemIds.Knife, 1) ? "칼로 밑판에 홈 파기" : "홈을 팔 칼이 없다";
                case State.Carved:
                    return Learned ? "다시 비비기" : "나무 비비기";
                case State.Empty:
                    if (CanUse(who)) return "돌을 두르고 나뭇가지 쌓기";
                    var inv = who.Inventory;
                    return $"재료가 모자란다\n(나뭇가지 {inv.Count(ItemIds.Stick)}/{needSticks} · " +
                           $"마른 풀 {inv.Count(ItemIds.Grass)}/{needGrass} · 돌 {inv.Count(ItemIds.Stone)}/{needStones})";
            }
            return "";
        }

        public void Interact(Interactor who)
        {
            switch (CurrentState)
            {
                case State.Empty when HasMaterials(who.Inventory):
                    who.Inventory.Remove(ItemIds.Stick, needSticks);
                    who.Inventory.Remove(ItemIds.Grass, needGrass);
                    who.Inventory.Remove(ItemIds.Stone, needStones);
                    if (marker) marker.SetActive(false);
                    if (builtVisual) builtVisual.SetActive(true);
                    SetState(State.Built);
                    break;

                case State.Built:
                    SetGroove(1f);
                    if (plough) plough.SetActive(true);
                    SetState(State.Carved);
                    break;

                case State.Carved when !Learned:
                    // the long, slow push only warms the wood: a wisp of smoke and then nothing
                    Learned = true;
                    SetRate(smoke, 0f);
                    if (sound) sound.fireVolume = 0f;
                    FirstRubFailed?.Invoke();
                    break;

                case State.Carved when rub && !rub.Running:
                    rub.Begin(this);
                    break;
            }
        }

        public void SetHoldProgress(float t)
        {
            if (CurrentState == State.Built) SetGroove(t);
            else if (CurrentState == State.Carved && !Learned)
            {
                // never gets past a thin wisp
                SetRate(smoke, Mathf.Min(t, 0.5f) * 8f);
                if (sound) sound.fireVolume = Mathf.Min(t, 0.5f) * 0.12f;
            }
        }

        /// <summary>Visuals while the stroke game runs: 0 cold … 1 about to catch.</summary>
        public void SetRubHeat(float h)
        {
            SetRate(smoke, h * 26f);
            SetRate(embers, h > 0.75f ? (h - 0.75f) * 24f : 0f);
            if (fireLight) fireLight.intensity = h > 0.8f ? (h - 0.8f) / 0.2f * 0.9f : 0f;
            if (sound) sound.fireVolume = h * 0.3f;
        }

        /// <summary>Called by <see cref="FireRub"/> when the heat bar fills.</summary>
        public void RubDone()
        {
            if (CurrentState == State.Carved) Ignite();
        }

        void SetGroove(float t)
        {
            if (!groove) return;
            var s = groove.localScale;
            s.x = Mathf.Max(0.001f, grooveLength * Mathf.Clamp01(t));
            groove.localScale = s;
        }

        void SetState(State s)
        {
            CurrentState = s;
            StateChanged?.Invoke(s);
        }

        void Ignite()
        {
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
            SetState(State.Lit);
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
