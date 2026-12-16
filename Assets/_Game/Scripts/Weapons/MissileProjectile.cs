using UnityEngine;

namespace SkyVanguard
{
    public sealed class MissileProjectile : MonoBehaviour
    {
        public float maxSpeed = 620f;
        public float acceleration = 280f;
        public float turnRateDegrees = 105f;
        public float damage = 120f;
        public float proximityRadius = 24f;
        public float lifetime = 8.5f;
        public GameObject explosionPrefab;
        public LayerMask hitMask;

        private Transform target;
        private TargetMarker marker;
        private float currentSpeed;
        private float age;
        private bool detonated;

        public void Launch(Vector3 startVelocity, Transform lockTarget, LayerMask mask, GameObject explosionFx)
        {
            target = lockTarget;
            marker = target != null ? target.GetComponent<TargetMarker>() : null;
            currentSpeed = Mathf.Max(startVelocity.magnitude + 45f, 180f);
            hitMask = mask;
            if (explosionFx != null) explosionPrefab = explosionFx;
        }

        // The arcade attack follows a timed arc, then commits to a lane so a turn can dodge it.
        private FlightController hostileTarget;
        private Vector3 startPoint, endPoint;
        private const float AttackDuration = 2.6f;
        private const float DodgeWindow = 1.5f;

        public static MissileProjectile SpawnHostile(GameObject prefab, Vector3 origin, FlightController player, Material flare)
        {
            var go = prefab != null ? Instantiate(prefab, origin, Quaternion.identity) : new GameObject();
            go.name = "Incoming missile";
            go.transform.position = origin;
            var shot = go.GetComponent<MissileProjectile>() ?? go.AddComponent<MissileProjectile>();
            shot.hostileTarget = player;
            shot.startPoint = origin;
            shot.hitMask = LayerMask.GetMask("Terrain");
            var trail = go.GetComponent<TrailRenderer>() ?? go.AddComponent<TrailRenderer>();
            trail.Clear();
            trail.sharedMaterial = flare;
            trail.time = 0.38f;
            trail.startWidth = 3f;
            trail.endWidth = 0.05f;
            trail.emitting = true;
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.GetComponent<Collider>().enabled = false;
            glow.transform.SetParent(go.transform, false);
            glow.transform.localScale = Vector3.one * 4f;
            glow.GetComponent<Renderer>().sharedMaterial = flare;
            return shot;
        }

        private void UpdateHostile(float dt)
        {
            var game = GameManager.Current;
            if (game == null || game.State != GameState.Playing || hostileTarget.IsFailed)
            {
                Destroy(gameObject);
                return;
            }
            float remaining = AttackDuration - age;
            if (remaining >= DodgeWindow)
                endPoint = hostileTarget.transform.position + hostileTarget.Velocity * remaining;
            age += dt;
            float t = Mathf.Clamp01(age / AttackDuration);
            Vector3 next = Vector3.Lerp(startPoint, endPoint, t) + Vector3.up * (560f * t * (1f - t));
            Vector3 step = next - transform.position;
            if (Physics.Linecast(transform.position, next, out RaycastHit terrain, hitMask, QueryTriggerInteraction.Ignore))
            {
                Detonate(terrain.point);
                return;
            }
            if (step.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(step);
            transform.position = next;
            if ((next - hostileTarget.transform.position).sqrMagnitude < 12f * 12f)
            {
                hostileTarget.TakeDamage(hostileTarget.MaxHealth, "enemy missile");
                Detonate(next, true);
            }
            else if (t >= 1f) Detonate(next);
        }

        private void FixedUpdate()
        {
            if (detonated) return;
            if (hostileTarget != null)
            {
                UpdateHostile(Time.fixedDeltaTime);
                return;
            }
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= lifetime)
            {
                Detonate(transform.position);
                return;
            }

            currentSpeed = Mathf.Min(maxSpeed, currentSpeed + acceleration * dt);

            if (target != null)
            {
                Vector3 point = marker != null ? marker.AimPoint : target.position;
                Vector3 toTarget = (point - transform.position).normalized;
                Quaternion desired = Quaternion.LookRotation(toTarget);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnRateDegrees * dt);

                if (Vector3.Distance(transform.position, point) <= proximityRadius)
                {
                    var dmg = target.GetComponentInParent<Damageable>();
                    if (dmg != null && !dmg.IsDead) dmg.TakeDamage(damage);
                    Detonate(point, dmg != null && dmg.IsDead);
                    return;
                }
            }

            Vector3 step = transform.forward * (currentSpeed * dt);
            float dist = step.magnitude;
            if (dist > 0.01f && Physics.SphereCast(transform.position, 2.5f, transform.forward, out RaycastHit hit, dist, hitMask, QueryTriggerInteraction.Collide))
            {
                var dmg = hit.collider.GetComponentInParent<Damageable>();
                if (dmg != null && !dmg.IsDead) dmg.TakeDamage(damage);
                Detonate(hit.point, dmg != null && dmg.IsDead);
                return;
            }

            transform.position += step;
        }

        private void Detonate(Vector3 point, bool targetExploded = false)
        {
            if (detonated) return;
            detonated = true;
            if (!targetExploded)
            {
                if (explosionPrefab != null) Instantiate(explosionPrefab, point, Quaternion.identity);
                else ExplosionVfx.SpawnFallback(point, 1.3f);
            }
            Destroy(gameObject);
        }
    }
}
