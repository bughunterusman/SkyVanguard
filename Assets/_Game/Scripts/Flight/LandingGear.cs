using System;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class LandingGear : MonoBehaviour
    {
        [Tooltip("Wheel meshes. Each parent is an unscaled strut mount on the airframe.")]
        public Transform[] wheels;
        public LayerMask ground;
        [Min(0.01f)] public float strutReach = 1.20f, wheelRadius = 0.22f;
        [Min(0.05f)] public float travelSeconds = 0.7f;
        [Min(1)] public float spring = 240000f, damper = 34000f;
        [Min(0)] public float rollingResistance = 0.18f, wheelBrake = 13f, tyreGrip = 3.5f;
        [Min(0)] public float taxiYawRate = 24f;
        [Min(0)] public float maxSinkRate = 5f;
        [Range(0, 60)] public float maxBank = 12f, maxPitch = 14f;

        public float Extension { get; private set; } = 1f;
        public bool Down => Extension >= 1f;
        public bool Moving => Extension > 0f && Extension < 1f;
        public event Action TravelStarted;
        private bool wantDown = true;
        public bool Grounded { get; private set; }
        public float LastSinkRate { get; private set; }
        public int Landings { get; private set; }
        private float timeInAir;

        public void StowForAirStart()
        {
            wantDown = false;
            Extension = 0f;
            timeInAir = 1f;
            foreach (var wheel in wheels) wheel.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            // Weight-on-wheels interlock also prevents accidental retraction at spawn.
            if (Grounded || timeInAir < 0.20f) return;
            wantDown = !wantDown;
            TravelStarted?.Invoke();
        }

        public string Step(Rigidbody body, bool braking, float dt)
        {
            Vector3 normalSum = Vector3.zero;
            Extension = Mathf.MoveTowards(Extension, wantDown ? 1f : 0f, dt / travelSeconds);
            foreach (Transform wheel in wheels)
            {
                Transform mount = wheel.parent;
                float reach = strutReach;
                if (Down && Physics.Raycast(mount.position, -transform.up, out RaycastHit hit,
                    strutReach, ground, QueryTriggerInteraction.Ignore))
                {
                    reach = hit.distance;
                    normalSum += hit.normal;
                    // A spring supports weight and its damper opposes the contact-point velocity.
                    float normalSpeed = Vector3.Dot(body.GetPointVelocity(mount.position), hit.normal);
                    float support = (strutReach - reach) * spring - normalSpeed * damper;
                    body.AddForceAtPosition(hit.normal * Mathf.Max(0f, support), mount.position);
                }
                wheel.localPosition = Vector3.down * ((reach - wheelRadius) * Extension);
                if (wheel.gameObject.activeSelf != (Extension > 0f))
                    wheel.gameObject.SetActive(Extension > 0f);
            }

            Grounded = normalSum.sqrMagnitude > 0f;
            if (!Grounded)
            {
                timeInAir += dt;
                return null;
            }

            Vector3 normal = normalSum.normalized;
            if (timeInAir >= 0.35f)
            {
                LastSinkRate = -Vector3.Dot(body.linearVelocity, normal);
                if (LastSinkRate > maxSinkRate) return "Hard landing";
                float bank = Mathf.Abs(Vector3.Dot(transform.right, normal));
                float pitch = Mathf.Abs(Vector3.Dot(transform.forward, normal));
                if (bank > Mathf.Sin(maxBank * Mathf.Deg2Rad) ||
                    pitch > Mathf.Sin(maxPitch * Mathf.Deg2Rad) || Vector3.Dot(transform.up, normal) <= 0f)
                    return "Unsafe touchdown attitude";
                Landings++;
            }
            timeInAir = 0f;

            Vector3 tangent = Vector3.ProjectOnPlane(body.linearVelocity, normal);
            float deceleration = braking ? wheelBrake : rollingResistance;
            float stop = Mathf.Min(tangent.magnitude / dt, deceleration);
            body.AddForce(-tangent.normalized * stop, ForceMode.Acceleration);
            Vector3 lateral = Vector3.ProjectOnPlane(transform.right, normal).normalized;
            body.AddForce(-lateral * Vector3.Dot(tangent, lateral) * tyreGrip, ForceMode.Acceleration);
            return null;
        }
    }
}
