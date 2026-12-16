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
        private Transform radarSweepArm, attitude, powerBar, hullBar;
        private readonly List<Transform> radarBlips = new List<Transform>();
        private float shakeIntensity;
        private float chaseYawOffset;
        private float chasePitchOffset;
        private float currentFov = 62f;

        private readonly Vector3 chaseLocalPos = new Vector3(0f, 4.65f, -13.3f);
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
                flightCamera.transform.localRotation = Quaternion.Euler(9.5f, 0f, 0f);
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
                flightCamera.transform.localRotation = Quaternion.Euler(CockpitMode ? 1.5f : 9.5f, 0f, 0f);
            }
        }

        private Vector3 crashCenter, crashOffset;
        private float crashStart;
        private bool crashView;

        public void ShowCrash(Vector3 center)
        {
            if (flightCamera == null) return;
            crashView = true;
            crashStart = Time.unscaledTime;
            crashCenter = center;
            if (cockpitRoot != null) cockpitRoot.SetActive(false);
            if (exteriorVisual != null) exteriorVisual.SetActive(false);
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                if (!part.transform.IsChildOf(flightCamera.transform)) part.enabled = false;
            Vector3 back = Vector3.ProjectOnPlane(-transform.forward, Vector3.up);
            if (back.sqrMagnitude < 0.01f) back = Vector3.back;
            crashOffset = (back.normalized + Vector3.up * 0.42f).normalized;
            flightCamera.transform.SetParent(null, true);
            UpdateCrashView();
        }

        private void UpdateCrashView()
        {
            float age = Time.unscaledTime - crashStart;
            float distance = 21f + 30f * (1f - Mathf.Exp(-age * 2.4f));
            if (Physics.Raycast(crashCenter, crashOffset, out RaycastHit obstacle, distance,
                LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(2f, obstacle.distance - 1f);
            Vector3 shake = Random.insideUnitSphere * (0.95f * Mathf.Exp(-6f * age));
            flightCamera.transform.position = crashCenter + crashOffset * distance + shake;
            flightCamera.transform.rotation = Quaternion.LookRotation(-crashOffset);
            flightCamera.fieldOfView = 66f;
        }

        private void LateUpdate()
        {
            if (flightCamera == null || flight == null) return;
            if (crashView) { UpdateCrashView(); return; }
            if (Time.timeScale <= 0f) return;

            float targetFov = CockpitMode
                ? (flight.Afterburner ? 70f : 60f)
                : (flight.Afterburner ? 68f : 60f);
            currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-4f * Time.deltaTime));
            flightCamera.fieldOfView = currentFov;

            // Subtle camera lag & shake in chase view; crisp stick/throttle/radar updates in cockpit
            if (flight.Afterburner)
                shakeIntensity = Mathf.Max(shakeIntensity, 0.012f);
            if (flight.Stalled && !flight.Gear.Grounded)
                shakeIntensity = Mathf.Max(shakeIntensity, 0.055f);

            Vector3 shake = shakeIntensity > 0.001f ? Random.insideUnitSphere * shakeIntensity : Vector3.zero;
            shakeIntensity = Mathf.MoveTowards(shakeIntensity, 0f, Time.deltaTime * 0.9f);

            if (!CockpitMode)
            {
                FlightCommand cmd = flight.CurrentCommand;
                chaseYawOffset = Mathf.Lerp(chaseYawOffset, cmd.Roll * 0.55f + cmd.Yaw * 0.8f, Time.deltaTime * 4.5f);
                chasePitchOffset = Mathf.Lerp(chasePitchOffset, cmd.Pitch * 0.45f, Time.deltaTime * 4.5f);
                float counterBank = Mathf.Clamp(flight.Bank * 0.46f, -38f, 38f) * Mathf.InverseLerp(160f, 95f, Mathf.Abs(flight.Bank));
                Vector3 desired = Quaternion.AngleAxis(counterBank, Vector3.forward) * chaseLocalPos
                                  + new Vector3(-chaseYawOffset, chasePitchOffset, flight.Afterburner ? -0.8f : 0f) + shake;
                flightCamera.transform.localPosition = Vector3.Lerp(flightCamera.transform.localPosition, desired, Time.deltaTime * 10f);
                flightCamera.transform.localRotation = Quaternion.AngleAxis(counterBank, Vector3.forward) *
                    Quaternion.Euler(9.5f - chasePitchOffset * 2.5f, chaseYawOffset * 2f, 0f);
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

            if (attitude != null) attitude.localRotation = Quaternion.Euler(0, 0, flight.Bank);
            SetGauge(powerBar, flight.Throttle);
            SetGauge(hullBar, flight.Health / flight.MaxHealth);
            UpdateCockpitRadarBlips();
        }

        private static void SetGauge(Transform bar, float value)
        {
            float height = Mathf.Max(0.001f, value * 0.124f);
            bar.localScale = new Vector3(0.026f, height, 0.003f);
            Vector3 p = bar.localPosition;
            p.y = -0.426f + height * 0.5f;
            bar.localPosition = p;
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
                float rangeScale = 0.076f / Mathf.Max(3700f, new Vector2(rel.x, rel.z).magnitude);
                float rx = rel.x * rangeScale;
                float ry = rel.z * rangeScale;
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
            Material hudGlass = JetVisualBuilder.MakeFadeMat("CockpitHudGlass", new Color(0.22f, 0.78f, 0.48f, 0.08f));
            Material screenBlue = JetVisualBuilder.MakeEmissiveMat("MfdBlue", new Color(0.10f, 0.32f, 0.54f), new Color(0.16f, 0.48f, 0.85f));
            Material screenRadar = JetVisualBuilder.MakeEmissiveMat("MfdRadar", new Color(0.05f, 0.20f, 0.12f), new Color(0.08f, 0.45f, 0.24f));
            Material screenGreen = JetVisualBuilder.MakeEmissiveMat("MfdGreen", new Color(0.28f, 0.92f, 0.55f), new Color(0.45f, 1.4f, 0.72f));
            Material radarTargetMat = JetVisualBuilder.MakeEmissiveMat("RadarBlipRed", new Color(1f, 0.35f, 0.2f), new Color(1.8f, 0.4f, 0.2f));
            Material noseAlloy = JetVisualBuilder.MakeMat("CockpitNose", new Color(0.50f, 0.56f, 0.60f), 0.3f, 0.45f);

            JetVisualBuilder.Loft(cockpitRoot.transform, "Nose", noseAlloy, new[] {
                new Vector4(0.95f, -0.82f, 0.44f, 0.21f),
                new Vector4(2.0f, -0.94f, 0.34f, 0.19f),
                new Vector4(3.45f, -1.10f, 0.015f, 0.015f)
            });

            // Canopy surround
            var archGo = new GameObject("CanopyArch");
            archGo.transform.SetParent(cockpitRoot.transform, false);
            var arch = archGo.AddComponent<LineRenderer>();
            arch.sharedMaterial = matteDark;
            arch.useWorldSpace = false;
            arch.widthMultiplier = 0.042f;
            arch.positionCount = 37;
            for (int i = 0; i < 37; i++)
            {
                float a = Mathf.Lerp(-0.63f, Mathf.PI + 0.63f, i / 36f);
                arch.SetPosition(i, new Vector3(0.687f * Mathf.Cos(a), -0.062f + 0.55f * Mathf.Sin(a), 0.74f));
            }

            // Canopy side grab mirrors/handles
            foreach (int side in new[] { -1, 1 })
            {
                CockpitPart("ArchHandle_" + side, new Vector3(side * 0.65f, 0.135f, 0.72f), new Vector3(0.05f, 0.16f, 0.05f), Quaternion.Euler(0f, 0f, side * 18f), bezelMat);
                CockpitPart("CanopyRail_" + side, new Vector3(side * 0.625f, -0.335f, 0.55f), new Vector3(0.09f, 0.12f, 0.95f), Quaternion.Euler(0f, side * -12f, 0f), matteDark);
            }

            var black = JetVisualBuilder.MakeMat("Instrument panels", new Color(0.025f, 0.038f, 0.055f), 0.1f, 0f);
            var tick = JetVisualBuilder.MakeEmissiveMat("Dials", Color.gray, new Color(0.18f, 0.46f, 0.38f));
            var amber = JetVisualBuilder.MakeEmissiveMat("Amber lamp", Color.black, new Color(1.7f, 0.51f, 0.04f));
            screenRadar.SetColor("_EmissionColor", new Color(0.003f, 0.025f, 0.02f));
            screenBlue.SetColor("_EmissionColor", new Color(0.006f, 0.032f, 0.064f));
            screenGreen.SetColor("_EmissionColor", new Color(0.09f, 0.68f, 0.35f));
            Transform Part(string label, float x, float y, float z, float w, float h, float depth, Material material)
                => CockpitPart(label, new Vector3(x, y, z), new Vector3(w, h, depth), Quaternion.identity, material).transform;

            Part("Console", 0f, -0.47f, 0.89f, 1.34f, 0.46f, 0.09f, matteDark);
            Part("Sun hood", 0f, -0.236f, 0.88f, 1.28f, 0.028f, 0.14f, black);
            Part("Windshield", 0f, -0.105f, 0.86f, 0.36f, 0.23f, 0.002f, hudGlass);
            foreach (int side in new[] { -1, 1 })
            {
                Part("Glass support", 0.18f * side, -0.17f, 0.86f, 0.014f, 0.12f, 0.016f, bezelMat);
                Part("Side panel", 0.46f * side, -0.3f, 0.81f, 0.108f, 0.105f, 0.022f, bezelMat);
                for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3; i++)
                    Part("Annunciator", (0.428f + 0.031f * i) * side, -0.27f - 0.029f * row,
                        0.793f, 0.022f, 0.014f, 0.009f, (row + i) % 3 == 1 ? (i == 1 ? amber : tick) : black);
            }
            for (int screen = -1; screen <= 1; screen++)
            {
                float center = screen * 0.272f;
                Part("Display bezel", center, -0.366f, 0.817f, 0.258f, 0.222f, 0.05f, black);
                Part("Display", center, -0.366f, 0.788f, 0.204f, 0.17f, 0.006f, screen == -1 ? screenBlue : screenRadar);
                for (int i = -2; i <= 2; i++)
                {
                    Part("Soft key", center + 0.04f * i, -0.268f, 0.784f, 0.022f, 0.012f, 0.013f, bezelMat);
                    foreach (int side in new[] { -1,1 })
                        Part("Soft key", center + side * 0.115f, -0.366f + i * 0.034f, 0.784f, 0.014f, 0.018f, 0.013f, bezelMat);
                }
            }
            attitude = Part("Horizon", -0.272f, -0.366f, 0.78f, 0.156f, 0.004f, 0.002f, tick);
            for (int i = -3; i <= 3; i++)
            {
                Part("Pitch tick", -0.272f, -0.366f + 0.021f * i, 0.779f, i % 2 == 0 ? 0.047f : 0.02f, 0.002f, 0.002f, screenGreen);
                Part("Scale", 0.272f, -0.366f + 0.02f * i, 0.78f, 0.015f, 0.002f, 0.002f, tick);
            }
            powerBar = Part("Throttle", 0.231f, -0.36f, 0.78f, 0.02f, 0.1f, 0.003f, amber);
            hullBar = Part("Airframe", 0.313f, -0.36f, 0.78f, 0.02f, 0.1f, 0.003f, screenGreen);

            mfdRadarRoot = new GameObject("RadarScopeOverlay").transform;
            mfdRadarRoot.SetParent(cockpitRoot.transform, false);
            mfdRadarRoot.localPosition = new Vector3(0f, -0.366f, 0.78f);
            for (int i = 1; i < 4; i++)
            {
                var circle = new GameObject("Range circle").AddComponent<LineRenderer>();
                circle.transform.SetParent(mfdRadarRoot, false);
                circle.sharedMaterial = tick;
                circle.useWorldSpace = false;
                circle.loop = true;
                circle.widthMultiplier = 0.0014f;
                circle.positionCount = 40;
                for (int j = 0; j < 40; j++)
                {
                    float angle = j * Mathf.PI / 20f;
                    circle.SetPosition(j, new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * i * 0.025f);
                }
            }
            radarSweepArm = new GameObject("Radar sweep axis").transform;
            radarSweepArm.SetParent(mfdRadarRoot, false);
            var sweep = Part("Sweep", 0, 0, 0, 0.002f, 0.074f, 0.001f, screenGreen);
            sweep.SetParent(radarSweepArm, false);
            sweep.localPosition = new Vector3(0f, 0.037f, -0.001f);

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
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
