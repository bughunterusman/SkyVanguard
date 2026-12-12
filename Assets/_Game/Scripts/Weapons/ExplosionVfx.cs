using UnityEngine;

namespace SkyVanguard
{
    public sealed class ExplosionVfx : MonoBehaviour
    {
        [Min(0.2f)] public float duration = 1.35f;
        private Transform fireball;
        private Transform shockRing;
        private Material fireballMat;
        private Material smokeMat;
        private float age;
        private Light flashLight;

        private void Start()
        {
            BuildMeshes();
            if (GameManager.Current != null && GameManager.Current.player != null)
            {
                var audio = GameManager.Current.player.GetComponent<JetAudioController>();
                if (audio != null) audio.PlayExplosion();
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            if (fireball != null)
            {
                float s = Mathf.Lerp(1.5f, 22f, Mathf.Pow(t, 0.5f));
                fireball.localScale = Vector3.one * s;
            }
            if (shockRing != null)
            {
                float rs = Mathf.Lerp(2f, 36f, t);
                shockRing.localScale = new Vector3(rs, 0.4f, rs);
            }
            if (fireballMat != null)
            {
                Color c = Color.Lerp(new Color(1f, 0.72f, 0.22f, 0.95f), new Color(0.18f, 0.16f, 0.15f, 0f), t);
                fireballMat.SetColor("_BaseColor", c);
                if (fireballMat.HasProperty("_EmissionColor"))
                    fireballMat.SetColor("_EmissionColor", Color.Lerp(new Color(4f, 1.8f, 0.4f), Color.black, t * 1.4f));
            }
            if (smokeMat != null)
            {
                Color c = new Color(1f, 0.55f, 0.2f, Mathf.Lerp(0.65f, 0f, t));
                smokeMat.SetColor("_BaseColor", c);
            }
            if (flashLight != null)
                flashLight.intensity = Mathf.Lerp(12f, 0f, t * 2.2f);

            if (age >= duration) Destroy(gameObject);
        }

        private void BuildMeshes()
        {
            fireballMat = JetVisualBuilder.MakeEmissiveMat("ExpFire", new Color(1f, 0.7f, 0.2f), new Color(3.5f, 1.4f, 0.35f));
            smokeMat = JetVisualBuilder.MakeEmissiveMat("ExpRing", new Color(1f, 0.5f, 0.2f, 0.6f), new Color(1.5f, 0.5f, 0.15f));

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(transform, false);
            ball.GetComponent<Renderer>().sharedMaterial = fireballMat;
            fireball = ball.transform;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.GetComponent<Renderer>().sharedMaterial = smokeMat;
            shockRing = ring.transform;

            flashLight = gameObject.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.range = 160f;
            flashLight.color = new Color(1f, 0.68f, 0.3f);
            flashLight.intensity = 12f;
        }

        public static void SpawnFallback(Vector3 position, float scale)
        {
            var go = new GameObject("ExplosionFallback");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<ExplosionVfx>();
        }
    }
}
