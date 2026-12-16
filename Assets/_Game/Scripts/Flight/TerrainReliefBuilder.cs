using UnityEngine;
using UnityEngine.Rendering;

namespace SkyVanguard
{
    public static class TerrainReliefBuilder
    {
        public static float CanyonCenter(float z) => 720f * Mathf.Sin(z * 0.00048f) + 260f * Mathf.Cos(z * 0.0011f);

        public static void CreateEnvironment(Transform root, string sceneName, Material metal, Material stone, Material accent)
        {
            bool high = sceneName == "HighAltitude", canyon = sceneName == "Canyon";
            if (high)
            {
                var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
                surface.name = "Ocean";
                surface.layer = LayerMask.NameToLayer("Terrain");
                surface.transform.SetParent(root, false);
                surface.transform.localPosition = new Vector3(0f, -1f, 0f);
                surface.transform.localScale = new Vector3(36000f, 2f, 36000f);
                var mat = JetVisualBuilder.MakeMat("Ocean", Color.white, 0.58f, 0f);
                BindMap(surface, mat, SurfaceTexture(false), 21f);
                return;
            }

            var floor = GameObject.Find("Range surface");
            if (floor != null) floor.GetComponent<MeshRenderer>().enabled = false;
            CreateRelief(root, canyon);
            if (!canyon) CreateAirbaseBuildings(root, metal, stone, accent);
            // The runway's name contains a slash, which Transform.Find interprets as a path.
            var range = GameObject.Find("Flight range");
            if (range == null) return;
            foreach (Transform runway in range.transform)
            {
                if (runway.name != "Runway 36 / 18") continue;
                var asphalt = JetVisualBuilder.MakeMat("Weathered asphalt", Color.white, 0.27f, 0f);
                BindMap(runway.gameObject, asphalt, SurfaceTexture(true), 1f);
                asphalt.SetTextureScale("_BaseMap", new Vector2(1f, 38f));
            }
        }

        private static void BindMap(GameObject go, Material mat, Texture2D map, float repeats)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            mat.SetTexture("_BaseMap", map);
            mat.SetTextureScale("_BaseMap", Vector2.one * repeats);
            var owner = go.GetComponent<FlightMeshLifetime>() ?? go.AddComponent<FlightMeshLifetime>();
            owner.map = map;
            owner.material = mat;
        }

        private static Texture2D SurfaceTexture(bool runway)
        {
            const int n = 512;
            var pixels = new Color32[n * n];
            var rng = new System.Random(713);
            Color ground = new Color(0.09f, 0.27f, 0.39f);
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = z / (float)n;
                float grain = (float)rng.NextDouble() - 0.5f;
                float p = Mathf.PerlinNoise(u * 7f, v * 7f);
                float streak = Mathf.PerlinNoise(u * 115f, v * 3f);
                float grit = Mathf.PerlinNoise(u * 94f, v * 95f);
                float seam = Mathf.Min(1f, Mathf.Min(u, Mathf.Min(1f-u, Mathf.Min(v,1f-v))) * 12f);
                float shade = (p - 0.5f) * 0.25f + (grit - 0.5f) * 0.18f;
                if (runway)
                {
                    float tire = Mathf.Abs(Mathf.Abs(u - 0.5f) - 0.046f);
                    float rubber = Mathf.Clamp01(1f - tire * 22f) * (0.11f + 0.10f * streak);
                    float joint = (x % 128 == 0 || z % 128 == 0) ? 0.066f : 0f;
                    pixels[z*n+x] = new Color(0.30f, 0.32f, 0.34f) * (1f + 0.34f * grain + shade - rubber - joint);
                }
                else
                {
                    float ripple = Mathf.PerlinNoise(u * 19f + 12f * p, v * 150f);
                    shade += (ripple - 0.5f) * 0.82f;
                    pixels[z*n+x] = ground * (1f + seam * shade + grain * 0.06f);
                }
            }
            Texture2D texture = FlightAtmosphere.Texture("Ground detail", n, n, pixels);
            texture.wrapMode = TextureWrapMode.Repeat;
            return texture;
        }

        // Concentrate tessellation around the flight corridor.
        private static float Across(float u)
        {
            float t = 2f * u - 1f;
            return t * (4200f + 9300f * t * t);
        }

        private static float Height(float x, float z, bool canyon)
        {
            float valley = canyon ? CanyonCenter(z) : 490f * Mathf.Sin(z * 0.00052f);
            float distance = Mathf.Abs(x - valley);
            float noise = Mathf.PerlinNoise(43f + x * 0.00055f, 18f + z * 0.00065f);
            float ridges = 1f - Mathf.Pow(2f * noise - 1f, 2f);
            float crag = FlightAtmosphere.Clouds(26f + x * 0.0022f, 37f + z * 0.0022f);
            float rise;
            if (canyon)
            {
                // Keep a continuous departure lane, including the bend into the first gate.
                float departure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2450f, -850f, z));
                distance = Mathf.Min(distance, Mathf.Abs(x - valley * departure));
                if (z < -850f) distance = Mathf.Min(distance, Mathf.Abs(x));
                rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(335f, 920f, distance + 190f * (crag - 0.5f)));
                float shelf = 570f + 340f * noise + 245f * crag;
                float raw = rise * shelf;
                return -3f + raw + rise * (Mathf.Sin(raw * 0.041f) * 15f + (crag - 0.5f) * 125f);
            }
            rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(610f, 3450f, distance));
            float ridgeHeight = 260f + 620f * ridges * ridges + 770f * (crag - 0.35f);
            float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7100f, 11200f, Mathf.Abs(z)));
            return -5f + Mathf.Max(0f, ridgeHeight) * Mathf.Max(rise, back);
        }

        private static void CreateRelief(Transform root, bool canyon)
        {
            const int n = 321;
            var verts = new Vector3[n * n];
            var uv = new Vector2[n * n];
            var indices = new int[(n - 1) * (n - 1) * 6];
            int k = 0;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int p = z * n + x;
                uv[p] = new Vector2(x / (n-1f), z / (n-1f));
                float px = Across(uv[p].x), pz = 27000f * (uv[p].y - 0.5f);
                verts[p] = new Vector3(px, Mathf.Max(-0.025f, Height(px, pz, canyon)), pz);
                if (x == 0 || z == 0) continue;
                indices[k++] = p-n-1; indices[k++] = p-1; indices[k++] = p;
                indices[k++] = p-n-1; indices[k++] = p; indices[k++] = p-n;
            }
            var mesh = new Mesh { name = "Ridgelines", indexFormat = IndexFormat.UInt32, vertices = verts, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(canyon ? "Red Canyon" : "Desert ridges");
            go.transform.SetParent(root, false);
            go.layer = LayerMask.NameToLayer("Terrain");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            const int resolution = 1024;
            var pixels = new Color32[resolution * resolution];
            var scatter = new Color32[resolution * resolution];
            var sandstone = canyon ? new Color(0.78f, 0.43f, 0.25f) : new Color(0.79f, 0.63f, 0.47f);
            var rock = canyon ? new Color(0.41f, 0.19f, 0.14f) : new Color(0.41f, 0.355f, 0.33f);
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                float u = (x + 0.5f) / resolution, v = (z + 0.5f) / resolution;
                float px = Across(u), pz = 27000f * (v - 0.5f);
                float gx = u * (n - 1), gz = v * (n - 1);
                int i = (int)gx + n * (int)gz;
                float a = Mathf.Lerp(verts[i].y, verts[i + 1].y, gx % 1f);
                float b = Mathf.Lerp(verts[i+n].y, verts[i+n+1].y, gx % 1f);
                float altitude = Mathf.Lerp(a, b, gz % 1f);
                float fine = Mathf.PerlinNoise(px * 0.034f, pz * 0.029f);
                float coarse = Mathf.PerlinNoise(44f + px * 0.002f, 81f + pz * 0.003f);
                float bed = altitude + coarse * 72f + fine * 17f;
                float strata = Mathf.Sin(bed * 0.095f) * 0.042f + Mathf.Sin(bed * 0.23f) * 0.036f;
                float exposure = Mathf.Clamp01((altitude - 100f) / 570f + 1.2f * (coarse - 0.47f) + (fine - 0.5f) * 0.45f);
                Color c = Color.Lerp(sandstone, rock, exposure);
                c *= 0.87f + fine * 0.24f + strata + 0.11f * Mathf.Sin(bed * 0.032f);
                float haze = Mathf.InverseLerp(1200f, 12000f, Mathf.Max(Mathf.Abs(px), Mathf.Abs(pz)));
                float dust = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, 105f, altitude));
                Color valley = canyon ? new Color(0.69f, 0.44f, 0.29f) : new Color(0.77f, 0.61f, 0.45f);
                float wash = Mathf.PerlinNoise(px * 0.0032f + coarse, pz * 0.0015f);
                float sand = 0.78f + fine * 0.19f + wash * 0.21f;
                sand -= 0.11f * Mathf.Clamp01(1f - Mathf.Abs(wash - 0.6f) * 30f);
                c = Color.Lerp(valley * sand, c, dust);
                int index = z * resolution + x;
                pixels[index] = c * (1f - haze * 0.63f);
                scatter[index] = Color.white * Mathf.Sqrt(haze * 0.74f);
            }
            Color hazeTint = GameSessionData.ActiveTimeOfDay switch
            {
                TimeOfDayMode.Night => new Color(0.028f, 0.048f, 0.096f),
                TimeOfDayMode.Sunset => new Color(0.65f, 0.28f, 0.18f),
                TimeOfDayMode.Golden => new Color(0.72f, 0.52f, 0.36f),
                _ => new Color(0.53f, 0.65f, 0.78f)
            };
            var mat = JetVisualBuilder.MakeEmissiveMat("Weathered rock", Color.white, hazeTint);
            mat.SetFloat("_Smoothness", 0.06f);
            var hazeMap = FlightAtmosphere.Texture("Atmospheric perspective", resolution, resolution, scatter);
            mat.SetTexture("_EmissionMap", hazeMap);
            go.AddComponent<FlightMeshLifetime>().secondaryMap = hazeMap;
            BindMap(go, mat, FlightAtmosphere.Texture("Strata", resolution, resolution, pixels), 1f);
            go.GetComponent<FlightMeshLifetime>().mesh = mesh;
        }

        private static void CreateAirbaseBuildings(Transform root, Material metal, Material stone, Material accent)
        {
            var baseGroup = new GameObject("DesertAirbase").transform;
            baseGroup.SetParent(root, false);
            int terrainLayer = LayerMask.NameToLayer("Terrain");

            Material concrete = stone != null ? stone : JetVisualBuilder.MakeMat("Concrete", new Color(0.55f, 0.53f, 0.49f), 0.15f, 0f);
            Material hangarMat = metal != null ? metal : JetVisualBuilder.MakeMat("HangarAlloy", new Color(0.42f, 0.46f, 0.49f), 0.3f, 0.4f);
            Material glassTower = JetVisualBuilder.MakeEmissiveMat("ControlTowerGlass", new Color(0.18f, 0.48f, 0.58f), new Color(0.25f, 0.55f, 0.65f));
            Material beaconMat = accent != null ? accent : JetVisualBuilder.MakeEmissiveMat("AirbaseBeacon", new Color(1f, 0.65f, 0.2f), new Color(1.8f, 0.9f, 0.2f));

            // Control Tower east of runway
            PropBox(baseGroup, "ControlTowerBase", new Vector3(95f, 13f, -650f), new Vector3(11f, 26f, 11f), concrete, terrainLayer);
            PropBox(baseGroup, "ControlTowerCab", new Vector3(95f, 28f, -650f), new Vector3(16f, 6f, 16f), glassTower, terrainLayer);
            PropBox(baseGroup, "ControlTowerRoof", new Vector3(95f, 31.8f, -650f), new Vector3(18f, 1.5f, 18f), hangarMat, terrainLayer);
            PropBox(baseGroup, "ControlTowerBeacon", new Vector3(95f, 34.5f, -650f), new Vector3(1.8f, 3.5f, 1.8f), beaconMat, terrainLayer);

            // Hangars & tarmac aprons
            for (int i = 0; i < 3; i++)
            {
                float zPos = -1050f + i * 151f;
                PropBox(baseGroup, $"Hangar_{i}", new Vector3(112f, 8f, zPos), new Vector3(42f, 16f, 52f), hangarMat, terrainLayer);
                PropBox(baseGroup, "Hangar apron", new Vector3(65f, -0.18f, zPos), new Vector3(70f, 0.36f, 78f), concrete, terrainLayer);
                var doorMat = JetVisualBuilder.MakeMat("Hangar doors", new Color(0.18f, 0.22f, 0.25f), 0.2f, 0.25f);
                PropBox(baseGroup, "Hangar doors", new Vector3(90.6f, 6f, zPos), new Vector3(1.1f, 12f, 42f), doorMat, terrainLayer);
                for (int rib = -3; rib <= 3; rib++)
                    PropBox(baseGroup, "Door rib", new Vector3(89.9f, 6f, zPos + rib * 6f), new Vector3(0.45f, 12f, 0.26f), hangarMat, terrainLayer);
                PropBox(baseGroup, "Roof", new Vector3(112f, 16.2f, zPos), new Vector3(46f, 0.75f, 55f), concrete, terrainLayer);
                PropBox(baseGroup, $"HangarAccent_{i}", new Vector3(90.5f, 14f, zPos), new Vector3(1.2f, 2.2f, 52f), beaconMat, terrainLayer);
            }

            // Fuel storage tanks
            for (int i = 0; i < 4; i++)
            {
                var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tank.name = $"FuelTank_{i}";
                tank.layer = terrainLayer;
                tank.transform.SetParent(baseGroup, false);
                tank.transform.localPosition = new Vector3(-92f, 5.5f, -860f + i * 38f);
                tank.transform.localScale = new Vector3(14f, 5.5f, 14f);
                tank.GetComponent<Renderer>().sharedMaterial = concrete;
            }

            // Illuminated approach & edge lights along runway
            var edge = JetVisualBuilder.MakeEmissiveMat("Runway lamps", Color.white, new Color(2f, 1.9f, 1.5f));
            for (int z = -1250; z <= 1250; z += 75)
            {
                PropBox(baseGroup, "RunwayLightL_" + z, new Vector3(-32f, 0.6f, z), new Vector3(0.68f, 0.34f, 0.68f), edge, terrainLayer);
                PropBox(baseGroup, "RunwayLightR_" + z, new Vector3(32f, 0.6f, z), new Vector3(0.68f, 0.34f, 0.68f), edge, terrainLayer);
            }
        }

        private static void PropBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

    }
}
