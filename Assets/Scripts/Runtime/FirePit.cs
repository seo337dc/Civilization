using System;
using UnityEngine;

namespace Civ
{
    /// <summary>The EP.1 fire, step by step:
    /// ring the stones and stack the sticks (Built) → cut a groove in the fireboard with the knife (Carved) →
    /// rub once the long, slow way and fail, then rub in short quick strokes (<see cref="FireRub"/>) until a red
    /// ember shows in the dust (Ember) → move it into a nest of dry grass and blow on it (<see cref="FireBlow"/>, Nest)
    /// → the grass bursts into flame under the sticks (Flame) → thin twigs first (Kindled) → thick sticks (Lit).
    /// Left alone, the burning grass dies back to a glow and has to be blown on again.</summary>
    public class FirePit : MonoBehaviour, IInteractable, IMarked
    {
        public enum State { Empty, Built, Carved, Ember, Nest, Flame, Kindled, Lit }

        public int needSticks = 5, needGrass = 3, needStones = 3;
        public float carveSeconds = 2.5f, igniteSeconds = 4.5f, warmRadius = 5.5f, litIntensity = 4.5f;
        public float moveEmberSeconds = 1.6f, thinSeconds = 1.2f, thickSeconds = 1.8f;
        [Tooltip("How long the burning grass lasts before it has to be fed twigs.")]
        public float flameSeconds = 16f;
        public GameObject marker, builtVisual;
        [Tooltip("Dark strip on the fireboard; its X scale grows from 0 to grooveLength while carving.")]
        public Transform groove;
        public float grooveLength = 0.42f;
        [Tooltip("The plough stick, shown once the groove is cut.")]
        public GameObject plough;
        [Tooltip("The red point in the dust at the end of the groove.")]
        public GameObject ember;
        [Tooltip("The fist of dry grass the ember goes into; its glow and light follow the blowing.")]
        public GameObject nest;
        public Transform nestGlow;
        public Light nestLight;
        [Tooltip("Thin twigs laid on once the grass burns.")]
        public GameObject kindling;
        public ParticleSystem smoke, fire, embers;
        public Light fireLight;
        public ProceduralAudio sound;
        public FireRub rub;
        public FireBlow blow;

        public State CurrentState { get; private set; } = State.Empty;
        /// <summary>True after the first, failed attempt: from then on E starts the stroke mini game.</summary>
        public bool Learned { get; private set; }
        /// <summary>The grass flame died back: the glow is in the pit now, not in the nest.</summary>
        public bool Smouldering { get; private set; }
        public event Action<State> StateChanged;
        public event Action FirstRubFailed, FlameDying, BurnedDown;
        public static FirePit Instance { get; private set; }

        float flameLeft;
        bool warnedDying;

        void Awake()
        {
            Instance = this;
            if (builtVisual) builtVisual.SetActive(false);
            if (plough) plough.SetActive(false);
            if (ember) ember.SetActive(false);
            if (nest) nest.SetActive(false);
            if (kindling) kindling.SetActive(false);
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

        bool Busy => (rub && rub.Running) || (blow && blow.Running);
        public bool IsAvailable => CurrentState != State.Lit && !Busy;
        public float InteractRange => 3f;
        public Vector3 Position => transform.position;

        public float HoldDuration => CurrentState switch
        {
            State.Built => carveSeconds,
            State.Carved => Learned ? 0f : igniteSeconds,
            State.Ember => moveEmberSeconds,
            State.Flame => thinSeconds,
            State.Kindled => thickSeconds,
            _ => 0f,
        };

        public bool HasMaterials(Inventory inv) =>
            inv.Has(ItemIds.Stick, needSticks) && inv.Has(ItemIds.Grass, needGrass) && inv.Has(ItemIds.Stone, needStones);

        public bool CanUse(Interactor who) => CurrentState switch
        {
            State.Empty => HasMaterials(who.Inventory),
            State.Built => who.Inventory.Has(ItemIds.Knife, 1),
            State.Lit => false,
            _ => !Busy,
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
                case State.Ember:
                    return "불씨를 마른 풀로 옮기기";
                case State.Nest:
                    return "다시 불어 넣기";
                case State.Flame:
                    return "가는 가지부터 올리기";
                case State.Kindled:
                    return "굵은 가지 올리기";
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

                case State.Ember:
                    // tip the ember off the board into the grass, then blow straight away
                    if (ember) ember.SetActive(false);
                    if (nest) nest.SetActive(true);
                    SetBlowGlow(0.15f, false);
                    SetState(State.Nest);
                    StartBlow(15f);
                    break;

                case State.Nest:
                    StartBlow(Smouldering ? 10f : 15f);
                    break;

                case State.Flame:
                    if (kindling) kindling.SetActive(true);
                    SetFlame(0.6f);
                    SetState(State.Kindled);
                    break;

                case State.Kindled:
                    Ignite();
                    break;
            }
        }

        void StartBlow(float glow)
        {
            if (!blow || blow.Running) return;
            Vector3 spot = Smouldering || !nest ? transform.position : nest.transform.position;
            blow.Begin(this, spot, glow);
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
            if (sound) sound.fireVolume = h * 0.3f;
        }

        /// <summary>Called by <see cref="FireRub"/> when the heat bar fills: a red point in the black dust, no flame.</summary>
        public void RubDone()
        {
            if (CurrentState != State.Carved) return;
            SetRate(smoke, 3f);
            SetRate(embers, 0f);
            if (sound) sound.fireVolume = 0.05f;
            if (ember) ember.SetActive(true);
            SetState(State.Ember);
        }

        /// <summary>Visuals while blowing: 0 a dull point … 1 about to flare.</summary>
        public void SetBlowGlow(float g, bool blowing)
        {
            float lift = blowing ? 1.25f : 1f;
            if (nestGlow) nestGlow.localScale = Vector3.one * Mathf.Lerp(0.02f, 0.06f, g) * lift;
            if (Smouldering)
            {
                if (fireLight) fireLight.intensity = Mathf.Lerp(0.2f, 1.2f, g) * lift;
                SetRate(embers, g * 6f);
            }
            else if (nestLight) nestLight.intensity = Mathf.Lerp(0.08f, 0.6f, g) * lift;
            SetRate(smoke, 2f + g * 14f);
            if (sound) sound.fireVolume = 0.04f + g * 0.2f;
        }

        /// <summary>Called by <see cref="FireBlow"/>: the grass catches and he tucks it under the stacked sticks.</summary>
        public void BlowDone()
        {
            if (CurrentState != State.Nest) return;
            if (nest) nest.SetActive(false);
            if (nestLight) nestLight.intensity = 0f;
            Smouldering = false;
            flameLeft = flameSeconds;
            warnedDying = false;
            SetFlame(0.3f);
            SetState(State.Flame);
        }

        void Update()
        {
            if (CurrentState != State.Flame) return;
            flameLeft -= Time.deltaTime;
            // the grass burns fast: the last few seconds it shrinks back
            float k = Mathf.Clamp01(flameLeft / 6f);
            SetFlame(0.3f * Mathf.Max(0.15f, k));
            if (!warnedDying && flameLeft < 6f) { warnedDying = true; FlameDying?.Invoke(); }
            if (flameLeft > 0f) return;

            SetRate(fire, 0f);
            var flicker = fireLight ? fireLight.GetComponent<FireFlicker>() : null;
            if (flicker) flicker.enabled = false;
            Smouldering = true;
            SetBlowGlow(0.1f, false);
            SetState(State.Nest);
            BurnedDown?.Invoke();
        }

        /// <summary>A small fire, 0 out … 1 full.</summary>
        void SetFlame(float f)
        {
            SetRate(fire, 48f * f);
            SetRate(embers, 9f * f);
            SetRate(smoke, 4f + 10f * f);
            if (fireLight)
            {
                var fl = fireLight.GetComponent<FireFlicker>();
                if (fl) { fl.baseIntensity = litIntensity * f; fl.enabled = true; }
                else fireLight.intensity = litIntensity * f;
            }
            if (sound) sound.fireVolume = Mathf.Lerp(0.15f, 1f, f);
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
            SetFlame(1f);
            SetRate(smoke, 7f);
            SetState(State.Lit);
        }

        /// <summary>Rain on the fire at the end: it shrinks and hisses but holds.</summary>
        public void Douse(float k)
        {
            if (CurrentState != State.Lit) return;
            SetFlame(Mathf.Lerp(1f, 0.55f, k));
            SetRate(smoke, 7f + 14f * k);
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
