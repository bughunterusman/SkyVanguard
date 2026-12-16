using System;
using UnityEngine;

namespace SkyVanguard
{
    [RequireComponent(typeof(Rigidbody), typeof(LandingGear))]
    public sealed class FlightController : MonoBehaviour
    {
        public JetData jet;
        public Transform brakeHinge;
        [Min(0.05f)] public float brakeTravelSeconds = 0.45f;
        [Range(5, 85)] public float brakeOpenAngle = 55f;

        public event Action<string> Crashed;
        public event Action<bool> StallChanged;
        public event Action<FlightController> Sampled;
        public event Action<float, float> HealthChanged;

        public LandingGear Gear { get; private set; }
        public float Speed { get; private set; }
        public float AngleOfAttack { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float LoadG { get; private set; }
        public float Throttle { get; private set; }
        public bool Afterburner { get; private set; }
        public bool Stalled { get; private set; }
        public bool Brake => command.Brake;
        public float BrakeExtension { get; private set; }
        public FlightCommand CurrentCommand => command;
        public float Health { get; private set; }
        public float MaxHealth => jet != null ? jet.maxHealth : 100f;
        public bool IsFailed => failed;
        public Vector3 Velocity => body.linearVelocity;
        public float Bank => Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;
        public float LastHitTime { get; private set; } = -10f;
        public Vector3 ThreatPosition { get; private set; }
        public float ThreatUntil { get; private set; }

        public void WarnOfFire(Vector3 position, float duration)
        {
            ThreatPosition = position;
            ThreatUntil = Mathf.Max(ThreatUntil, Time.time + duration);
        }

        private FlightCommand command;
        private Rigidbody body;
        private Vector3 lastVelocity;
        private bool failed;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            Gear = GetComponent<LandingGear>();
            ApplyJetConfig(jet);
            lastVelocity = body.linearVelocity;
        }

        public void ApplyJetConfig(JetData newJet)
        {
            if (newJet == null) return;
            jet = newJet;
            if (body == null) body = GetComponent<Rigidbody>();
            body.mass = jet.mass;
            body.useGravity = true;
            body.linearDamping = body.angularDamping = 0f;
            body.maxLinearVelocity = jet.maxSpeed;
            body.centerOfMass = Vector3.zero;
            Health = jet.maxHealth;
            HealthChanged?.Invoke(Health, jet.maxHealth);
        }

        // A player or a future AI can hold a command across any number of physics ticks.
        public void SetCommand(FlightCommand value) => command = value;
        public void ToggleGear() => Gear.Toggle();

        public void StartAirborne(Vector3 position, float speed)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (Gear == null) Gear = GetComponent<LandingGear>();
            body.position = position;
            body.rotation = Quaternion.Euler(-2f, 0f, 0f);
            body.linearVelocity = Vector3.forward * speed;
            body.angularVelocity = Vector3.zero;
            lastVelocity = body.linearVelocity;
            Throttle = 0.68f;
            Gear.StowForAirStart();
        }

        public void TakeDamage(float amount, string source = "Enemy fire")
        {
            if (failed || amount <= 0f) return;
            LastHitTime = Time.time;
            GetComponent<ChaseCameraRig>()?.AddShake(0.105f);
            if (amount < Health) GetComponent<JetAudioController>()?.PlayImpact();
            Health = Mathf.Max(0f, Health - amount);
            HealthChanged?.Invoke(Health, MaxHealth);
            if (Health <= 0f)
                Fail($"Destroyed by {source}");
        }

        public void Repair(float amount)
        {
            if (failed || amount <= 0f) return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            HealthChanged?.Invoke(Health, MaxHealth);
        }

        private void FixedUpdate()
        {
            if (failed || jet == null) return;
            float dt = Time.fixedDeltaTime;
            Vector3 velocity = body.linearVelocity;
            Speed = velocity.magnitude;
            VerticalSpeed = velocity.y;
            Vector3 properAcceleration = (velocity - lastVelocity) / dt - Physics.gravity;
            LoadG = Vector3.Dot(properAcceleration, transform.up) / Physics.gravity.magnitude;
            lastVelocity = velocity;

            string impact = Gear.Step(body, command.Brake, dt);
            if (impact != null) { Fail(impact); return; }

            Vector3 local = transform.InverseTransformDirection(velocity);
            AngleOfAttack = Speed > 1f ? Mathf.Atan2(-local.y, local.z) * Mathf.Rad2Deg : 0f;
            UpdateStall();

            BrakeExtension = Mathf.MoveTowards(BrakeExtension, command.Brake ? 1f : 0f, dt / brakeTravelSeconds);
            if (brakeHinge != null)
                brakeHinge.localEulerAngles = new Vector3(brakeOpenAngle * BrakeExtension, 0f, 0f);

            ApplyForces(local, velocity, dt);
            DriveRotation(dt, local);
            Sampled?.Invoke(this);
        }

        private void UpdateStall()
        {
            float angle = Mathf.Abs(AngleOfAttack);
            bool next = Stalled
                ? Speed < jet.recoverySpeed || angle > jet.recoveryAngle
                : Speed < jet.stallSpeed || angle > jet.stallAngle;
            next &= !Gear.Grounded;
            if (next == Stalled) return;
            Stalled = next;
            StallChanged?.Invoke(next);
        }

        private void ApplyForces(Vector3 local, Vector3 velocity, float dt)
        {
            Throttle = Mathf.Clamp01(Throttle + command.ThrottleChange * jet.throttleChangePerSecond * dt);
            Afterburner = Throttle >= 1f && command.ThrottleChange > 0.90f;
            float densityRatio = Mathf.Exp(-Mathf.Max(0f, body.position.y) / jet.densityScaleHeight);
            float thrust = Afterburner ? jet.afterburnerThrust : jet.maxThrust * Throttle;
            body.AddForce(transform.forward * (thrust * densityRatio));
            if (Speed < 0.1f) return;

            float qArea = 0.5f * jet.seaLevelDensity * densityRatio * Speed * Speed * jet.wingArea;
            Vector3 direction = velocity / Speed;
            float liftCoefficient = local.z > 0f ? jet.liftCurve.Evaluate(AngleOfAttack) : 0f;
            float liftLimit = body.mass * Physics.gravity.magnitude * jet.gLimit;
            // Extra arcade pitch authority only at large stick deflections in stable flight.
            // The airfoil alone saturates particularly early when pushing the nose down.
            float lift = qArea * liftCoefficient;
            if (!Gear.Grounded && !Stalled && local.z > 0f)
            {
                float input = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, Mathf.Abs(command.Pitch)));
                float authority = Mathf.InverseLerp(jet.recoverySpeed, jet.bestTurnMin, Speed);
                float extraLoad = command.Pitch > 0f ? 1.85f : -1.55f;
                lift += body.mass * Physics.gravity.magnitude * input * authority * extraLoad;
            }
            lift = Mathf.Clamp(lift, -liftLimit, liftLimit);
            Vector3 liftAxis = Vector3.ProjectOnPlane(transform.up, direction).normalized;
            // Drag increases when the wing works harder, so a sustained turn bleeds speed.
            float drag = jet.baseDrag + jet.inducedDrag * liftCoefficient * liftCoefficient;
            drag += jet.gearDrag * Gear.Extension + jet.brakeDrag * BrakeExtension;
            Vector3 sideAxis = Vector3.ProjectOnPlane(transform.right, direction).normalized;
            float sideForce = -qArea * jet.sideForceCoefficient * local.x / Speed;
            body.AddForce(liftAxis * lift - direction * (qArea * drag) + sideAxis * sideForce);
        }

        private void DriveRotation(float dt, Vector3 local)
        {
            float authority = Mathf.Lerp(jet.lowSpeedAuthority, 1f, Mathf.InverseLerp(jet.stallSpeed, jet.bestTurnMin, Speed));
            float highSpeed = Mathf.InverseLerp(jet.bestTurnMax, jet.maxSpeed, Speed);
            authority *= Mathf.Lerp(1f, jet.topSpeedAuthority, highSpeed);
            if (Stalled) authority *= jet.stalledAuthority;
            float pitch = -command.Pitch * jet.pitchRate * authority;
            float roll = -command.Roll * jet.rollRate * authority * 1.25f;
            float yaw = command.Yaw * jet.yawRate * authority;
            if (Gear.Grounded)
            {
                // Allow rotation around the main wheels as takeoff speed approaches.
                float rotate = Mathf.InverseLerp(jet.rotationSpeed * 0.78f, jet.rotationSpeed, Speed);
                pitch = Mathf.Min(0f, -command.Pitch) * jet.pitchRate * rotate;
                if (GameSessionData.FlightAssist)
                    pitch = Mathf.Max(pitch, -Mathf.Max(0f, 12f - Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg) * 3f);
                roll = 0f;
                float steering = GameSessionData.FlightAssist ? Mathf.Clamp(command.Yaw + command.Roll, -1f, 1f) : command.Yaw;
                yaw = steering * Gear.taxiYawRate * Mathf.Clamp01(Speed / 8f) / (1f + Speed * 0.018f);
            }
            else if (GameSessionData.FlightAssist && local.z > 1f)
            {
                // Bank command with automatic rollout. Lift still comes from the wing curve.
                float maxRoll = 1.25f * jet.rollRate * Mathf.Max(0.35f, authority);
                // Keep small corrections gentle. Full stick commands a tighter, higher-load turn.
                float turnBoost = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, Mathf.Abs(command.Roll)));
                float bankGoal = Stalled ? 0f : (68f + 9f * turnBoost) * command.Roll;
                roll = -Mathf.Clamp(Mathf.DeltaAngle(Bank, bankGoal) * 5.2f, -maxRoll, maxRoll);
                float slip = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                yaw = Mathf.Clamp(yaw + slip * 2.8f, -jet.yawRate, jet.yawRate);

                float density = jet.seaLevelDensity * Mathf.Exp(-Mathf.Max(0f, body.position.y) / jet.densityScaleHeight);
                float qArea = 0.5f * density * Speed * Speed * jet.wingArea;
                float gravity = Physics.gravity.magnitude;
                float levelLoad = 1f / Mathf.Max(0.225f, transform.up.y);
                float path = Mathf.Asin(Mathf.Clamp(VerticalSpeed / Speed, -1f, 1f)) * Mathf.Rad2Deg;
                float damping = Mathf.Clamp(path * 0.19f, -2.25f, 2.4f) * (1f - Mathf.Abs(command.Pitch));
                float requestedG = levelLoad - damping + command.Pitch * (command.Pitch > 0f ? 5.5f : 3.5f);
                float coefficient = Mathf.Min(requestedG, jet.gLimit) * body.mass * gravity / Mathf.Max(1f, qArea);
                // Invert the monotonic, pre-stall section of this aircraft's lift curve.
                float lo = -9f, hi = Mathf.Min(16f, jet.stallAngle - 5f);
                for (int i = 0; i < 8; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (jet.liftCurve.Evaluate(mid) < coefficient) lo = mid;
                    else hi = mid;
                }
                float targetAoA = Stalled ? 3f : (lo + hi) * 0.5f;
                float pathRate = (LoadG - transform.up.y) * gravity * Mathf.Rad2Deg / Mathf.Max(60f, Speed);
                float pitchBoost = Stalled ? 1f : 1f + 0.32f * command.Pitch * command.Pitch;
                float maxPitch = jet.pitchRate * Mathf.Max(0.48f, authority) * pitchBoost;
                pitch = Mathf.Clamp((AngleOfAttack - targetAoA) * 4.4f * pitchBoost - pathRate, -maxPitch, maxPitch);
            }
            else if (!Stalled)
            {
                pitch *= 1.22f + 0.30f * command.Pitch * command.Pitch;
                yaw *= 1.20f;
            }
            else
            {
                pitch += jet.stallDropRate * Mathf.InverseLerp(-0.9f, -0.1f, transform.forward.y);
            }
            Vector3 target = new Vector3(pitch, yaw, roll) * Mathf.Deg2Rad;
            Vector3 current = transform.InverseTransformDirection(body.angularVelocity);
            float response = jet.rateResponseSeconds * (GameSessionData.FlightAssist ? 0.46f : 0.85f);
            float blend = 1f - Mathf.Exp(-dt / response);
            body.AddRelativeTorque((target - current) * blend, ForceMode.VelocityChange);
        }

        private void OnCollisionEnter(Collision contact)
        {
            // Wheels are raycast springs. A solid collider hitting terrain is an airframe strike.
            if ((Gear.ground.value & (1 << contact.gameObject.layer)) != 0)
            {
                Fail(Gear.Down ? "Airframe struck the ground" : "Gear-up landing");
                return;
            }
            if (contact.gameObject.layer == LayerMask.NameToLayer("Enemy"))
            {
                TakeDamage(45f, "Mid-air collision");
            }
        }

        private void Fail(string reason)
        {
            if (failed) return;
            failed = true;
            if (Health > 0f)
            {
                Health = 0f;
                HealthChanged?.Invoke(0f, MaxHealth);
            }
            Vector3 center = transform.position + Vector3.up * 1.25f;
            GetComponent<ChaseCameraRig>()?.ShowCrash(center);
            ExplosionVfx.SpawnCrash(center);
            Crashed?.Invoke(reason);
        }
    }
}
