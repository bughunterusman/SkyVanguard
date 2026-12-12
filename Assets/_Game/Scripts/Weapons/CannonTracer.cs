using UnityEngine;

namespace SkyVanguard
{
    public sealed class CannonTracer : MonoBehaviour
    {
        public float speed = 900f;
        public float damage = 28f;
        public float lifetime = 2.0f;
        public float hitRadius = 4.2f;
        public LayerMask hitMask;

        private Vector3 velocity;
        private float age;
        private JetAudioController ownerAudio;

        public void Launch(Vector3 initialVelocity, Vector3 forward, LayerMask mask, JetAudioController audio)
        {
            velocity = initialVelocity + forward.normalized * speed;
            hitMask = mask;
            ownerAudio = audio;
            transform.rotation = Quaternion.LookRotation(velocity.normalized);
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
            if (dist > 0.01f && Physics.SphereCast(transform.position, hitRadius, step / dist, out RaycastHit hit, dist, hitMask, QueryTriggerInteraction.Collide))
            {
                var dmg = hit.collider.GetComponentInParent<Damageable>();
                if (dmg != null && !dmg.IsDead)
                {
                    dmg.TakeDamage(damage);
                    if (ownerAudio != null) ownerAudio.PlayHitConfirm();
                }
                Destroy(gameObject);
                return;
            }
            transform.position += step;
        }
    }
}
