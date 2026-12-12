using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class ChaseCameraRig : MonoBehaviour
    {
        public Camera flightCamera;
        public bool CockpitMode { get; private set; }

        private FlightController flight;
        private WeaponSystem weapons;
        private GameObject exteriorVisual;
        private GameObject cockpitRoot;
        private Transform controlStick;
        private Transform throttleGrip;
        private Transform mfdRadarRoot;
        private Transform radarSweepArm;
        private readonly List<Transform> radarBlips = new List<Transform>();
        private float shakeIntensity;
        private float chaseYawOffset;
        private float chasePitchOffset;
        private float currentFov = 62f;

        private readonly Vector3 chaseLocalPos = new Vector3(0f, 3.45f, -14.2f);
        private readonly Vector3 cockpitLocalPos = new Vector3(0f, 0.98f, 1.38f);

        public void Initialize(Camera cam, FlightController controller, WeaponSystem weaponSys, GameObject exterior)
        {
            flightCamera = cam;
            flight = controller;
            weapons = weaponSys;
            exteriorVisual = exterior;

            if (flightCamera != null)
            {
                flightCamera.transform.SetParent(transform, false);
                flightCamera.transform.localPosition = chaseLocalPos;
                flightCamera.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                flightCamera.fieldOfView = 62f;
                flightCamera.farClipPlane = 24000f;
                BuildCockpit();
                ApplyViewMode();
            }
        }

        public void SetExteriorVisual(GameObject exterior)
        {
            exteriorVisual = exterior;
            ApplyViewMode();
        }

        public void ToggleViewMode()
        {
            CockpitMode = !CockpitMode;
            ApplyViewMode();
        }

        public void SetCockpitMode(bool cockpit)
        {
            CockpitMode = cockpit;
            ApplyViewMode();
        }

        public void AddShake(float amount)
        {
            shakeIntensity = Mathf.Min(0.45f, shakeIntensity + amount);
        }

        private void ApplyViewMode()
        {
            if (cockpitRoot != null) cockpitRoot.SetActive(CockpitMode);
            if (exteriorVisual != null) exteriorVisual.SetActive(!CockpitMode);
            if (flightCamera != null)
            {
                flightCamera.transform.localPosition = CockpitMode ? cockpitLocalPos : chaseLocalPos;
                flightCamera.transform.localRotation = Quaternion.Euler(CockpitMode ? 1.5f : 7f, 0f, 0f);
            }
        }

        private void LateUpdate()
        {
            if (flightCamera == null || flight == null) return;

            float targetFov = CockpitMode
                ? (flight.Afterburner ? 70f : 60f)
                : (flight.Afterburner ? 76f : 62f);
            currentFov = Mathf.Lerp(currentFov, targetFov, Time.deltaTime * 4f);
            flightCamera.fieldOfView = currentFov;

            // Subtle camera lag & shake in chase view; crisp stick/throttle/radar updates in cockpit
            if (flight.Afterburner)
                shakeIntensity = Mathf.Max(shakeIntensity, 0.03f);
            if (flight.Stalled)
                shakeIntensity = Mathf.Max(shakeIntensity, 0.055f);

            Vector3 shake = shakeIntensity > 0.001f ? Random.insideUnitSphere * shakeIntensity : Vector3.zero;
            shakeIntensity = Mathf.MoveTowards(shakeIntensity, 0f, Time.deltaTime * 0.9f);

            if (!CockpitMode)
            {
                FlightCommand cmd = flight.CurrentCommand;
                chaseYawOffset = Mathf.Lerp(chaseYawOffset, cmd.Roll * 0.55f + cmd.Yaw * 0.8f, Time.deltaTime * 4.5f);
                chasePitchOffset = Mathf.Lerp(chasePitchOffset, cmd.Pitch * 0.45f, Time.deltaTime * 4.5f);
                Vector3 desired = chaseLocalPos + new Vector3(-chaseYawOffset, chasePitchOffset, flight.Afterburner ? -0.8f : 0f) + shake;
                flightCamera.transform.localPosition = Vector3.Lerp(flightCamera.transform.localPosition, desired, Time.deltaTime * 10f);
                flightCamera.transform.localRotation = Quaternion.Euler(7f - chasePitchOffset * 2.5f, chaseYawOffset * 2f, -cmd.Roll * 2.5f);
            }
            else
            {
                flightCamera.transform.localPosition = cockpitLocalPos + shake * 0.25f;
                flightCamera.transform.localRotation = Quaternion.Euler(1.5f, 0f, 0f);
                AnimateCockpitInstruments();
            }
        }

        private void AnimateCockpitInstruments()
        {
            FlightCommand cmd = flight.CurrentCommand;
            if (controlStick != null)
                controlStick.localRotation = Quaternion.Euler(cmd.Pitch * 18f, 0f, -cmd.Roll * 22f);

            if (throttleGrip != null)
                throttleGrip.localPosition = new Vector3(-0.34f, -0.42f, 0.34f + flight.Throttle * 0.14f);

            if (radarSweepArm != null)
                radarSweepArm.Rotate(Vector3.forward, -120f * Time.deltaTime, Space.Self);

            UpdateCockpitRadarBlips();
        }

        private void UpdateCockpitRadarBlips()
        {
            if (mfdRadarRoot == null) return;
            foreach (Transform blip in radarBlips)
                if (blip != null) blip.gameObject.SetActive(false);

            int index = 0;
            var targets = TargetMarker.ActiveTargets;
            for (int i = 0; i < targets.Count && index < radarBlips.Count; i++)
            {
                TargetMarker t = targets[i];
                if (t == null || !t.IsTargetable) continue;
                Vector3 rel = transform.InverseTransformPoint(t.transform.position);
                float rangeScale = 0.085f / 7000f;
                float rx = Mathf.Clamp(rel.x * rangeScale, -0.078f, 0.078f);
                float ry = Mathf.Clamp(rel.z * rangeScale, -0.078f, 0.078f);
                Transform blip = radarBlips[index++];
                blip.gameObject.SetActive(true);
                blip.localPosition = new Vector3(rx, ry, -0.004f);
            }
        }

        private void BuildCockpit()
        {
            if (cockpitRoot != null) Destroy(cockpitRoot);
            cockpitRoot = new GameObject("CockpitInterior");
            cockpitRoot.transform.SetParent(transform, false);
            cockpitRoot.transform.localPosition = cockpitLocalPos;

            Material matteDark = JetVisualBuilder.MakeMat("CockpitMatte", new Color(0.10f, 0.11f, 0.13f), 0.25f, 0.3f);
            Material bezelMat = JetVisualBuilder.MakeMat("CockpitBezel", new Color(0.18f, 0.20f, 0.22f), 0.35f, 0.5f);
            Material hudGlass = JetVisualBuilder.MakeTransparentMat("CockpitHudGlass", new Color(0.22f, 0.78f, 0.48f, 0.16f), new Color(0.10f, 0.42f, 0.24f));
            Material screenBlue = JetVisualBuilder.MakeEmissiveMat("MfdBlue", new Color(0.10f, 0.32f, 0.54f), new Color(0.16f, 0.48f, 0.85f));
            Material screenRadar = JetVisualBuilder.MakeEmissiveMat("MfdRadar", new Color(0.05f, 0.20f, 0.12f), new Color(0.08f, 0.45f, 0.24f));
            Material screenGreen = JetVisualBuilder.MakeEmissiveMat("MfdGreen", new Color(0.28f, 0.92f, 0.55f), new Color(0.45f, 1.4f, 0.72f));
            Material radarTargetMat = JetVisualBuilder.MakeEmissiveMat("RadarBlipRed", new Color(1f, 0.35f, 0.2f), new Color(1.8f, 0.4f, 0.2f));
            Material noseAlloy = JetVisualBuilder.MakeMat("CockpitNose", new Color(0.50f, 0.56f, 0.60f), 0.3f, 0.45f);

            // Visible forward fuselage nose cone outside the windshield (authentic Viper-11 perspective)
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(nose.GetComponent<Collider>());
            nose.name = "VisibleNoseDeck";
            nose.transform.SetParent(cockpitRoot.transform, false);
            nose.transform.localPosition = new Vector3(0f, -0.44f, 1.95f);
            nose.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            nose.transform.localScale = new Vector3(0.75f, 0.22f, 2.2f);
            nose.GetComponent<Renderer>().sharedMaterial = noseAlloy;

            // Curved overhead canopy arch (LineRenderer matching frame_03.5.png)
            var archGo = new GameObject("CanopyArch");
            archGo.transform.SetParent(cockpitRoot.transform, false);
            var arch = archGo.AddComponent<LineRenderer>();
            arch.sharedMaterial = matteDark;
            arch.useWorldSpace = false;
            arch.widthMultiplier = 0.068f;
            arch.positionCount = 37;
            for (int i = 0; i < 37; i++)
            {
                float a = Mathf.Lerp(-0.38f, Mathf.PI + 0.38f, i / 36f);
                arch.SetPosition(i, new Vector3(0.68f * Mathf.Cos(a), -0.08f + 0.52f * Mathf.Sin(a), 0.74f));
            }

            // Canopy side grab mirrors/handles
            foreach (int side in new[] { -1, 1 })
            {
                CockpitPart("ArchHandle_" + side, new Vector3(side * 0.56f, 0.14f, 0.72f), new Vector3(0.05f, 0.16f, 0.05f), Quaternion.Euler(0f, 0f, side * 18f), bezelMat);
                CockpitPart("CanopyRail_" + side, new Vector3(side * 0.58f, -0.36f, 0.36f), new Vector3(0.09f, 0.12f, 0.95f), Quaternion.Euler(0f, side * -12f, 0f), matteDark);
            }

            // Main glareshield & front console
            CockpitPart("Glareshield", new Vector3(0f, -0.32f, 0.72f), new Vector3(0.95f, 0.18f, 0.36f), Quaternion.identity, matteDark);
            CockpitPart("CenterConsole", new Vector3(0f, -0.50f, 0.62f), new Vector3(0.84f, 0.24f, 0.24f), Quaternion.Euler(-12f, 0f, 0f), bezelMat);

            // HUD Glass Combinator (green transparent glass mounted above glareshield)
            CockpitPart("HudFrameL", new Vector3(-0.12f, -0.17f, 0.70f), new Vector3(0.016f, 0.14f, 0.016f), Quaternion.Euler(-18f, 0f, 0f), bezelMat);
            CockpitPart("HudFrameR", new Vector3(0.12f, -0.17f, 0.70f), new Vector3(0.016f, 0.14f, 0.016f), Quaternion.Euler(-18f, 0f, 0f), bezelMat);
            CockpitPart("HudCombinatorGlass", new Vector3(0f, -0.16f, 0.71f), new Vector3(0.22f, 0.13f, 0.008f), Quaternion.Euler(-18f, 0f, 0f), hudGlass);

            // Three glowing MFDs on front panel
            CockpitPart("MfdLeftMap", new Vector3(-0.22f, -0.45f, 0.60f), new Vector3(0.18f, 0.15f, 0.012f), Quaternion.Euler(-12f, 0f, 0f), screenBlue);

            // Center Radar MFD
            var centerMfd = CockpitPart("MfdCenterRadar", new Vector3(0f, -0.45f, 0.60f), new Vector3(0.19f, 0.15f, 0.012f), Quaternion.Euler(-12f, 0f, 0f), screenRadar);
            mfdRadarRoot = new GameObject("RadarScopeOverlay").transform;
            mfdRadarRoot.SetParent(cockpitRoot.transform, false);
            mfdRadarRoot.localPosition = new Vector3(0f, -0.45f, 0.59f);
            mfdRadarRoot.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            var sweep = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(sweep.GetComponent<Collider>());
            sweep.name = "RadarSweep";
            sweep.transform.SetParent(mfdRadarRoot, false);
            sweep.transform.localScale = new Vector3(0.004f, 0.07f, 0.003f);
            sweep.transform.localPosition = new Vector3(0f, 0.02f, -0.003f);
            sweep.GetComponent<Renderer>().sharedMaterial = screenGreen;
            radarSweepArm = sweep.transform;

            radarBlips.Clear();
            for (int i = 0; i < 8; i++)
            {
                var blip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(blip.GetComponent<Collider>());
                blip.name = "RadarBlip_" + i;
                blip.transform.SetParent(mfdRadarRoot, false);
                blip.transform.localScale = new Vector3(0.011f, 0.011f, 0.004f);
                blip.GetComponent<Renderer>().sharedMaterial = radarTargetMat;
                blip.SetActive(false);
                radarBlips.Add(blip.transform);
            }

            // Right Systems MFD
            CockpitPart("MfdRightSystems", new Vector3(0.22f, -0.45f, 0.60f), new Vector3(0.18f, 0.15f, 0.012f), Quaternion.Euler(-12f, 0f, 0f), screenGreen);

            // Animated Control Stick & Throttle Lever
            var stickBase = new GameObject("StickPivot").transform;
            stickBase.SetParent(cockpitRoot.transform, false);
            stickBase.localPosition = new Vector3(0f, -0.62f, 0.42f);
            controlStick = stickBase;
            var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(grip.GetComponent<Collider>());
            grip.transform.SetParent(stickBase, false);
            grip.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            grip.transform.localScale = new Vector3(0.036f, 0.11f, 0.036f);
            grip.GetComponent<Renderer>().sharedMaterial = bezelMat;

            var throttle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(throttle.GetComponent<Collider>());
            throttle.name = "ThrottleQuadrant";
            throttle.transform.SetParent(cockpitRoot.transform, false);
            throttle.transform.localPosition = new Vector3(-0.34f, -0.42f, 0.42f);
            throttle.transform.localScale = new Vector3(0.07f, 0.06f, 0.09f);
            throttle.GetComponent<Renderer>().sharedMaterial = bezelMat;
            throttleGrip = throttle.transform;
        }

        private GameObject CockpitPart(string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(cockpitRoot.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
