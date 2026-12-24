using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>Blowing the ember into a flame. Holding Space breathes out slowly into the grass: the glow grows
    /// while there is breath left. Out of breath, holding on only chokes it; letting go draws breath again while
    /// the glow sinks a little. Long, gentle breaths with short pauses bring it to a flame. Esc stops (the ember
    /// stays and can be blown on again).</summary>
    public class FireBlow : FireTask
    {
        /// <summary>AutoTest: blows in long breaths by itself.</summary>
        public static bool Auto;

        [Tooltip("Where the close-up hands cup the grass nest (forward = the axis the fingers curl around).")]
        public Transform gripL, gripR;

        public float gain = 13f, cool = 3.5f, choke = 8f;
        [Tooltip("Breath used per second of blowing, and drawn back per second of rest (0..1).")]
        public float drain = 0.45f, refill = 0.8f;

        public float Glow { get; private set; }     // 0..100
        public float Breath { get; private set; }   // 0..1
        public event Action Started, OutOfBreath;

        bool autoBlow, saidBreath;
        float flash;

        public void Begin(FirePit p, Vector3 spot, float startGlow)
        {
            Glow = startGlow;
            Breath = 1f;
            autoBlow = true;
            // same eyes as at the board; cupping the nest, or bare hands over the smouldering pit
            Vector3 view = p.rub && p.rub.ploughPivot ? p.rub.ploughPivot.forward : Vector3.forward;
            bool atNest = !p.Smouldering;
            Crouch(p, spot, view, atNest ? gripL : null, atNest ? gripR : null, camBack: 0.4f, camUp: 0.6f);
            if (hud) hud.ShowBlow(true);
            Started?.Invoke();
        }

        void Stop(bool success)
        {
            if (hud) hud.ShowBlow(false);
            StandUp();
            if (success) pit.BlowDone();
            else pit.SetBlowGlow(Glow / 100f, false);
        }

        void Update()
        {
            if (!Running) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !Auto) { Stop(false); return; }

            bool hold;
            if (Auto)
            {
                if (autoBlow && Breath < 0.12f) autoBlow = false;
                else if (!autoBlow && Breath > 0.95f) autoBlow = true;
                hold = autoBlow;
            }
            else hold = kb != null && kb.spaceKey.isPressed;

            float dt = Time.deltaTime;
            bool blowing = false;
            if (hold && Breath > 0f)
            {
                blowing = true;
                Breath = Mathf.Max(0f, Breath - drain * dt);
                Glow += gain * dt;
            }
            else if (hold)
            {
                // nothing left to give: straining only chokes it
                Glow -= choke * dt;
                flash = 1f;
                if (!saidBreath) { saidBreath = true; OutOfBreath?.Invoke(); }
            }
            else
            {
                Breath = Mathf.Min(1f, Breath + refill * dt);
                Glow -= cool * dt;
            }
            Glow = Mathf.Clamp(Glow, 4f, 100f);   // the ember itself does not die while he tends it

            if (Glow >= 100f) { pit.SetBlowGlow(1f, true); Stop(true); return; }

            flash = Mathf.Max(0f, flash - dt * 3f);
            pit.SetBlowGlow(Glow / 100f, blowing);
            if (hud) hud.SetBlow(Glow / 100f, Breath, blowing, flash);
        }
    }
}
