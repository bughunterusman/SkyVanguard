using UnityEngine;

namespace SkyVanguard
{
    public sealed class EnemyProjectile : MonoBehaviour
    {
        public float speed = 460f;
        public float damage = 9f;
        public float lifetime = 2.6f;
        public LayerMask playerMask;

        private Vector3 velocity;
        private float age;

        public void Launch(Vector3 dir, LayerMask mask)
        {
            velocity = dir.normalized * speed;
            playerMask = mask;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 step = velocity * dt;
            float dist = step.magnitude;
            if (dist > 0.01f && Physics.SphereCast(transform.position, 2.6f, step / dist, out RaycastHit hit, dist, playerMask, QueryTriggerInteraction.Ignore))
            {
                var player = hit.collider.GetComponentInParent<FlightController>();
                if (player != null)
                    player.TakeDamage(damage, "Bandit cannon fire");
                Destroy(gameObject);
                return;
            }

            transform.position += step;
        }
    }
}
