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

        private Transform player;
        private Vector3 waypoint;
        private float orbitAngle;
        private float nextFireTime;
        private float rollVisual;
        private LayerMask playerMask;
        private Material enemyTracerMat;

        private void Awake()
        {
            playerMask = LayerMask.GetMask("Player");
            orbitAngle = Random.Range(0f, Mathf.PI * 2f);
            enemyTracerMat = JetVisualBuilder.MakeEmissiveMat("EnemyTracerMat", new Color(1f, 0.22f, 0.16f), new Color(3.2f, 0.4f, 0.2f));
        }

        private void Start()
        {
            if (GetComponentInChildren<MeshRenderer>() == null)
                JetVisualBuilder.BuildEnemyJet(transform);

            if (GameManager.Current != null && GameManager.Current.player != null)
                player = GameManager.Current.player.transform;

            PickNextPatrolPoint();
        }

        private void Update()
        {
            if (GameManager.Current == null || GameManager.Current.State != GameState.Playing) return;
            if (player == null && GameManager.Current.player != null)
                player = GameManager.Current.player.transform;

            float dt = Time.deltaTime;
            Vector3 desiredPoint = waypoint;

            if (aggressive && player != null)
            {
                float distToPlayer = Vector3.Distance(transform.position, player.position);
                if (distToPlayer < engageRange)
                {
                    // Lead pursuit unless too close (break off to avoid head-on ramming)
                    desiredPoint = distToPlayer < 320f
                        ? patrolCenter + new Vector3(Mathf.Cos(orbitAngle) * patrolRadius, 120f, Mathf.Sin(orbitAngle) * patrolRadius)
                        : player.position + player.forward * 90f;
                }
                else if (Vector3.Distance(transform.position, waypoint) < 280f)
                {
                    PickNextPatrolPoint();
                }

                // Fire red tracer bursts when aligned within firing cone
                Vector3 toPlayer = player.position - transform.position;
                if (distToPlayer < fireRange && distToPlayer > 160f && Vector3.Angle(transform.forward, toPlayer) < 16f && Time.time >= nextFireTime)
                {
                    nextFireTime = Time.time + fireInterval;
                    FireEnemyBurst(toPlayer.normalized);
                }
            }
            else if (Vector3.Distance(transform.position, waypoint) < 280f)
            {
                PickNextPatrolPoint();
            }

            // Enforce minimum safe altitude above terrain
            if (transform.position.y < minAltitude)
                desiredPoint.y = Mathf.Max(desiredPoint.y, minAltitude + 180f);

            Vector3 dir = (desiredPoint - transform.position).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
                Vector3 flatDir = new Vector3(dir.x, 0f, dir.z).normalized;
                float signedTurn = flatFwd.sqrMagnitude > 0.01f && flatDir.sqrMagnitude > 0.01f
                    ? Vector3.SignedAngle(flatFwd, flatDir, Vector3.up)
                    : 0f;

                float targetBank = Mathf.Clamp(-signedTurn * 1.4f, -62f, 62f);
                rollVisual = Mathf.Lerp(rollVisual, targetBank, dt * 3.5f);

                Quaternion lookRot = Quaternion.LookRotation(dir);
                Quaternion desiredRot = lookRot * Quaternion.Euler(0f, 0f, rollVisual);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, turnSpeedDegrees * dt);
            }

            transform.position += transform.forward * (cruiseSpeed * dt);
        }

        private void PickNextPatrolPoint()
        {
            orbitAngle += Random.Range(0.9f, 1.8f);
            waypoint = patrolCenter + new Vector3(
                Mathf.Cos(orbitAngle) * patrolRadius,
                Random.Range(-120f, 240f),
                Mathf.Sin(orbitAngle) * patrolRadius);
            waypoint.y = Mathf.Max(waypoint.y, minAltitude + 100f);
        }

        private void FireEnemyBurst(Vector3 direction)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "EnemyTracer";
            go.transform.position = transform.position + transform.forward * 5.2f;
            go.transform.localScale = new Vector3(0.32f, 0.32f, 5f);
            go.GetComponent<Renderer>().sharedMaterial = enemyTracerMat;
            var proj = go.AddComponent<EnemyProjectile>();
            Vector3 spread = (direction + Random.insideUnitSphere * 0.035f).normalized;
            proj.Launch(spread, playerMask);
        }
    }
}
