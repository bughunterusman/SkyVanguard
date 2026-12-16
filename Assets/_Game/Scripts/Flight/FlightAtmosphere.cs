using UnityEngine;
using UnityEngine.Rendering;

namespace SkyVanguard
{
    // Bake the distant cloud field once. The horizon follows translation but stays level in turns.
    public sealed class FlightAtmosphere : MonoBehaviour
    {
        private Transform eye;
        private Material skyMaterial, cloudMaterial;
        private Texture2D skyMap, cloudMap;
        private Transform deck;
        private Vector3 deckOrigin;

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        public static void Create(Camera camera, Light sun, TimeOfDayMode mode, bool high)
        {
            var obj = new GameObject("Flight sky");
            var atmosphere = obj.AddComponent<FlightAtmosphere>();
            atmosphere.eye = camera.transform;
            obj.transform.position = camera.transform.position;
            Vector3 lightDir = sun != null ? -sun.transform.forward : Vector3.up;
            atmosphere.BuildSky(mode, high, lightDir);
            atmosphere.BuildCloudLayer(mode, high);
        }

        private void LateUpdate()
        {
            if (eye != null) transform.position = eye.position;
            if (deck != null) deck.position = deckOrigin + new Vector3(7f, 0f, -2f) * Time.timeSinceLevelLoad;
        }

        private void OnDestroy()
        {
            if (skyMaterial != null) Destroy(skyMaterial);
            if (skyMap != null) Destroy(skyMap);
            if (cloudMaterial != null) Destroy(cloudMaterial);
            if (cloudMap != null) Destroy(cloudMap);
            if (deck != null) Destroy(deck.gameObject);
        }

        public static float Clouds(float x, float y)
        {
            return 0.50f * Mathf.PerlinNoise(x, y) +
                   0.26f * Mathf.PerlinNoise(2.07f * x + 18f, 2.07f * y) +
                   0.14f * Mathf.PerlinNoise(4.31f * x, 4.31f * y + 43f) +
                   0.07f * Mathf.PerlinNoise(9.05f * x, 9.05f * y) +
                   0.03f * Mathf.PerlinNoise(19f * x, 19f * y);
        }

        private void BuildSky(TimeOfDayMode mode, bool high, Vector3 light)
        {
            Color zenith = high ? Rgb(15, 53, 107) : Rgb(24, 74, 139);
            Color horizon = Rgb(222, 223, 211);
            Color cloud = Rgb(252, 248, 236), shadow = Rgb(134, 159, 189), glow = Rgb(255, 236, 192);
            if (mode == TimeOfDayMode.Golden)
            {
                zenith = Rgb(38, 77, 124); horizon = Rgb(255, 207, 144);
                shadow = Rgb(139, 133, 144); cloud = Rgb(255, 229, 186); glow = Rgb(255, 184, 83);
            }
            else if (mode == TimeOfDayMode.Sunset)
            {
                zenith = Rgb(28, 39, 86); horizon = Rgb(252, 136, 82);
                shadow = Rgb(108, 79, 102); cloud = Rgb(255, 165, 112); glow = Rgb(255, 134, 58);
            }
            else if (mode == TimeOfDayMode.Night)
            {
                zenith = Rgb(4, 9, 25); horizon = Rgb(55, 73, 104);
                shadow = Rgb(19, 29, 48); cloud = Rgb(66, 80, 102); glow = Rgb(84, 111, 165);
            }
            RenderSettings.fogColor = horizon;
            const int width = 2048, height = 512;
            var pixels = new Color32[width * height];
            var stars = new System.Random(4256);
            var dx = new float[width];
            var dz = new float[width];
            for (int x = 0; x < width; x++)
            {
                float a = (x + 0.5f) * Mathf.PI * 2f / width;
                dx[x] = Mathf.Sin(a);
                dz[x] = Mathf.Cos(a);
            }
            // Give the horizon the most texels. Project noise onto a cloud plane for perspective.
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float altitude = SkyAngle(v);
                float sy = Mathf.Sin(altitude), horizontal = Mathf.Cos(altitude);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.012f, 0.20f, sy));
                float radius = 3.5f * horizontal / Mathf.Max(0.13f, sy + 0.072f);
                Color baseColor = Color.Lerp(horizon, zenith, 1f - Mathf.Exp(-Mathf.Max(sy, 0f) * 4f));
                for (int x = 0; x < width; x++)
                {
                    float facing = Mathf.Clamp01(horizontal * (light.x * dx[x] + light.z * dz[x]) + light.y * sy);
                    float d = 1f - facing;
                    Color c = baseColor + glow * (0.23f * Mathf.Exp(-6f * d) + 0.43f * Mathf.Exp(-100f * d));
                    if (mode == TimeOfDayMode.Night && stars.NextDouble() < 0.002 && sy > 0.08f)
                        c += Color.white * (float)stars.NextDouble() * 0.72f;
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01((0.000088f - d) * 38000f));
                    if (fade > 0f)
                    {
                        float u = 88f + radius * dx[x], w = 173f + radius * dz[x];
                        float n = Clouds(u, w);
                        float opacity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.65f, n)) * fade;
                        if (opacity > 0f)
                        {
                            float slope = n - Clouds(u + light.x * 0.13f, w + light.z * 0.13f);
                            float illumination = 0.73f + slope * 2.7f - (n - 0.53f) * 2.6f;
                            Color scattered = Color.Lerp(shadow, cloud, illumination) + glow * (0.3f * Mathf.Exp(-10f * d));
                            c = Color.Lerp(c, scattered, opacity);
                        }
                    }
                    pixels[y * width + x] = c;
                }
            }
            skyMap = Texture("Atmospheric scattering", width, height, pixels);
            skyMap.wrapModeU = TextureWrapMode.Repeat;
            skyMaterial = JetVisualBuilder.MakeEmissiveMat("Horizon", Color.black, Color.white);
            skyMaterial.SetTexture("_EmissionMap", skyMap);
            skyMaterial.SetFloat("_Smoothness", 0f);
            skyMaterial.SetInt("_Cull", 0);
            skyMaterial.SetInt("_ZWrite", 0);
            skyMaterial.renderQueue = 1000;
            const int cols = 96, rows = 40;
            Vector3[] verts = new Vector3[(cols + 1) * (rows + 1)];
            Vector2[] uv = new Vector2[verts.Length];
            int[] indices = new int[cols * rows * 6];
            int k = 0;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= cols; i++)
            {
                int p = j * (cols + 1) + i;
                uv[p] = new Vector2(i / (float)cols, j / (float)rows);
                float a = uv[p].x * Mathf.PI * 2f;
                float b = j == 0 ? -Mathf.PI * 0.5f : SkyAngle(uv[p].y);
                verts[p] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)) * 180f;
                if (i == 0 || j == 0) continue;
                indices[k++] = p - cols - 2; indices[k++] = p - 1; indices[k++] = p;
                indices[k++] = p - cols - 2; indices[k++] = p; indices[k++] = p - cols - 1;
            }
            DrawMesh(gameObject, new Mesh { vertices = verts, uv = uv, triangles = indices }, skyMaterial);
        }

        private static float SkyAngle(float v) => -0.15f + 0.85f * v + (Mathf.PI * 0.5f - 0.70f) * v * v;

        public static Texture2D Texture(string label, int w, int h, Color32[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = label, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        private static void DrawMesh(GameObject obj, Mesh mesh, Material mat)
        {
            mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<FlightMeshLifetime>().mesh = mesh;
            var r = obj.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void BuildCloudLayer(TimeOfDayMode mode, bool high)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            if (shader == null) return;
            const int n = 512;
            Color32[] pixels = new Color32[n * n];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n - 0.5f, v = z / (float)n - 0.5f;
                float noise = Clouds(45f + u * 9f, 72f + v * 9f);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.60f, noise));
                float edge = Mathf.Clamp01(2.7f - 12f * (u * u + v * v));
                float value = Mathf.Clamp01(0.35f + noise);
                pixels[z * n + x] = new Color(value, value, value, alpha * edge * (high ? 0.91f : 0.51f));
            }
            cloudMap = Texture("Cloud wisps", n, n, pixels);
            Color tint = mode == TimeOfDayMode.Night ? Rgb(51, 66, 91) : mode == TimeOfDayMode.Day ? Rgb(222, 235, 249) : Rgb(255, 188, 143);
            cloudMaterial = new Material(shader) { name = "Cloud layer", mainTexture = cloudMap, color = tint };
            cloudMaterial.renderQueue = 2995;
            deck = new GameObject("Drifting cumulus").transform;
            deckOrigin = new Vector3(0f, high ? 925f : 1920f, 0f);
            deck.position = deckOrigin;
            System.Random rng = new System.Random(712);
            int count = high ? 48 : 10;
            for (int i = 0; i < count; i++)
            {
                var obj = new GameObject("Cloud bank");
                obj.transform.SetParent(deck, false);
                obj.transform.localPosition = new Vector3(rng.Next(-9500,9500), rng.Next(-165,165), rng.Next(-8500,10500));
                obj.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
                float s = high ? rng.Next(1800, 3500) : rng.Next(1100, 2050);
                var mesh = new Mesh
                {
                    vertices = new[] { new Vector3(-s, 0, -s), new Vector3(-s, 0, s), new Vector3(s, 0, s), new Vector3(s, 0, -s), new Vector3(0, 170, 0) },
                    uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right, Vector2.one * 0.5f },
                    triangles = new[] { 0,1,4, 1,2,4, 2,3,4, 3,0,4 }
                };
                DrawMesh(obj, mesh, cloudMaterial);
            }
        }
    }
}
