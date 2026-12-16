using UnityEngine;
using UnityEngine.Rendering;

namespace SkyVanguard
{
    public sealed class ExplosionVfx : MonoBehaviour
    {
        [Min(0.2f)] public float duration = 1.35f;
        private Light flash;
        private float age;
        private Material particles;
        private Texture2D plume;

        private bool crash;
        public static void SpawnCrash(Vector3 center)
        {
            var go = new GameObject("Player crash blast");
            go.transform.position = center;
            var blast = go.AddComponent<ExplosionVfx>();
            blast.crash = true;
            blast.duration = 1.45f;
        }

        private void Start()
        {
            var player = GameManager.Current?.player;
            var audioCtrl = player != null ? player.GetComponent<JetAudioController>() : null;
            if (crash && audioCtrl != null && audioCtrl.explosionClip != null)
            {
                var sound = gameObject.AddComponent<AudioSource>();
                sound.ignoreListenerPause = true;
                sound.spatialBlend = 0f;
                sound.clip = audioCtrl.explosionClip;
                sound.Play();
            }
            else audioCtrl?.PlayExplosion();
            flash = gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 110f;
            flash.color = new Color(1f, 0.54f, 0.21f);
            flash.intensity = 18f;

            const int n = 64;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float radius = 2f * new Vector2(u - 0.5f, v - 0.5f).magnitude;
                float density = FlightAtmosphere.Clouds(56f + u * 6f, v * 6f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - radius) * (0.6f + density * 1.9f)));
                pixels[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            plume = FlightAtmosphere.Texture("Smoke", n, n, pixels);
            particles = JetVisualBuilder.MakeFadeMat("Fire and smoke", Color.white);
            particles.mainTexture = plume;
            Burst(false, crash ? 60 : 42);
            Burst(true, crash ? 128 : 65);
            if (crash) Burst(false, 52, true);
            if (!crash) Destroy(gameObject, duration * 2.15f);
        }

        private void Burst(bool sparks, int count, bool fire = false)
        {
            var go = new GameObject(fire ? "Fireball" : sparks ? "Embers" : "Blast");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.useUnscaledTime = crash;
            main.playOnAwake = false;
            main.gravityModifier = sparks ? 1.65f : -0.75f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = system.shape;
            shape.enabled = false;
            var emission = system.emission;
            emission.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particles;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (fire) renderer.sortingOrder = 1;
            if (sparks)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = crash ? 0.044f : 0.14f;
                renderer.lengthScale = 1.2f;
            }

            var colors = system.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]
            {
                new GradientColorKey(new Color(1f, 0.94f, 0.7f), 0f),
                new GradientColorKey(new Color(1f, 0.48f, 0.065f), 0.11f),
                new GradientColorKey(sparks ? new Color(1f, 0.28f, 0.02f) : new Color(0.23f, 0.2f, 0.19f), 0.29f),
                new GradientColorKey(new Color(0.37f, 0.37f, 0.39f), 1f)
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.32f), new GradientAlphaKey(0f, 1f) });
            if (fire)
            {
                gradient.SetKeys(new[] {
                    new GradientColorKey(new Color(1f, 1f, 0.85f), 0f),
                    new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0.28f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.035f), 0.52f),
                    new GradientColorKey(new Color(0.9f, 0.12f, 0.015f), 1f)
                }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.94f, 0.45f), new GradientAlphaKey(0f, 1f) });
            }
            colors.color = gradient;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, sparks ? AnimationCurve.Linear(0f, 1f, 1f, 0.05f)
                : AnimationCurve.EaseInOut(0f, 0.42f, 1f, 1.45f));

            system.Play();
            for (int i = 0; i < count; i++)
            {
                var e = new ParticleSystem.EmitParams
                {
                    position = Random.insideUnitSphere * 2f,
                    velocity = Random.insideUnitSphere * (sparks ? 79f : 10f),
                    startLifetime = duration * (sparks ? Random.Range(0.22f, 0.84f) : Random.Range(0.8f, 2.1f)),
                    startSize = sparks ? Random.Range(0.25f, 1.2f) : Random.Range(6f, 19f),
                    rotation = Random.Range(0f, 360f),
                    angularVelocity = Random.Range(-55f, 55f)
                };
                if (fire)
                {
                    e.position = Random.insideUnitSphere * 3f;
                    e.velocity = Random.insideUnitSphere * 14f + Vector3.up * 4f;
                    e.startLifetime = Random.Range(0.48f, 1.1f);
                    e.startSize = Random.Range(5f, 12f);
                }
                else if (crash && sparks)
                {
                    e.velocity = Random.onUnitSphere * Random.Range(20f, 64f) + Vector3.up * 7f;
                    e.startSize = Random.Range(0.085f, 0.42f);
                }
                else if (crash)
                {
                    e.velocity = Random.insideUnitSphere * 16f + Vector3.up * 4f;
                    e.startSize = Random.Range(11f, 24f);
                }
                system.Emit(e, 1);
            }
        }

        private void Update()
        {
            age += crash ? Time.unscaledDeltaTime : Time.deltaTime;
            if (crash && age > duration * 2.15f) Destroy(gameObject);
            flash.intensity = 18f * Mathf.Exp(-age * 9f);
            if (age > 0.7f) flash.enabled = false;
        }

        private void OnDestroy()
        {
            if (particles != null) Destroy(particles);
            if (plume != null) Destroy(plume);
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
