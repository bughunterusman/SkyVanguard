using UnityEngine;

namespace SkyVanguard
{
    public sealed class JetAudioController : MonoBehaviour
    {
        public AudioClip engineClip;
        public AudioClip afterburnerClip;
        public AudioClip cannonClip;
        public AudioClip missileClip;
        public AudioClip lockClip;
        public AudioClip checkpointClip;
        public AudioClip hitConfirmClip;
        public AudioClip explosionClip;

        private AudioSource engineSource;
        private AudioSource afterburnerSource;
        private AudioSource sfxSource;
        private FlightController flight;
        private float nextLockBeepTime;
        private AudioSource incoming;

        private void Awake()
        {
            flight = GetComponent<FlightController>();

            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.clip = engineClip;
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.spatialBlend = 0f;
            engineSource.volume = 0.22f;

            afterburnerSource = gameObject.AddComponent<AudioSource>();
            afterburnerSource.clip = afterburnerClip;
            afterburnerSource.loop = true;
            afterburnerSource.playOnAwake = false;
            afterburnerSource.spatialBlend = 0f;
            afterburnerSource.volume = 0f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 0.55f;
            incoming = gameObject.AddComponent<AudioSource>();
            incoming.playOnAwake = false;
            incoming.spatialBlend = 0f;
        }

        private void Start()
        {
            engineSource.clip = engineClip;
            afterburnerSource.clip = afterburnerClip;
            if (engineClip != null) engineSource.Play();
            if (afterburnerClip != null) afterburnerSource.Play();
        }

        private void Update()
        {
            if (flight == null) return;
            float thr = flight.Throttle;
            float speedNorm = Mathf.Clamp01(flight.Speed / 320f);

            if (engineSource != null)
            {
                engineSource.volume = Mathf.Lerp(0.14f, 0.38f, thr * 0.7f + speedNorm * 0.3f);
                engineSource.pitch = Mathf.Lerp(0.75f, 1.48f, thr * 0.75f + speedNorm * 0.25f);
            }

            if (afterburnerSource != null)
            {
                float targetAbVol = flight.Afterburner ? 0.36f : 0f;
                afterburnerSource.volume = Mathf.MoveTowards(afterburnerSource.volume, targetAbVol, Time.deltaTime * 2.5f);
                afterburnerSource.pitch = Mathf.Lerp(0.95f, 1.18f, speedNorm);
            }
        }

        public void PlayCannon()
        {
            if (sfxSource != null && cannonClip != null)
                sfxSource.PlayOneShot(cannonClip, 0.45f);
        }

        public void PlayIncoming(float side)
        {
            incoming.panStereo = Mathf.Clamp(side, -0.85f, 0.85f);
            incoming.pitch = 0.78f;
            if (cannonClip != null) incoming.PlayOneShot(cannonClip, 0.26f);
        }

        public void PlayImpact()
        {
            if (explosionClip != null) sfxSource.PlayOneShot(explosionClip, 0.32f);
        }

        public void PlayMissile()
        {
            if (sfxSource != null && missileClip != null)
                sfxSource.PlayOneShot(missileClip, 0.7f);
        }

        public void PlayLockPulse(bool fullLock)
        {
            if (sfxSource == null || lockClip == null) return;
            float interval = fullLock ? 0.16f : 0.38f;
            if (Time.time < nextLockBeepTime) return;
            nextLockBeepTime = Time.time + interval;
            sfxSource.pitch = fullLock ? 1.25f : 0.92f;
            sfxSource.PlayOneShot(lockClip, fullLock ? 0.45f : 0.24f);
            sfxSource.pitch = 1f;
        }

        public void PlayCheckpoint()
        {
            if (sfxSource != null && checkpointClip != null)
                sfxSource.PlayOneShot(checkpointClip, 0.65f);
        }

        public void PlayHitConfirm()
        {
            if (sfxSource != null && hitConfirmClip != null)
                sfxSource.PlayOneShot(hitConfirmClip, 0.45f);
        }

        public void PlayExplosion()
        {
            if (sfxSource != null && explosionClip != null)
                sfxSource.PlayOneShot(explosionClip, 0.8f);
        }
    }
}
