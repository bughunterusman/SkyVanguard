using System;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class Damageable : MonoBehaviour
    {
        [Min(1)] public float maxHealth = 100f;
        public int scoreValue = 300;
        public bool isAirTarget = true;
        public GameObject explosionPrefab;
        public float explosionScale = 1f;

        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        public event Action<Damageable> Destroyed;
        public event Action<float> Damaged;

        private void Awake() => Health = maxHealth;

        public void SetInitialHealth(float amount)
        {
            Health = maxHealth = Mathf.Max(1f, amount);
        }

        public void TakeDamage(float amount, string attacker = "Player")
        {
            if (IsDead || amount <= 0f) return;
            Health = Mathf.Max(0f, Health - amount);
            Damaged?.Invoke(amount);
            if (Health > 0f) return;

            IsDead = true;
            if (GameManager.Current != null)
                GameManager.Current.AddScore(scoreValue);

            if (explosionPrefab != null)
            {
                GameObject fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                fx.transform.localScale = Vector3.one * explosionScale;
            }
            else
            {
                ExplosionVfx.SpawnFallback(transform.position, explosionScale);
            }

            Destroyed?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
