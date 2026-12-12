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
            DriveRotation(dt);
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
            float lift = Mathf.Clamp(qArea * liftCoefficient, -liftLimit, liftLimit);
            Vector3 liftAxis = Vector3.ProjectOnPlane(transform.up, direction).normalized;
            // Drag increases when the wing works harder, so a sustained turn bleeds speed.
            float drag = jet.baseDrag + jet.inducedDrag * liftCoefficient * liftCoefficient;
            drag += jet.gearDrag * Gear.Extension + jet.brakeDrag * BrakeExtension;
            Vector3 sideAxis = Vector3.ProjectOnPlane(transform.right, direction).normalized;
            float sideForce = -qArea * jet.sideForceCoefficient * local.x / Speed;
            body.AddForce(liftAxis * lift - direction * (qArea * drag) + sideAxis * sideForce);
        }

        private void DriveRotation(float dt)
        {
            float authority = Mathf.Lerp(jet.lowSpeedAuthority, 1f, Mathf.InverseLerp(jet.stallSpeed, jet.bestTurnMin, Speed));
            float highSpeed = Mathf.InverseLerp(jet.bestTurnMax, jet.maxSpeed, Speed);
            authority *= Mathf.Lerp(1f, jet.topSpeedAuthority, highSpeed);
            if (Stalled) authority *= jet.stalledAuthority;
            float pitch = -command.Pitch * jet.pitchRate * authority;
            float roll = -command.Roll * jet.rollRate * authority;
            float yaw = command.Yaw * jet.yawRate * authority;
            if (Gear.Grounded)
            {
                // Allow rotation around the main wheels as takeoff speed approaches.
                float rotate = Mathf.InverseLerp(jet.rotationSpeed * 0.78f, jet.rotationSpeed, Speed);
                pitch = Mathf.Min(0f, -command.Pitch) * jet.pitchRate * rotate;
                roll = 0f;
                yaw = command.Yaw * Gear.taxiYawRate * Mathf.Clamp01(Speed / 8f);
            }
            else if (Stalled)
            {
                pitch += jet.stallDropRate * Mathf.InverseLerp(-0.9f, -0.1f, transform.forward.y);
            }
            Vector3 target = new Vector3(pitch, yaw, roll) * Mathf.Deg2Rad;
            Vector3 current = transform.InverseTransformDirection(body.angularVelocity);
            float blend = 1f - Mathf.Exp(-dt / jet.rateResponseSeconds);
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
            Crashed?.Invoke(reason);
        }
    }
}
