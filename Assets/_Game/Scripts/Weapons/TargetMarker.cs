using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class TargetMarker : MonoBehaviour
    {
        public static readonly List<TargetMarker> ActiveTargets = new List<TargetMarker>();

        public string displayName = "HOSTILE";
        public bool isAirTarget = true;
        public int scoreValue = 250;

        private Damageable damageable;
        public Vector3 AimPoint => transform.position + (isAirTarget ? Vector3.zero : Vector3.up * 14f);
        public bool IsTargetable => gameObject.activeInHierarchy && (damageable == null || !damageable.IsDead);
        public float HealthRatio => damageable != null && damageable.maxHealth > 0f ? damageable.Health / damageable.maxHealth : 1f;

        private void Awake() => damageable = GetComponent<Damageable>();

        private void OnEnable()
        {
            if (!ActiveTargets.Contains(this)) ActiveTargets.Add(this);
        }

        private void OnDisable() => ActiveTargets.Remove(this);
    }
}
