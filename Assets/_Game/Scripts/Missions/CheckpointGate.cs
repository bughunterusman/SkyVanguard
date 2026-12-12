using System;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class CheckpointGate : MonoBehaviour
    {
        public float radius = 125f;
        public int gateIndex;
        public bool IsActive { get; private set; }
        public bool IsPassed { get; private set; }
        public event Action<CheckpointGate> Passed;

        private LineRenderer ring;
        private Transform pointerGroup;
        private Material activeMat;
        private Material standbyMat;
        private Transform playerTransform;
        private Vector3 prevPlayerPos;
        private bool hasPrevPos;

        private void Awake()
        {
            BuildGateVisuals();
        }

        public void Configure(int index, bool active, Transform player)
        {
            gateIndex = index;
            playerTransform = player;
            hasPrevPos = false;
            SetActiveGate(active);
        }

        public void SetActiveGate(bool active)
        {
            IsActive = active;
            if (ring != null)
            {
                ring.sharedMaterial = active ? activeMat : standbyMat;
                ring.widthMultiplier = active ? 6.5f : 3.2f;
            }
            if (pointerGroup != null)
                pointerGroup.gameObject.SetActive(active);
        }

        private void Update()
        {
            if (IsPassed) return;
            if (pointerGroup != null && IsActive)
                pointerGroup.Rotate(Vector3.forward, 48f * Time.deltaTime, Space.Self);
        }

        private void FixedUpdate()
        {
            if (IsPassed || !IsActive || playerTransform == null) return;
            Vector3 cur = playerTransform.position;
            if (!hasPrevPos)
            {
                prevPlayerPos = cur;
                hasPrevPos = true;
                return;
            }

            // Swept distance check guarantees fast jets never tunnel past a ring
            Vector3 closest = ClosestPointOnSegment(prevPlayerPos, cur, transform.position);
            if ((closest - transform.position).sqrMagnitude <= radius * radius)
            {
                CompleteGate();
            }
            prevPlayerPos = cur;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsPassed || !IsActive) return;
            if (other.GetComponentInParent<FlightController>() != null)
                CompleteGate();
        }

        private void CompleteGate()
        {
            if (IsPassed) return;
            IsPassed = true;
            IsActive = false;
            if (GameManager.Current != null)
                GameManager.Current.AddScore(200);
            Passed?.Invoke(this);
            gameObject.SetActive(false);
        }

        private static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }

        private void BuildGateVisuals()
        {
            int trigLayer = LayerMask.NameToLayer("Trigger");
            if (trigLayer >= 0) gameObject.layer = trigLayer;

            var col = GetComponent<SphereCollider>();
            if (col == null) col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;

            activeMat = JetVisualBuilder.MakeEmissiveMat("GateGold", new Color(1f, 0.72f, 0.25f), new Color(2.4f, 1.35f, 0.35f));
            standbyMat = JetVisualBuilder.MakeEmissiveMat("GateSlate", new Color(0.32f, 0.56f, 0.72f, 0.45f), new Color(0.25f, 0.5f, 0.75f));

            ring = GetComponent<LineRenderer>();
            if (ring == null) ring = gameObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 48;
            ring.widthMultiplier = 5.5f;
            ring.sharedMaterial = activeMat;
            for (int i = 0; i < 48; i++)
            {
                float a = 2f * Mathf.PI * i / 48f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }

            pointerGroup = new GameObject("GateDiamonds").transform;
            pointerGroup.SetParent(transform, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(d.GetComponent<Collider>());
                d.transform.SetParent(pointerGroup, false);
                d.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                d.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                d.transform.localScale = new Vector3(13f, 13f, 6f);
                d.GetComponent<Renderer>().sharedMaterial = activeMat;
            }
        }
    }
}
