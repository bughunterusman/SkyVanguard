using UnityEngine;

namespace SkyVanguard
{
    public sealed class WeaponSystem : MonoBehaviour
    {
        public GameObject cannonTracerPrefab;
        public GameObject missilePrefab;
        public GameObject explosionPrefab;
        public float cannonCooldown = 0.08f;
        public float missileCooldown = 0.85f;
        public float lockRange = 6500f;
        public float lockConeDegrees = 22f;
        public float lockDuration = 0.78f;

        public int CannonAmmo { get; private set; } = 480;
        public int MissileAmmo { get; private set; } = 6;
        public TargetMarker CurrentTarget { get; private set; }
        public float LockProgress { get; private set; }
        public bool IsLocked => CurrentTarget != null && LockProgress >= 1f;

        private FlightController flight;
        private Rigidbody body;
        private JetAudioController audioCtrl;
        private ChaseCameraRig camRig;
        private LayerMask targetMask;
        private float nextCannonTime;
        private float nextMissileTime;
        private int pylonSign = 1;

        private void Awake()
        {
            flight = GetComponent<FlightController>();
            body = GetComponent<Rigidbody>();
            audioCtrl = GetComponent<JetAudioController>();
            camRig = GetComponent<ChaseCameraRig>();
            targetMask = LayerMask.GetMask("Enemy", "Terrain");
        }

        private void Start()
        {
            if (flight != null && flight.jet != null)
            {
                CannonAmmo = flight.jet.cannonAmmo;
                MissileAmmo = flight.jet.missileCount;
            }
        }

        private void Update()
        {
            if (GameManager.Current == null || GameManager.Current.State != GameState.Playing) return;
            UpdateTargetLock(Time.deltaTime);
        }

        public void HandleInputs(bool cannonHeld, bool missilePressed)
        {
            if (cannonHeld && Time.time >= nextCannonTime && CannonAmmo > 0)
                FireCannon();
            if (missilePressed && Time.time >= nextMissileTime && MissileAmmo > 0)
                FireMissile();
        }

        public void CycleTarget()
        {
            var targets = TargetMarker.ActiveTargets;
            if (targets.Count == 0) { CurrentTarget = null; LockProgress = 0f; return; }

            int startIdx = CurrentTarget != null ? targets.IndexOf(CurrentTarget) : -1;
            for (int offset = 1; offset <= targets.Count; offset++)
            {
                TargetMarker candidate = targets[(startIdx + offset) % targets.Count];
                if (candidate != null && candidate.IsTargetable)
                {
                    CurrentTarget = candidate;
                    LockProgress = 0f;
                    return;
                }
            }
        }

        private void UpdateTargetLock(float dt)
        {
            if (CurrentTarget == null || !CurrentTarget.IsTargetable)
            {
                CurrentTarget = FindBestTarget();
                LockProgress = 0f;
            }
            if (CurrentTarget == null)
            {
                LockProgress = 0f;
                return;
            }

            Vector3 toTarget = CurrentTarget.AimPoint - transform.position;
            float dist = toTarget.magnitude;
            float angle = Vector3.Angle(transform.forward, toTarget);

            if (dist <= lockRange && angle <= lockConeDegrees &&
                !Physics.Linecast(transform.position, CurrentTarget.AimPoint,
                                  flight.Gear.ground, QueryTriggerInteraction.Ignore))
            {
                LockProgress = Mathf.MoveTowards(LockProgress, 1f, dt / lockDuration);
                if (audioCtrl != null && LockProgress > 0.15f)
                    audioCtrl.PlayLockPulse(LockProgress >= 1f);
            }
            else
            {
                LockProgress = Mathf.MoveTowards(LockProgress, 0f, dt * 1.8f);
                // Auto-switch if another valid target is closer to nose
                if (angle > 55f)
                {
                    TargetMarker better = FindBestTarget();
                    if (better != null && better != CurrentTarget)
                    {
                        CurrentTarget = better;
                        LockProgress = 0f;
                    }
                }
            }
        }

        private TargetMarker FindBestTarget()
        {
            TargetMarker best = null;
            float bestScore = float.MaxValue;
            var targets = TargetMarker.ActiveTargets;
            for (int i = 0; i < targets.Count; i++)
            {
                TargetMarker t = targets[i];
                if (t == null || !t.IsTargetable) continue;
                Vector3 delta = t.AimPoint - transform.position;
                float dist = delta.magnitude;
                if (dist > 12000f) continue;
                float angle = Vector3.Angle(transform.forward, delta);
                float score = angle * 65f + dist * 0.1f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        private void FireCannon()
        {
            nextCannonTime = Time.time + cannonCooldown;
            CannonAmmo--;
            Vector3 muzzlePos = transform.position + transform.forward * 4.5f + transform.up * -0.15f;
            Vector3 spreadDir = (transform.forward + Random.insideUnitSphere * 0.008f).normalized;
            GameObject go = cannonTracerPrefab != null
                ? Instantiate(cannonTracerPrefab, muzzlePos, Quaternion.LookRotation(spreadDir))
                : CreateFallbackTracer(muzzlePos, spreadDir);

            var tracer = go.GetComponent<CannonTracer>();
            if (tracer != null)
            {
                Vector3 vel = body != null ? body.linearVelocity : transform.forward * 150f;
                tracer.Launch(vel, spreadDir, targetMask, audioCtrl);
            }
            if (audioCtrl != null) audioCtrl.PlayCannon();
            if (camRig != null) camRig.AddShake(0.045f);
        }

        private void FireMissile()
        {
            nextMissileTime = Time.time + missileCooldown;
            MissileAmmo--;
            pylonSign *= -1;
            Vector3 spawnPos = transform.position + transform.right * (1.7f * pylonSign) + transform.up * -0.35f + transform.forward * 0.5f;
            GameObject go = missilePrefab != null
                ? Instantiate(missilePrefab, spawnPos, transform.rotation)
                : CreateFallbackMissile(spawnPos, transform.rotation);

            var missile = go.GetComponent<MissileProjectile>();
            if (missile != null)
            {
                Transform lockTarget = IsLocked && CurrentTarget != null ? CurrentTarget.transform : null;
                Vector3 vel = body != null ? body.linearVelocity : transform.forward * 150f;
                missile.Launch(vel, lockTarget, targetMask, explosionPrefab);
            }
            if (audioCtrl != null) audioCtrl.PlayMissile();
            if (camRig != null) camRig.AddShake(0.11f);
        }

        private static GameObject CreateFallbackTracer(Vector3 pos, Vector3 dir)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            go.transform.localScale = new Vector3(0.22f, 0.22f, 4.2f);
            go.GetComponent<Renderer>().sharedMaterial = JetVisualBuilder.MakeEmissiveMat("TracerMat", new Color(1f, 0.85f, 0.35f), new Color(3.2f, 2.0f, 0.4f));
            go.AddComponent<CannonTracer>();
            return go;
        }

        private static GameObject CreateFallbackMissile(Vector3 pos, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(0.28f, 0.28f, 1.8f);
            go.GetComponent<Renderer>().sharedMaterial = JetVisualBuilder.MakeMat("MissileBody", Color.white, 0.4f, 0.4f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 1.4f;
            trail.startWidth = 0.45f;
            trail.endWidth = 0.05f;
            trail.sharedMaterial = JetVisualBuilder.MakeEmissiveMat("MissileTrail", new Color(1f, 0.72f, 0.35f), new Color(2.5f, 1.1f, 0.3f));
            go.AddComponent<MissileProjectile>();
            return go;
        }
    }
}
