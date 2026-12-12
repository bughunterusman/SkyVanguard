using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class JetVisuals : MonoBehaviour
    {
        public Transform[] afterburnerCones;
        public TrailRenderer[] wingtipTrails;
        public Transform airbrakeFlap;
        private FlightController flight;
        private Material flameMat;

        public void Bind(FlightController controller, Transform[] cones, TrailRenderer[] trails, Material flameMaterial)
        {
            flight = controller;
            afterburnerCones = cones;
            wingtipTrails = trails;
            flameMat = flameMaterial;
        }

        private void LateUpdate()
        {
            if (flight == null) return;
            float thr = flight.Throttle;
            bool ab = flight.Afterburner;
            float flicker = 0.92f + 0.16f * Mathf.PerlinNoise(Time.time * 38f, 1.7f);

            if (afterburnerCones != null)
            {
                float len = ab ? 3.8f * flicker : Mathf.Lerp(0.18f, 1.35f, thr) * flicker;
                float rad = ab ? 1.15f : Mathf.Lerp(0.45f, 0.85f, thr);
                bool show = thr > 0.08f || ab;
                foreach (Transform cone in afterburnerCones)
                {
                    if (cone == null) continue;
                    cone.gameObject.SetActive(show);
                    cone.localScale = new Vector3(rad, rad, len);
                }
            }

            if (flameMat != null)
            {
                Color baseCol = ab ? new Color(1f, 0.52f, 0.14f, 0.95f) : new Color(0.95f, 0.42f, 0.12f, 0.65f);
                Color emCol = ab ? new Color(3.4f, 1.55f, 0.45f) : new Color(1.4f, 0.55f, 0.15f) * Mathf.Clamp01(thr + 0.15f);
                flameMat.SetColor("_BaseColor", baseCol);
                if (flameMat.HasProperty("_EmissionColor"))
                    flameMat.SetColor("_EmissionColor", emCol);
            }

            if (wingtipTrails != null)
            {
                bool emit = flight.Speed > 130f && (Mathf.Abs(flight.LoadG) > 2.3f || flight.Afterburner);
                foreach (TrailRenderer trail in wingtipTrails)
                {
                    if (trail != null) trail.emitting = emit;
                }
            }
        }
    }

    public static class JetVisualBuilder
    {
        public struct VisualBuildResult
        {
            public GameObject Root;
            public Transform[] AfterburnerCones;
            public TrailRenderer[] WingtipTrails;
            public Material FlameMaterial;
            public Transform NoseForwardMarker;
        }

        private static Material litTemplate;
        private static Material emissiveTemplate;
        private static Material transparentTemplate;

        private static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static Material CloneTemplate(ref Material cache, string resourcePath)
        {
            if (cache == null) cache = Resources.Load<Material>(resourcePath);
            return cache != null ? new Material(cache) : new Material(LitShader);
        }

        public static VisualBuildResult BuildPlayerJet(Transform parent, JetData jet, bool includeTrailsAndFlames)
        {
            string id = jet != null && !string.IsNullOrEmpty(jet.jetId) ? jet.jetId : "f16c";
            Color hullCol = jet != null ? jet.hullTint : new Color(0.56f, 0.63f, 0.67f);
            Color accCol = jet != null ? jet.accentTint : new Color(1f, 0.67f, 0.28f);
            bool twinExhaust = jet != null ? jet.twinExhaust : false;
            bool twinTails = jet != null ? jet.cantedTwinTails : false;
            bool forwardStrake = jet != null ? jet.sweptForwardStrake : false;

            Material hullMat = MakeMat("RuntimeHull_" + id, hullCol, 0.35f, 0.45f);
            Material darkMat = MakeMat("RuntimeDark_" + id, new Color(0.14f, 0.16f, 0.19f), 0.4f, 0.6f);
            Material glassMat = MakeMat("RuntimeGlass_" + id, new Color(0.11f, 0.26f, 0.33f), 0.88f, 0.1f);
            Material accentMat = MakeMat("RuntimeAccent_" + id, accCol, 0.3f, 0.25f);
            Material flameMat = MakeEmissiveMat("RuntimeFlame_" + id, new Color(1f, 0.52f, 0.15f, 0.9f), new Color(2.8f, 1.25f, 0.3f));

            return BuildAirframe(parent, "JetExterior_" + id, id, hullMat, darkMat, glassMat, accentMat, flameMat,
                twinExhaust, twinTails, forwardStrake, includeTrailsAndFlames, false);
        }

        public static VisualBuildResult BuildEnemyJet(Transform parent)
        {
            Material hullMat = MakeMat("EnemyHull", new Color(0.22f, 0.25f, 0.29f), 0.32f, 0.45f);
            Material darkMat = MakeMat("EnemyDark", new Color(0.08f, 0.09f, 0.11f), 0.4f, 0.6f);
            Material glassMat = MakeMat("EnemyCanopy", new Color(0.58f, 0.14f, 0.12f), 0.85f, 0.2f);
            Material accentMat = MakeEmissiveMat("EnemySignal", new Color(0.92f, 0.22f, 0.18f), new Color(1.2f, 0.22f, 0.16f));
            Material flameMat = MakeEmissiveMat("EnemyFlame", new Color(1f, 0.35f, 0.12f), new Color(2.2f, 0.7f, 0.18f));

            return BuildAirframe(parent, "EnemyJetExterior", "mig29", hullMat, darkMat, glassMat, accentMat, flameMat,
                true, true, true, true, true);
        }

        private static VisualBuildResult BuildAirframe(
            Transform parent, string rootName, string profile,
            Material hull, Material dark, Material glass, Material accent, Material flame,
            bool twinExhaust, bool twinTails, bool forwardStrake, bool includeEffects, bool enemyScale)
        {
            var root = new GameObject(rootName).transform;
            root.SetParent(parent, false);
            if (enemyScale) root.localScale = Vector3.one * 1.1f;

            // Main sculpted fuselage stations: (z, y, halfWidth, halfHeight)
            float widthFactor = twinExhaust ? 1.16f : 1.0f;
            Loft(root, "Airframe", hull, new[]
            {
                new Vector4(-4.1f, -0.04f, 0.62f * widthFactor, 0.32f),
                new Vector4(-2.5f, 0.04f, 1.04f * widthFactor, 0.54f),
                new Vector4(-0.4f, 0.08f, 1.18f * widthFactor, 0.56f),
                new Vector4(1.6f, 0.08f, 0.76f, 0.46f),
                new Vector4(3.1f, 0.02f, 0.45f, 0.34f),
                new Vector4(4.85f, -0.09f, 0.03f, 0.03f)
            });

            // Side air intakes
            foreach (int side in new[] { -1, 1 })
            {
                if (twinExhaust || profile == "f35c" || profile == "su57")
                {
                    Panel(root, "Intake", dark, side, new[]
                    {
                        new Vector3(0.45f, -0.14f, 1.75f),
                        new Vector3(0.98f, -0.16f, 1.65f),
                        new Vector3(1.06f, -0.12f, -1.5f),
                        new Vector3(0.48f, -0.1f, -1.6f)
                    }, 0.28f);
                }
            }
            if (!twinExhaust && profile == "f16c")
            {
                // Ventral chin intake for F-16C Viper look
                Loft(root, "ChinIntake", dark, new[]
                {
                    new Vector4(0.1f, -0.34f, 0.42f, 0.2f),
                    new Vector4(1.85f, -0.34f, 0.44f, 0.2f),
                    new Vector4(2.15f, -0.32f, 0.38f, 0.16f)
                });
            }

            // Bubble canopy
            Loft(root, "GlazedCanopy", glass, new[]
            {
                new Vector4(-0.6f, 0.48f, 0.15f, 0.08f),
                new Vector4(0.35f, 0.54f, 0.54f, 0.44f),
                new Vector4(1.45f, 0.54f, 0.49f, 0.47f),
                new Vector4(2.55f, 0.33f, 0.07f, 0.07f)
            });

            // Wings & tail geometry tailored per aircraft family
            float wingTipX = profile == "f14d" ? 5.2f : (profile == "f35c" ? 4.4f : 4.75f);
            float wingTipZ = profile == "f14d" ? -2.45f : (profile == "su57" ? -1.85f : -1.55f);
            float wingRootFrontZ = forwardStrake ? 1.85f : 1.35f;

            var trails = new List<TrailRenderer>();
            var cones = new List<Transform>();

            foreach (int side in new[] { -1, 1 })
            {
                // Main swept wing
                Panel(root, "MainWing", hull, side, new[]
                {
                    new Vector3(0.68f, 0.03f, wingRootFrontZ),
                    new Vector3(wingTipX, -0.05f, wingTipZ),
                    new Vector3(wingTipX - 0.25f, -0.05f, wingTipZ - 0.62f),
                    new Vector3(0.72f, 0.03f, -1.68f)
                }, 0.085f);

                // Leading-edge wingtip rail + accent stripe
                Panel(root, "TipFlash", accent, side, new[]
                {
                    new Vector3(wingTipX - 0.42f, -0.035f, wingTipZ + 0.32f),
                    new Vector3(wingTipX + 0.06f, -0.035f, wingTipZ + 0.02f),
                    new Vector3(wingTipX - 0.16f, -0.035f, wingTipZ - 0.66f),
                    new Vector3(wingTipX - 0.46f, -0.035f, wingTipZ - 0.54f)
                }, 0.095f);

                // Horizontal stabilator
                Panel(root, "Tailplane", hull, side, new[]
                {
                    new Vector3(0.55f, 0.12f, -2.35f),
                    new Vector3(2.45f, 0.06f, -3.65f),
                    new Vector3(2.2f, 0.06f, -4.18f),
                    new Vector3(0.55f, 0.12f, -3.72f)
                }, 0.07f);

                if (twinTails)
                {
                    // Twin canted vertical stabilizers (F-35 / F/A-18 / F-14 / MiG-29 / Su-57)
                    float finOut = profile == "fa18e" || profile == "f35c" ? 1.25f : 0.96f;
                    Panel(root, "CantedFin", dark, side, new[]
                    {
                        new Vector3(0.58f, 0.32f, -1.95f),
                        new Vector3(finOut, 1.85f, -3.22f),
                        new Vector3(finOut + 0.08f, 1.82f, -3.82f),
                        new Vector3(0.62f, 0.32f, -3.72f)
                    }, 0.075f);
                }

                if (includeEffects)
                {
                    var tip = new GameObject("Wingtip_" + side).transform;
                    tip.SetParent(root, false);
                    tip.localPosition = new Vector3(side * (wingTipX - 0.1f), -0.04f, wingTipZ - 0.55f);
                    var trail = tip.gameObject.AddComponent<TrailRenderer>();
                    trail.time = 0.65f;
                    trail.startWidth = 0.12f;
                    trail.endWidth = 0.01f;
                    trail.sharedMaterial = MakeEmissiveMat("ContrailMat", new Color(0.92f, 0.95f, 1f, 0.42f), new Color(0.6f, 0.65f, 0.75f));
                    trail.emitting = false;
                    trails.Add(trail);
                }
            }

            if (!twinTails)
            {
                // Single tall centerline F-16C dorsal fin
                Panel(root, "CenterFin", dark, 1, new[]
                {
                    new Vector3(0.03f, 0.35f, -1.85f),
                    new Vector3(0.02f, 2.25f, -3.35f),
                    new Vector3(0.02f, 2.20f, -3.98f),
                    new Vector3(0.03f, 0.35f, -3.82f)
                }, 0.12f);
                Panel(root, "FinStripe", accent, 1, new[]
                {
                    new Vector3(0.03f, 1.92f, -3.08f),
                    new Vector3(0.02f, 2.24f, -3.35f),
                    new Vector3(0.02f, 2.20f, -3.96f),
                    new Vector3(0.03f, 1.90f, -3.86f)
                }, 0.135f);
            }

            // Exhaust nozzles + afterburner cones
            float[] nozzleXs = twinExhaust ? new[] { -0.48f, 0.48f } : new[] { 0f };
            float nozzleRadius = twinExhaust ? 0.33f : 0.42f;
            foreach (float nx in nozzleXs)
            {
                Transform nozzle = Loft(root, "ExhaustNozzle", dark, new[]
                {
                    new Vector4(-4.22f, -0.06f, nozzleRadius * 0.85f, nozzleRadius * 0.85f),
                    new Vector4(-3.75f, -0.06f, nozzleRadius * 1.05f, nozzleRadius * 1.05f),
                    new Vector4(-2.0f, -0.04f, nozzleRadius * 1.05f, nozzleRadius * 1.05f)
                });
                nozzle.localPosition = new Vector3(nx, 0f, 0f);

                if (includeEffects)
                {
                    Transform cone = CreatePlumeCone(root, flame, new Vector3(nx, -0.06f, -4.18f), nozzleRadius * 0.78f);
                    cones.Add(cone);
                }
            }

            // Nose pitot marker for cockpit view reference
            var noseMarker = new GameObject("NoseMarker").transform;
            noseMarker.SetParent(root, false);
            noseMarker.localPosition = new Vector3(0f, -0.09f, 4.85f);

            return new VisualBuildResult
            {
                Root = root.gameObject,
                AfterburnerCones = cones.ToArray(),
                WingtipTrails = trails.ToArray(),
                FlameMaterial = flame,
                NoseForwardMarker = noseMarker
            };
        }

        private static Transform CreatePlumeCone(Transform parent, Material flameMat, Vector3 pos, float baseRadius)
        {
            var go = new GameObject("AfterburnerPlume");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            const int segs = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            // Tip pointing back (-Z)
            for (int i = 0; i < segs; i++)
            {
                float a = i * 2f * Mathf.PI / segs;
                verts.Add(new Vector3(Mathf.Cos(a) * baseRadius, Mathf.Sin(a) * baseRadius, 0f));
                verts.Add(new Vector3(Mathf.Cos(a) * baseRadius * 0.42f, Mathf.Sin(a) * baseRadius * 0.42f, -0.65f));
            }
            verts.Add(new Vector3(0f, 0f, -1.25f));
            int tip = verts.Count - 1;
            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                int a0 = i * 2, a1 = i * 2 + 1;
                int b0 = n * 2, b1 = n * 2 + 1;
                tris.AddRange(new[] { a0, b0, b1, a0, b1, a1, a1, b1, tip });
            }

            Mesh mesh = new Mesh { name = "PlumeCone", vertices = verts.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = flameMat;
            go.AddComponent<FlightMeshLifetime>().mesh = mesh;
            return go.transform;
        }

        private static Transform Loft(Transform root, string name, Material mat, Vector4[] stations)
        {
            const int sides = 12;
            var v = new List<Vector3>();
            var indices = new List<int>();
            for (int j = 0; j < stations.Length; j++)
            {
                Vector4 s = stations[j];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2f * Mathf.PI / sides;
                    v.Add(new Vector3(Mathf.Cos(angle) * s.z, s.y + Mathf.Sin(angle) * s.w, s.x));
                    if (j == 0) continue;
                    int a = (j - 1) * sides + i;
                    int b = (j - 1) * sides + (i + 1) % sides;
                    indices.AddRange(new[] { a, b, b + sides, a, b + sides, a + sides });
                }
            }
            int last = (stations.Length - 1) * sides;
            for (int i = 1; i < sides - 1; i++)
                indices.AddRange(new[] { 0, i + 1, i, last, last + i, last + i + 1 });
            return Surface(root, name, mat, v.ToArray(), indices.ToArray());
        }

        private static void Panel(Transform root, string name, Material mat, int side, Vector3[] outline, float thickness)
        {
            var v = new Vector3[8];
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = outline[i];
                p.x *= side;
                v[i] = p;
                v[i + 4] = p - Vector3.up * thickness;
            }
            int[] tri = { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0 };
            if (side < 0) System.Array.Reverse(tri);
            Surface(root, name, mat, v, tri);
        }

        private static Transform Surface(Transform parent, string name, Material mat, Vector3[] vertices, int[] triangles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Mesh mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<FlightMeshLifetime>().mesh = mesh;
            return go.transform;
        }

        public static Material MakeMat(string name, Color color, float smoothness, float metallic)
        {
            var mat = CloneTemplate(ref litTemplate, "Materials/LitTemplate");
            mat.name = name;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material MakeEmissiveMat(string name, Color baseColor, Color emission)
        {
            var mat = CloneTemplate(ref emissiveTemplate, "Materials/EmissiveTemplate");
            mat.name = name;
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }

        public static Material MakeTransparentMat(string name, Color baseColor, Color emission)
        {
            var mat = CloneTemplate(ref transparentTemplate, "Materials/HudGlass");
            mat.name = name;
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return mat;
        }
    }
}
