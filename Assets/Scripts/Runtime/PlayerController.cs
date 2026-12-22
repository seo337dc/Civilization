using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    /// <summary>
    /// Third-person movement + fully procedural animation for the mannequin rig:
    /// keyframed walk/run gait (heel strike → flat foot → toe push-off), jump windup / air / landing.
    /// Limb rotation convention (limbs hang along -Y): +X swings back, -X swings forward; foot +X = toe down.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 2.0f, runSpeed = 4.8f, jumpHeight = 0.9f, gravity = -20f, turnSpeed = 10f, acceleration = 10f;

        [Header("Rig")]
        public Transform model;
        public Transform hips, torso, head;
        public Transform thighL, thighR, kneeL, kneeR, ankleL, ankleR;
        public Transform shoulderL, shoulderR, elbowL, elbowR;
        public Transform staffRoot;

        [Header("Gear")]
        public GameObject backpackGear;
        public GameObject staffGear;
        public bool HasStaff = true;

        [Header("Scripted")]
        [Tooltip("-1 = off. 0 lying on the side → 0.35 sitting → 0.65 crouching → 1 standing.")]
        public float GetUp = -1f;
        [Tooltip("Extra head yaw (degrees) for looking around.")]
        public float HeadYaw;

        public bool InputEnabled = true;
        public bool Sitting;
        [HideInInspector] public float SpeedMultiplier = 1f;

        public enum JumpState { None, Windup, Air, Land }
        public JumpState Jump { get; private set; }
        public float CurrentSpeed => new Vector3(planarVel.x, 0f, planarVel.z).magnitude;

        const float WindupTime = 0.12f;
        const float LegLength = 0.815f;

        CharacterController cc;
        Vector3 velocity, planarVel;
        float phase, animSpeed, stateTimer, landStrength, ungroundedTime;

        float LandDuration => Mathf.Lerp(0.18f, 0.45f, landStrength);

        // ground contact: the model is aligned to the real ground (the controller can hover by its skin width),
        // and during scripted get-up poses the body is lifted so no part sinks into the ground.
        float groundOffset;
        Transform[] sampleT;
        Vector3[][] samplePts;
        public static bool DisableGroundLift;   // analysis only

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            BuildContactSamples();
        }

        void BuildContactSamples()
        {
            if (!model) return;
            var ts = new System.Collections.Generic.List<Transform>();
            var ps = new System.Collections.Generic.List<Vector3[]>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                if (backpackGear && mf.transform.IsChildOf(backpackGear.transform)) continue;
                if (staffGear && mf.transform.IsChildOf(staffGear.transform)) continue;
                var v = mf.sharedMesh.vertices;
                int stride = Mathf.Max(1, v.Length / 48);
                var pts = new Vector3[(v.Length + stride - 1) / stride];
                for (int i = 0, j = 0; i < v.Length; i += stride, j++) pts[j] = v[i];
                ts.Add(mf.transform);
                ps.Add(pts);
            }
            sampleT = ts.ToArray();
            samplePts = ps.ToArray();
        }

        /// <summary>Ground height under the character, relative to the transform (0 if nothing found).</summary>
        float ProbeGround()
        {
            Vector3 o = transform.position + Vector3.up * 0.6f;   // starts inside the capsule, so it never hits the controller itself
            if (Physics.Raycast(o, Vector3.down, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                return Mathf.Clamp(hit.point.y - transform.position.y, -0.12f, 0.05f);
            return 0f;
        }

        /// <summary>Lowest body point relative to the ground.</summary>
        public float LowestAboveGround()
        {
            if (sampleT == null) BuildContactSamples();
            float m = float.MaxValue;
            for (int i = 0; i < sampleT.Length; i++)
            {
                var t = sampleT[i];
                if (!t || !t.gameObject.activeInHierarchy) continue;
                var M = t.localToWorldMatrix;
                foreach (var v in samplePts[i])
                {
                    float y = M.MultiplyPoint3x4(v).y;
                    if (y < m) m = y;
                }
            }
            return m - (transform.position.y + groundOffset);
        }

        /// <summary>Puts him somewhere at once (the controller would undo a move while it is on).</summary>
        public void Teleport(Vector3 pos, Quaternion rot)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            cc.enabled = true;
        }

        // ================================================================== movement

        void Update()
        {
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool run = false, jumpPressed = false;
            if (InputEnabled && !UIState.Modal && !Sitting && GetUp < 0f && kb != null)
            {
                if (Arrows.Up) input.y += 1;
                if (Arrows.Down) input.y -= 1;
                if (Arrows.Right) input.x += 1;
                if (Arrows.Left) input.x -= 1;
                run = kb.leftShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }
            input = Vector2.ClampMagnitude(input, 1f);

            var cam = Camera.main ? Camera.main.transform : null;
            Vector3 fwd = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = cam ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : Vector3.right;
            Vector3 move = fwd * input.y + right * input.x;

            Vector3 desired = move * (run ? runSpeed : walkSpeed) * SpeedMultiplier;
            if (Jump == JumpState.Windup) desired *= 0.5f;
            if (Jump == JumpState.Land) desired *= 1f - 0.7f * landStrength * (1f - stateTimer / LandDuration);
            float accel = Jump == JumpState.Air ? 2.5f : acceleration;
            planarVel = Vector3.Lerp(planarVel, desired, 1f - Mathf.Exp(-accel * dt));

            if (move.sqrMagnitude > 0.001f && Jump != JumpState.Air)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 1f - Mathf.Exp(-turnSpeed * dt));

            UpdateJump(dt, jumpPressed);

            velocity.y += gravity * dt;
            if (cc.enabled)
                cc.Move((planarVel + Vector3.up * velocity.y) * dt);

            float targetOffset = cc.isGrounded && Jump != JumpState.Air ? ProbeGround() : 0f;
            groundOffset = Mathf.Lerp(groundOffset, targetOffset, 1f - Mathf.Exp(-12f * dt));

            AnimateCore(new Vector3(planarVel.x, 0f, planarVel.z).magnitude, dt, false);
        }

        void UpdateJump(float dt, bool jumpPressed)
        {
            bool grounded = cc.isGrounded;
            switch (Jump)
            {
                case JumpState.None:
                    ungroundedTime = grounded ? 0f : ungroundedTime + dt;
                    if (jumpPressed && grounded) { Jump = JumpState.Windup; stateTimer = 0f; }
                    else if (ungroundedTime > 0.18f) { Jump = JumpState.Air; stateTimer = 0f; } // walked off a ledge
                    break;

                case JumpState.Windup:
                    stateTimer += dt;
                    if (stateTimer >= WindupTime)
                    {
                        velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                        Jump = JumpState.Air;
                        stateTimer = 0f;
                        return;
                    }
                    break;

                case JumpState.Air:
                    stateTimer += dt;
                    if (grounded && velocity.y <= 0f && stateTimer > 0.05f)
                    {
                        landStrength = Mathf.Clamp(-velocity.y / 12f, 0.25f, 1f);
                        Jump = JumpState.Land;
                        stateTimer = 0f;
                    }
                    break;

                case JumpState.Land:
                    stateTimer += dt;
                    if (jumpPressed && stateTimer > LandDuration * 0.4f) { Jump = JumpState.Windup; stateTimer = 0f; }
                    else if (stateTimer >= LandDuration) Jump = JumpState.None;
                    break;
            }
            if (grounded && velocity.y < 0f && Jump != JumpState.Air) velocity.y = -2f;
        }

        // ================================================================== pose data

        struct P
        {
            public Vector3 hips, torso, head, thighL, thighR, kneeL, kneeR, ankleL, ankleR, shL, shR, elL, elR, staff, root, rootRot;

            public static P Mix(in P a, in P b, float t)
            {
                return new P
                {
                    hips = Vector3.Lerp(a.hips, b.hips, t), torso = Vector3.Lerp(a.torso, b.torso, t), head = Vector3.Lerp(a.head, b.head, t),
                    thighL = Vector3.Lerp(a.thighL, b.thighL, t), thighR = Vector3.Lerp(a.thighR, b.thighR, t),
                    kneeL = Vector3.Lerp(a.kneeL, b.kneeL, t), kneeR = Vector3.Lerp(a.kneeR, b.kneeR, t),
                    ankleL = Vector3.Lerp(a.ankleL, b.ankleL, t), ankleR = Vector3.Lerp(a.ankleR, b.ankleR, t),
                    shL = Vector3.Lerp(a.shL, b.shL, t), shR = Vector3.Lerp(a.shR, b.shR, t),
                    elL = Vector3.Lerp(a.elL, b.elL, t), elR = Vector3.Lerp(a.elR, b.elR, t),
                    staff = Vector3.Lerp(a.staff, b.staff, t), root = Vector3.Lerp(a.root, b.root, t),
                    rootRot = Vector3.Lerp(a.rootRot, b.rootRot, t),
                };
            }
        }

        // gait keys: (time, value) pairs over one cycle of the LEFT leg; t=0 is left heel strike
        static readonly float[] ThighWalk = { 0f, -1f, 0.12f, -0.85f, 0.5f, 0.8f, 0.62f, 0.85f, 0.78f, -0.2f, 0.92f, -0.95f };
        static readonly float[] KneeWalk = { 0f, 4f, 0.12f, 16f, 0.35f, 6f, 0.52f, 12f, 0.7f, 62f, 0.86f, 30f, 0.95f, 6f };
        static readonly float[] FootWalk = { 0f, -14f, 0.07f, 0f, 0.42f, 0f, 0.58f, 28f, 0.68f, 12f, 0.85f, -6f, 0.95f, -12f };
        static readonly float[] ThighRun = { 0f, -1f, 0.15f, -0.5f, 0.42f, 0.9f, 0.55f, 0.7f, 0.75f, -0.6f, 0.9f, -1.05f };
        static readonly float[] KneeRun = { 0f, 18f, 0.15f, 38f, 0.35f, 22f, 0.5f, 45f, 0.68f, 105f, 0.85f, 70f, 0.95f, 30f };
        static readonly float[] FootRun = { 0f, -8f, 0.1f, 5f, 0.35f, 10f, 0.48f, 35f, 0.65f, 15f, 0.85f, -5f };

        /// <summary>Cyclic Catmull-Rom through (time,value) keys.</summary>
        static float Cyc(float t, float[] k)
        {
            int n = k.Length / 2;
            t -= Mathf.Floor(t);
            int i = n - 1;
            for (int j = 0; j < n; j++)
                if (k[j * 2] > t) { i = j - 1; break; }
            if (i < 0) i = n - 1;
            float T(int idx) => k[((idx % n + n) % n) * 2] + Mathf.Floor((float)idx / n);
            float V(int idx) => k[((idx % n + n) % n) * 2 + 1];
            float t0 = T(i), t1 = T(i + 1);
            float tt = t < t0 ? t + 1f : t;
            float u = Mathf.Clamp01((tt - t0) / Mathf.Max(1e-4f, t1 - t0));
            float p0 = V(i - 1), p1 = V(i), p2 = V(i + 1), p3 = V(i + 2);
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        static void Leg(float ph, float run, out Vector3 thigh, out Vector3 knee, out Vector3 ankle, float side)
        {
            float amp = Mathf.Lerp(24f, 40f, run);
            float th = amp * Mathf.Lerp(Cyc(ph, ThighWalk), Cyc(ph, ThighRun), run);
            float kn = Mathf.Lerp(Cyc(ph, KneeWalk), Cyc(ph, KneeRun), run);
            float footWorld = Mathf.Lerp(Cyc(ph, FootWalk), Cyc(ph, FootRun), run);
            thigh = new Vector3(th, 0f, -side * 1.5f);   // slight inward angle: feet track toward the centre line
            knee = new Vector3(kn, 0f, 0f);
            ankle = new Vector3(footWorld - th - kn, 0f, 0f); // keeps the foot's world pitch on the gait curve
        }

        P IdlePose(float breathe) => new P
        {
            thighL = Vector3.zero, thighR = Vector3.zero,
            kneeL = new Vector3(4f, 0f, 0f), kneeR = new Vector3(4f, 0f, 0f),
            ankleL = new Vector3(-4f, 0f, 0f), ankleR = new Vector3(-4f, 0f, 0f),
            shL = new Vector3(3f, 0f, -5f), elL = new Vector3(-10f, 0f, 0f),
            shR = HasStaff ? new Vector3(-12f, 0f, 6f) : new Vector3(3f, 0f, 5f),
            elR = HasStaff ? new Vector3(-32f, 0f, 0f) : new Vector3(-10f, 0f, 0f),
            torso = new Vector3(6f + breathe * 0.8f, 0f, 0f), head = new Vector3(-2f, 0f, 0f),
            root = new Vector3(0f, breathe * 0.003f - 0.005f, 0f),
            staff = new Vector3(6f, 0f, -4f),
        };

        P Locomotion(float ph, float run, float breathe)
        {
            var p = new P();
            Leg(ph, run, out p.thighL, out p.kneeL, out p.ankleL, -1f);
            Leg(ph + 0.5f, run, out p.thighR, out p.kneeR, out p.ankleR, 1f);

            float w = ph * Mathf.PI * 2f;
            const float lag = 0.05f * Mathf.PI * 2f;          // arms trail the legs slightly
            float armAmp = Mathf.Lerp(18f, 42f, run);
            float armL = Mathf.Cos(w - lag);                  // +1 = left arm back (left leg forward)
            p.shL = new Vector3(armAmp * armL, 0f, -5f - run * 4f);
            p.elL = new Vector3(-(10f + 18f * Mathf.Max(0f, -armL) + run * 55f), 0f, 0f);
            if (HasStaff)
            {
                p.shR = new Vector3(-12f + run * 4f - 0.3f * armAmp * armL, 0f, 6f);
                p.elR = new Vector3(-34f - run * 22f, 0f, 0f);
            }
            else
            {
                p.shR = new Vector3(-armAmp * armL, 0f, 5f + run * 4f);
                p.elR = new Vector3(-(10f + 18f * Mathf.Max(0f, armL) + run * 55f), 0f, 0f);
            }

            // left stance (sin > 0): the right/swing hip drops a little; the chest cancels that roll
            float hipRoll = -1.2f * Mathf.Sin(w) * (1f - run);
            p.hips = new Vector3(0f, 6f * Mathf.Cos(w), hipRoll);
            p.torso = new Vector3(6f + run * 10f + breathe * 0.5f, -5f * Mathf.Cos(w), -hipRoll);
            p.head = new Vector3(-3f - run * 8f, 2f * Mathf.Cos(w), 0f);

            float bob = Mathf.Lerp(0.03f, 0.055f, run);
            p.root = new Vector3(-0.01f * Mathf.Sin(w) * (1f - run), -bob * (0.5f + 0.5f * Mathf.Cos(2f * w)) - 0.01f, 0f);
            p.staff = new Vector3(10f + 5f * armL - run * 6f, 0f, -4f);
            return p;
        }

        static P Crouch(in P baseline, float c)
        {
            var p = baseline;
            float th = c * 50f;
            p.thighL = new Vector3(-th, 0f, -5f);
            p.thighR = new Vector3(-th, 0f, 5f);
            p.kneeL = p.kneeR = new Vector3(th * 2f, 0f, 0f);
            p.ankleL = p.ankleR = new Vector3(-th, 0f, 0f);
            p.root = new Vector3(0f, -LegLength * (1f - Mathf.Cos(th * Mathf.Deg2Rad)), 0f);
            p.torso = new Vector3(6f + c * 28f, 0f, 0f);
            p.head = new Vector3(-c * 16f, 0f, 0f);
            p.shL = new Vector3(-c * 30f, 0f, -8f);
            p.elL = new Vector3(-12f - c * 35f, 0f, 0f);
            p.shR = new Vector3(-14f - c * 15f, 0f, 8f);
            p.elR = new Vector3(-34f - c * 20f, 0f, 0f);
            p.hips = Vector3.zero;
            return p;
        }

        static P AirPose(float vy)
        {
            float f = Mathf.InverseLerp(4f, -5f, vy); // 0 rising (tucked) → 1 falling (reaching for the ground)
            var rise = new P
            {
                thighL = new Vector3(-58f, 0f, -4f), kneeL = new Vector3(85f, 0f, 0f), ankleL = new Vector3(18f, 0f, 0f),
                thighR = new Vector3(-22f, 0f, 4f), kneeR = new Vector3(60f, 0f, 0f), ankleR = new Vector3(20f, 0f, 0f),
                shL = new Vector3(-70f, 0f, -12f), elL = new Vector3(-35f, 0f, 0f),
                shR = new Vector3(-45f, 0f, 10f), elR = new Vector3(-45f, 0f, 0f),
                torso = new Vector3(4f, 0f, 0f), head = new Vector3(-6f, 0f, 0f),
                staff = new Vector3(-5f, 0f, -6f),
            };
            var fall = new P
            {
                thighL = new Vector3(-28f, 0f, -6f), kneeL = new Vector3(28f, 0f, 0f), ankleL = new Vector3(-6f, 0f, 0f),
                thighR = new Vector3(-8f, 0f, 6f), kneeR = new Vector3(18f, 0f, 0f), ankleR = new Vector3(-4f, 0f, 0f),
                shL = new Vector3(-25f, 0f, -38f), elL = new Vector3(-20f, 0f, 0f),
                shR = new Vector3(-30f, 0f, 28f), elR = new Vector3(-30f, 0f, 0f),
                torso = new Vector3(2f, 0f, 0f), head = new Vector3(4f, 0f, 0f),
                staff = new Vector3(15f, 0f, -10f),
            };
            return P.Mix(rise, fall, f);
        }

        P SitPose(float breathe) => new P
        {
            thighL = new Vector3(-118f, 0f, -9f), thighR = new Vector3(-118f, 0f, 9f),
            kneeL = new Vector3(100f, 0f, 0f), kneeR = new Vector3(100f, 0f, 0f),
            ankleL = new Vector3(18f, 0f, 0f), ankleR = new Vector3(18f, 0f, 0f),
            shL = new Vector3(-44f, 0f, 10f), shR = new Vector3(-44f, 0f, -10f),
            elL = new Vector3(-28f, 0f, 0f), elR = new Vector3(-28f, 0f, 0f),
            torso = new Vector3(12f + breathe * 0.8f, 0f, 0f), head = new Vector3(14f, 0f, 0f),
            root = new Vector3(0f, -0.66f, 0f),
            staff = new Vector3(-30f, -20f, 0f),
        };

        // ================================================================== gear

        public void SetBackpack(bool on)
        {
            if (backpackGear) backpackGear.SetActive(on);
        }

        public void SetStaff(bool on)
        {
            HasStaff = on;
            if (staffGear) staffGear.SetActive(on);
        }

        // ================================================================== get-up sequence

        // Geometry used below (ground = 0): hip joint = 0.88 + root.y, thigh 0.42, shin 0.395, ankle sits 0.064 above the sole,
        // seat (bottom of the torso) ~0.115 below the hip joint. A limb's forward angle from straight down = -(sum of the X
        // angles down the chain): thigh -90 = horizontal, more negative = knee above the hip. Foot: thigh+knee+ankle = 0 → sole flat.
        // Every key pose is built to rest on the ground; the ground lift in Apply only catches small in-between dips.
        // Floor poses sit BackZ behind the transform so the feet end up exactly under it when squatting → standing.
        const float BackZ = -0.42f;

        // Lying curled on the LEFT side (right side up), facing +Z, head toward -X.
        static P LyingPose() => new P
        {
            rootRot = new Vector3(0f, 0f, SideRoll),
            root = new Vector3(0f, SideHipHeight - 0.88f, BackZ),
            torso = new Vector3(20f, 0f, 0f),                                   // curled
            head = new Vector3(10f, 0f, 16f),                                   // chin in, resting toward the ground
            thighL = new Vector3(-42f, 0f, 10f), kneeL = new Vector3(66f, 0f, 0f), ankleL = new Vector3(-10f, 0f, 0f),
            thighR = new Vector3(-68f, 0f, -7f), kneeR = new Vector3(86f, 0f, 0f), ankleR = new Vector3(-14f, 0f, 0f), // top knee drops forward
            shL = new Vector3(-100f, 0f, 10f), elL = new Vector3(-118f, 0f, 0f), // lower arm folded up under the head
            shR = new Vector3(-38f, 0f, -32f), elR = new Vector3(-28f, 0f, 0f),  // upper arm drapes over the chest to the ground
        };

        const float SideRoll = 80f;        // the shoulder is wider than the hip, so the chest end rides higher
        const float SideHipHeight = 0.17f;

        // Still on the side, legs stretched out along the body: rolling up from here keeps the feet off the ground.
        static P StretchPose()
        {
            var p = LyingPose();
            p.torso = new Vector3(10f, 0f, 0f);
            p.thighL = new Vector3(-100f, 0f, 4f); p.kneeL = new Vector3(14f, 0f, 0f); p.ankleL = new Vector3(20f, 0f, 0f);
            p.thighR = new Vector3(-104f, 0f, -6f); p.kneeR = new Vector3(30f, 0f, 0f); p.ankleR = new Vector3(20f, 0f, 0f);
            p.shL = new Vector3(-80f, 0f, 10f); p.elL = new Vector3(-100f, 0f, 0f);
            return p;
        }

        // Propped up on the left elbow: upper arm vertical under the shoulder, forearm flat on the ground.
        static P PropPose() => new P
        {
            rootRot = new Vector3(0f, 0f, 48f),
            root = new Vector3(0f, 0.16f - 0.88f, BackZ),
            torso = new Vector3(10f, 0f, 0f), head = new Vector3(4f, 0f, 8f),
            thighL = new Vector3(-100f, 0f, -2f), kneeL = new Vector3(10f, 0f, 0f), ankleL = new Vector3(20f, 0f, 0f),
            thighR = new Vector3(-104f, 0f, -6f), kneeR = new Vector3(30f, 0f, 0f), ankleR = new Vector3(20f, 0f, 0f),
            shL = new Vector3(0f, 0f, -44f), elL = new Vector3(-90f, 0f, 0f),     // on the elbow
            shR = new Vector3(-22f, 0f, -10f), elR = new Vector3(-30f, 0f, 0f),   // resting on the top hip
        };

        // Dazed sit: left knee drawn up with the forearm across it, right leg lying out, right hand planted behind.
        static P SitUpPose() => new P
        {
            root = new Vector3(0f, 0.115f - 0.88f, BackZ),   // seat on the ground
            thighL = new Vector3(-120f, 0f, -3f), kneeL = new Vector3(70f, 0f, 0f), ankleL = new Vector3(50f, 0f, 0f),   // sole flat
            thighR = new Vector3(-95f, 0f, 12f), kneeR = new Vector3(12f, 0f, 0f), ankleR = new Vector3(28f, 0f, 0f),    // heel resting, toes up
            torso = new Vector3(4f, 0f, 0f), head = new Vector3(12f, 0f, 0f),
            shL = new Vector3(-36f, 0f, 8f), elL = new Vector3(-58f, 0f, 0f),    // forearm across the top of the knee
            shR = new Vector3(18f, 0f, 12f), elR = new Vector3(-4f, 0f, 0f),     // straight arm, palm on the ground behind the hip
        };

        // Both knees drawn up, feet flat right under the transform, forearms over the knees.
        static P HugPose() => new P
        {
            root = new Vector3(0f, 0.115f - 0.88f, BackZ),
            thighL = new Vector3(-140f, 0f, -4f), kneeL = new Vector3(118f, 0f, 0f), ankleL = new Vector3(22f, 0f, 0f),
            thighR = new Vector3(-140f, 0f, 4f), kneeR = new Vector3(118f, 0f, 0f), ankleR = new Vector3(22f, 0f, 0f),
            torso = new Vector3(15f, 0f, 0f), head = new Vector3(6f, 0f, 0f),
            shL = new Vector3(-60f, 0f, 6f), elL = new Vector3(-60f, 0f, 0f),
            shR = new Vector3(-60f, 0f, -6f), elR = new Vector3(-60f, 0f, 0f),
        };

        // Weight over the feet: deep crouch, hips low behind the heels, forearms on the knees. (Also the "kneel" for pick-ups.)
        static P SquatPose() => new P
        {
            root = new Vector3(0f, 0.35f - 0.88f, BackZ),
            thighL = new Vector3(-106f, 0f, -6f), kneeL = new Vector3(103f, 0f, 0f), ankleL = new Vector3(3f, 0f, 0f),
            thighR = new Vector3(-106f, 0f, 6f), kneeR = new Vector3(103f, 0f, 0f), ankleR = new Vector3(3f, 0f, 0f),
            torso = new Vector3(40f, 0f, 0f), head = new Vector3(-22f, 0f, 0f),
            shL = new Vector3(-60f, 0f, -4f), elL = new Vector3(-40f, 0f, 0f),
            shR = new Vector3(-60f, 0f, 4f), elR = new Vector3(-40f, 0f, 0f),
        };

        // Pushing up: feet still flat under the transform, hips rising and coming forward.
        static P RisePose() => new P
        {
            root = new Vector3(0f, 0.70f - 0.88f, -0.15f),
            thighL = new Vector3(-49f, 0f, -4f), kneeL = new Vector3(74f, 0f, 0f), ankleL = new Vector3(-25f, 0f, 0f),
            thighR = new Vector3(-49f, 0f, 4f), kneeR = new Vector3(74f, 0f, 0f), ankleR = new Vector3(-25f, 0f, 0f),
            torso = new Vector3(25f, 0f, 0f), head = new Vector3(-10f, 0f, 0f),
            shL = new Vector3(-30f, 0f, -5f), elL = new Vector3(-30f, 0f, 0f),
            shR = new Vector3(-20f, 0f, 8f), elR = new Vector3(-25f, 0f, 0f),
        };

        // 0 lying · 0.08 legs out · 0.17 on the elbow · 0.35 sitting · 0.47 knees up · 0.65 crouch · 0.82 pushing up · 1 standing
        P GetUpPose(float t, float breathe)
        {
            t = Mathf.Clamp01(t);
            P Seg(in P a, in P b, float t0, float t1) => P.Mix(a, b, Mathf.SmoothStep(0f, 1f, (t - t0) / (t1 - t0)));
            if (t < 0.08f) return Seg(LyingPose(), StretchPose(), 0f, 0.08f);
            if (t < 0.17f) return Seg(StretchPose(), PropPose(), 0.08f, 0.17f);
            if (t < 0.35f) return Seg(PropPose(), SitUpPose(), 0.17f, 0.35f);
            if (t < 0.47f) return Seg(SitUpPose(), HugPose(), 0.35f, 0.47f);
            if (t < 0.65f) return Seg(HugPose(), SquatPose(), 0.47f, 0.65f);
            if (t < 0.82f) return Seg(SquatPose(), RisePose(), 0.65f, 0.82f);
            return Seg(RisePose(), IdlePose(breathe), 0.82f, 1f);
        }

        // ================================================================== animation

        void AnimateCore(float planarSpeed, float dt, bool instant)
        {
            float B(float rate) => instant ? 1f : 1f - Mathf.Exp(-rate * dt);
            float breathe = Mathf.Sin(Time.time * 1.5f);

            if (Sitting)
            {
                Apply(SitPose(breathe), B(4f));
                return;
            }

            if (GetUp >= 0f)
            {
                var gp = GetUpPose(GetUp, breathe);
                gp.head.y += HeadYaw;
                Apply(gp, B(8f));
                return;
            }

            if (Jump != JumpState.Air)
                animSpeed = instant ? planarSpeed : Mathf.Lerp(animSpeed, planarSpeed, B(8f));
            float k = Mathf.Clamp01(animSpeed / 0.9f);
            float run = Mathf.Clamp01((animSpeed - walkSpeed) / (runSpeed - walkSpeed));
            float stride = Mathf.Lerp(1.45f, 2.4f, run);    // metres per full gait cycle
            if (Jump != JumpState.Air) phase += dt * animSpeed / stride;

            var target = P.Mix(IdlePose(breathe), Locomotion(phase, run, breathe), k);
            float rate = 18f;

            switch (Jump)
            {
                case JumpState.Windup:
                {
                    float u = Mathf.SmoothStep(0f, 1f, stateTimer / WindupTime);
                    target = P.Mix(target, Crouch(target, 0.55f), u);
                    rate = 30f;
                    break;
                }
                case JumpState.Air:
                    target = P.Mix(target, AirPose(velocity.y), Mathf.Clamp01(stateTimer / 0.08f));
                    rate = 12f;
                    break;
                case JumpState.Land:
                {
                    float u = stateTimer / LandDuration;
                    float w = u < 0.2f ? u / 0.2f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.8f);
                    target = P.Mix(target, Crouch(target, 0.3f + 0.6f * landStrength), w);
                    rate = 35f;
                    break;
                }
            }
            target.head.y += HeadYaw;
            Apply(target, B(rate));
        }

        void Apply(in P p, float b)
        {
            Set(hips, p.hips, b); Set(torso, p.torso, b); Set(head, p.head, b);
            Set(thighL, p.thighL, b); Set(thighR, p.thighR, b);
            Set(kneeL, p.kneeL, b); Set(kneeR, p.kneeR, b);
            Set(ankleL, p.ankleL, b); Set(ankleR, p.ankleR, b);
            Set(shoulderL, p.shL, b); Set(shoulderR, p.shR, b);
            Set(elbowL, p.elL, b); Set(elbowR, p.elR, b);
            if (model)
            {
                // root rotation pivots around the hip joint so lying/sitting transitions stay grounded
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(p.rootRot), b);
                Vector3 hipRest = hips ? hips.localPosition : new Vector3(0f, 0.88f, 0f);
                Vector3 pos = p.root + hipRest - model.localRotation * hipRest + Vector3.up * groundOffset;
                model.localPosition = Vector3.Lerp(model.localPosition, pos, b);

                // scripted floor poses: never let any part of the body go through the ground
                if (GetUp >= 0f && !DisableGroundLift)
                {
                    float low = LowestAboveGround();
                    if (low < 0.004f) model.localPosition += Vector3.up * (0.004f - low);
                }
            }
            if (staffRoot) staffRoot.rotation = Quaternion.Slerp(staffRoot.rotation, transform.rotation * Quaternion.Euler(p.staff), b);
        }

        static void Set(Transform t, Vector3 euler, float b)
        {
            if (t) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(euler), b);
        }

        // ================================================================== editor previews

        /// <summary>Snaps the rig to a locomotion/sit pose instantly. atPhase is in gait cycles (0..1).</summary>
        public void PreviewPose(float speed, float atPhase, bool sit)
        {
            Sitting = sit;
            Jump = JumpState.None;
            animSpeed = speed;
            phase = atPhase;
            AnimateCore(speed, 0f, true);
        }

        /// <summary>Snaps to a get-up pose (0 lying … 1 standing).</summary>
        public void PreviewGetUp(float t, float headYaw = 0f)
        {
            Sitting = false;
            Jump = JumpState.None;
            GetUp = t;
            HeadYaw = headYaw;
            SyncGroundForPreview();
            AnimateCore(0f, 0f, true);
            GetUp = -1f;
            HeadYaw = 0f;
        }

        /// <summary>Advances the get-up animation one frame with the normal in-game smoothing (for analysis).</summary>
        public void StepGetUp(float t, float dt)
        {
            Sitting = false;
            Jump = JumpState.None;
            GetUp = t;
            SyncGroundForPreview();
            AnimateCore(0f, dt, false);
            GetUp = -1f;
        }

        void SyncGroundForPreview()
        {
            if (!Application.isPlaying) Physics.SyncTransforms();
            var c = GetComponent<CharacterController>();
            bool was = c && c.enabled;
            if (c) c.enabled = false;
            groundOffset = ProbeGround();
            if (c) c.enabled = was;
        }

        /// <summary>Snaps to a jump pose. Windup: value = progress 0..1; Air: value = vertical speed; Land: value = impact strength.</summary>
        public void PreviewJump(JumpState state, float value)
        {
            Sitting = false;
            animSpeed = 0f;
            Jump = state;
            switch (state)
            {
                case JumpState.Windup: stateTimer = WindupTime * value; break;
                case JumpState.Air: velocity.y = value; stateTimer = 1f; break;
                case JumpState.Land: landStrength = value; stateTimer = LandDuration * 0.2f; break;
            }
            AnimateCore(0f, 0f, true);
        }
    }
}
