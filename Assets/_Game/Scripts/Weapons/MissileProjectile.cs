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
        private float currentSpeed;
        private float age;
        private bool detonated;

        public void Launch(Vector3 startVelocity, Transform lockTarget, LayerMask mask, GameObject explosionFx)
        {
            target = lockTarget;
            currentSpeed = Mathf.Max(startVelocity.magnitude + 45f, 180f);
            hitMask = mask;
            if (explosionFx != null) explosionPrefab = explosionFx;
        }

        private void FixedUpdate()
        {
            if (detonated) return;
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
                Vector3 toTarget = (target.position - transform.position).normalized;
                Quaternion desired = Quaternion.LookRotation(toTarget);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnRateDegrees * dt);

                if (Vector3.Distance(transform.position, target.position) <= proximityRadius)
                {
                    var dmg = target.GetComponentInParent<Damageable>();
                    if (dmg != null && !dmg.IsDead) dmg.TakeDamage(damage);
                    Detonate(target.position);
                    return;
                }
            }

            Vector3 step = transform.forward * (currentSpeed * dt);
            float dist = step.magnitude;
            if (dist > 0.01f && Physics.SphereCast(transform.position, 2.5f, transform.forward, out RaycastHit hit, dist, hitMask, QueryTriggerInteraction.Collide))
            {
                var dmg = hit.collider.GetComponentInParent<Damageable>();
                if (dmg != null && !dmg.IsDead) dmg.TakeDamage(damage);
                Detonate(hit.point);
                return;
            }

            transform.position += step;
        }

        private void Detonate(Vector3 point)
        {
            if (detonated) return;
            detonated = true;
            if (explosionPrefab != null)
                Instantiate(explosionPrefab, point, Quaternion.identity);
            else
                ExplosionVfx.SpawnFallback(point, 1.3f);
            Destroy(gameObject);
        }
    }
}
