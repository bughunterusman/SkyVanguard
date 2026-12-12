using UnityEngine;

namespace SkyVanguard
{
    [RequireComponent(typeof(Damageable), typeof(TargetMarker))]
    public sealed class RadarSite : MonoBehaviour
    {
        public Transform rotatingDish;
        public Transform warningBeacon;
        public float spinSpeed = 72f;

        private float pulseTimer;
        private Material beaconMat;

        private void Start()
        {
            if (rotatingDish == null)
                BuildRadarStructure();
        }

        private void Update()
        {
            if (rotatingDish != null)
                rotatingDish.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);

            if (beaconMat != null)
            {
                pulseTimer += Time.deltaTime * 4f;
                float glow = 0.8f + 1.4f * (0.5f + 0.5f * Mathf.Sin(pulseTimer));
                beaconMat.SetColor("_EmissionColor", new Color(1.0f, 0.25f, 0.12f) * glow);
            }
        }

        private void BuildRadarStructure()
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            gameObject.layer = enemyLayer;

            Material concrete = JetVisualBuilder.MakeMat("RadarConcrete", new Color(0.45f, 0.43f, 0.39f), 0.15f, 0f);
            Material metal = JetVisualBuilder.MakeMat("RadarMetal", new Color(0.28f, 0.31f, 0.34f), 0.4f, 0.5f);
            beaconMat = JetVisualBuilder.MakeEmissiveMat("RadarBeacon", new Color(1f, 0.28f, 0.16f), new Color(1.8f, 0.35f, 0.15f));

            var bunker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bunker.name = "RadarBunker";
            bunker.layer = enemyLayer;
            bunker.transform.SetParent(transform, false);
            bunker.transform.localPosition = new Vector3(0f, 4f, 0f);
            bunker.transform.localScale = new Vector3(24f, 8f, 24f);
            bunker.GetComponent<Renderer>().sharedMaterial = concrete;

            var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mast.name = "RadarMast";
            mast.layer = enemyLayer;
            mast.transform.SetParent(transform, false);
            mast.transform.localPosition = new Vector3(0f, 15f, 0f);
            mast.transform.localScale = new Vector3(4f, 8f, 4f);
            mast.GetComponent<Renderer>().sharedMaterial = metal;

            var dishPivot = new GameObject("RadarDishPivot").transform;
            dishPivot.SetParent(transform, false);
            dishPivot.localPosition = new Vector3(0f, 24f, 0f);
            rotatingDish = dishPivot;

            var dish = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dish.name = "RadarDish";
            dish.layer = enemyLayer;
            dish.transform.SetParent(dishPivot, false);
            dish.transform.localPosition = new Vector3(0f, 1f, 0f);
            dish.transform.localScale = new Vector3(18f, 7f, 2.2f);
            dish.GetComponent<Renderer>().sharedMaterial = metal;

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(beacon.GetComponent<Collider>());
            beacon.name = "WarningBeacon";
            beacon.transform.SetParent(dishPivot, false);
            beacon.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            beacon.transform.localScale = Vector3.one * 3.2f;
            beacon.GetComponent<Renderer>().sharedMaterial = beaconMat;
            warningBeacon = beacon.transform;
        }
    }
}
