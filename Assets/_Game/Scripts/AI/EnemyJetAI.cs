using UnityEngine;

namespace SkyVanguard
{
    [RequireComponent(typeof(Damageable), typeof(TargetMarker))]
    public sealed class EnemyJetAI : MonoBehaviour
    {
        public float cruiseSpeed = 148f;
        public float turnSpeedDegrees = 42f;
        public float engageRange = 2200f;
        public float fireRange = 1450f;
        public float minAltitude = 260f;
        public float fireInterval = 1.4f;
        public Vector3 patrolCenter = new Vector3(0f, 650f, 2600f);
        public float patrolRadius = 1500f;
        public bool aggressive = true;
        public int Slot { get; set; }
        public bool Attacking => burst > 0 || Time.time < firingUntil;

        private FlightController player;
        private JetAudioController audioCtrl;
        private Vector3 waypoint, chaseRight = Vector3.right;
        private float orbitAngle, rollVisual, speed, airborneTime;
        private float nextBurst, nextShot, firingUntil, avoidUntil, clearance;
        private int burst, terrainMask, hitMask;
        private bool engaged;
        private float Side => Slot % 2 == 0 ? 1f : -1f;

        private void Start()
        {
            if (GetComponentInChildren<MeshRenderer>() == null)
                JetVisualBuilder.BuildEnemyJet(transform);

            player = GameManager.Current != null ? GameManager.Current.player : null;
            if (player != null) audioCtrl = player.GetComponent<JetAudioController>();
            terrainMask = LayerMask.GetMask("Terrain");
            hitMask = terrainMask | LayerMask.GetMask("Player");
            speed = cruiseSpeed;
            orbitAngle = Slot * 2.4f;
            PickNextPatrolPoint();
        }

        private void FixedUpdate()
        {
            var game = GameManager.Current;
            if (game == null || game.State != GameState.Playing || player == null || player.IsFailed) return;
            float dt = Time.fixedDeltaTime;
            Vector3 pos = transform.position;
            Vector3 delta = player.transform.position - pos;
            float range = delta.magnitude;
            bool flying = !player.Gear.Grounded && player.Speed > 65f && player.transform.position.y > 30f;
            airborneTime = flying ? airborneTime + dt : 0f;
            if (aggressive && flying && range < engageRange) engaged = true;

            Vector3 goal = waypoint;
            float requestedSpeed = cruiseSpeed;
            bool chasing = engaged && aggressive && flying;
            if (chasing)
            {
                goal = ChaseGoal(pos, dt, out requestedSpeed);
            }
            else if ((pos - waypoint).sqrMagnitude < 280f * 280f)
                PickNextPatrolPoint();

            goal.y = Mathf.Max(minAltitude, goal.y);
            // Probe ridges ahead as well as the floor directly below the jet.
            if (Time.time >= avoidUntil)
            {
                avoidUntil = Time.time + 0.12f;
                clearance = minAltitude;
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 sample = pos + transform.forward * (speed * i * 0.94f);
                    sample.y = 3600f;
                    if (Physics.Raycast(sample, Vector3.down, out RaycastHit floor, 3800f, terrainMask, QueryTriggerInteraction.Ignore))
                        clearance = Mathf.Max(clearance, floor.point.y + 125f);
                }
            }
            bool climb = pos.y < clearance;
            if (climb)
            {
                goal = pos + Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * 365f;
                goal.y = clearance + 125f;
            }

            Vector3 forward = transform.forward;
            Vector3 desired = (goal - pos).normalized;
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up),
                                             Vector3.ProjectOnPlane(desired, Vector3.up), Vector3.up);
            rollVisual = Mathf.MoveTowards(rollVisual, Mathf.Clamp(-turn * 1.85f, -68f, 68f), dt * 112f);
            // Banking should never consume the steering rate.
            float turnRate = chasing && !climb ? turnSpeedDegrees * 1.35f : turnSpeedDegrees;
            Vector3 heading = Vector3.RotateTowards(forward, desired, turnRate * Mathf.Deg2Rad * dt, 0f);
            if (heading.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(heading) * Quaternion.AngleAxis(rollVisual, Vector3.forward);
            speed = Mathf.MoveTowards(speed, requestedSpeed, dt * (chasing ? 58f : 32f));
            transform.position += transform.forward * (speed * dt);

            bool clear = engaged && aggressive && !climb && airborneTime > 2.8f + Slot * 0.65f
                         && range > 335f && range < fireRange
                         && Vector3.Dot(transform.forward, delta.normalized) > 0.91f
                         && !Physics.Linecast(pos, player.transform.position, terrainMask, QueryTriggerInteraction.Ignore);
            if (!clear) { burst = 0; return; }
            if (burst == 0 && Time.time >= nextBurst)
            {
                burst = 4;
                nextShot = Time.time + 0.38f;
                nextBurst = nextShot + fireInterval + 1.55f + 0.29f * Slot;
                player.WarnOfFire(pos, range / EnemyProjectile.Speed + 0.85f);
            }
            if (burst > 0 && Time.time >= nextShot)
            {
                if (burst == 4 && audioCtrl != null)
                    audioCtrl.PlayIncoming(Vector3.Dot(player.transform.right, -delta.normalized));
                FireRound();
                nextShot = Time.time + 0.12f;
                firingUntil = Time.time + 0.28f;
                burst--;
            }
        }

        private Vector3 ChaseGoal(Vector3 pos, float dt, out float requestedSpeed)
        {
            // Follow the flight path, so rolling the player's wings doesn't swing the formation.
            Vector3 travel = player.Velocity.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, travel);
            if (right.sqrMagnitude > 0.04f)
                chaseRight = Vector3.RotateTowards(chaseRight, right.normalized, dt * 2f, 0f);

            float trail = 410f + Slot * 85f;
            Vector3 slot = player.transform.position - travel * trail
                         + chaseRight * (Side * (95f + Slot * 40f))
                         + Vector3.up * (30f + Slot * 35f);
            Vector3 error = slot - pos;
            float gap = Vector3.Dot(error, travel);
            // Match speed in position, close gaps after a sprint, and slow on an overshoot.
            float catchUp = Mathf.Clamp(gap * 0.38f, -90f, 105f);
            requestedSpeed = Mathf.Max(cruiseSpeed * 0.72f, player.Speed + catchUp);
            float approach = Mathf.InverseLerp(-trail, -trail - 500f, gap);
            requestedSpeed = Mathf.Lerp(requestedSpeed, cruiseSpeed * 1.3f, approach);
            return slot + player.Velocity * 1.25f + chaseRight * (Side * 170f * approach);
        }

        private void PickNextPatrolPoint()
        {
            orbitAngle += 1.35f;
            waypoint = patrolCenter + new Vector3(Mathf.Cos(orbitAngle) * patrolRadius,
                Mathf.Sin(orbitAngle * 2f) * 115f, Mathf.Sin(orbitAngle) * patrolRadius);
            waypoint.y = Mathf.Max(waypoint.y, minAltitude + 100f);
        }

        private void FireRound()
        {
            Vector3 origin = transform.position + transform.forward * 6f;
            Vector3 aim = player.transform.position - origin;
            // Estimate travel time once per shot. A course change can evade a burst.
            float travel = aim.magnitude / EnemyProjectile.Speed;
            for (int i = 0; i < 3; i++)
                travel = (aim + player.Velocity * travel).magnitude / EnemyProjectile.Speed;
            Vector3 intended = (aim + player.Velocity * travel).normalized;
            if (Vector3.Dot(transform.forward, intended) < 0.88f) return;
            float spread = burst == 3 ? 0.004f : 0.014f;
            Vector3 dir = (intended + Random.insideUnitSphere * spread).normalized;
            if (MissionController.Current != null)
                EnemyProjectile.Spawn(origin, dir, hitMask, MissionController.Current.HostileTracer);
        }
    }
}
