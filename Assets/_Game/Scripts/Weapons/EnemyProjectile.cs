using UnityEngine;

namespace SkyVanguard
{
    public sealed class EnemyProjectile : MonoBehaviour
    {
        public const float Speed = 575f;
        private const float Lifetime = 3.9f;
        private Vector3 direction;
        private int hitMask;
        private float age;
        private Transform core;
        private LineRenderer streak;

        public static void Spawn(Vector3 origin, Vector3 dir, int mask, Material tracer)
        {
            var go = new GameObject("Hostile tracer");
            go.layer = LayerMask.NameToLayer("Projectile");
            go.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(dir));
            var beam = go.AddComponent<LineRenderer>();
            beam.useWorldSpace = false;
            beam.positionCount = 2;
            beam.SetPosition(0, Vector3.zero);
            beam.SetPosition(1, Vector3.back * 34f);
            beam.startWidth = 1.3f;
            beam.endWidth = 0.08f;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.sharedMaterial = tracer;
            // From directly ahead the line projects to a point. Keep a visible hot core.
            var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
            core.GetComponent<Collider>().enabled = false;
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = Vector3.one * 1.65f;
            var renderer = core.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = tracer;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shot = go.AddComponent<EnemyProjectile>();
            shot.core = core.transform;
            shot.streak = beam;
            shot.direction = dir;
            shot.hitMask = mask;
        }

        private void FixedUpdate()
        {
            var game = GameManager.Current;
            if (game == null || game.State != GameState.Playing) return;
            age += Time.fixedDeltaTime;
            if (age >= Lifetime) { Destroy(gameObject); return; }

            float step = Speed * Time.fixedDeltaTime;
            if (Physics.SphereCast(transform.position, 2.8f, direction, out RaycastHit hit,
                                   step, hitMask, QueryTriggerInteraction.Ignore))
            {
                var player = hit.collider.GetComponentInParent<FlightController>();
                if (player != null)
                {
                    player.WarnOfFire(hit.point - direction * 100f, 0.75f);
                    player.TakeDamage(5f, "Bandit cannon fire");
                }
                Destroy(gameObject);
                return;
            }
            transform.position += direction * step;
            if (game.player != null)
            {
                float distance = Vector3.Distance(game.player.transform.position, transform.position);
                float diameter = Mathf.Clamp(distance * 0.0065f, 0.25f, 6.5f);
                core.localScale = Vector3.one * diameter;
                streak.startWidth = diameter * 0.74f;
            }
        }
    }
}
