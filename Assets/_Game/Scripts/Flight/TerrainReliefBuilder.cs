using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public static class TerrainReliefBuilder
    {
        public static void CreateEnvironment(Transform root, string sceneName, Material sand, Material stone, Material metal, Material accent)
        {
            if (sceneName == "Canyon")
            {
                CreateCanyonRelief(root, sand, stone);
                CreateClouds(root, 1250f, 36);
            }
            else if (sceneName == "HighAltitude")
            {
                CreateHighAltitudeClouds(root);
            }
            else
            {
                CreateDesertRelief(root, sand, stone);
                CreateAirbaseBuildings(root, metal, stone, accent);
                CreateClouds(root, 1550f, 32);
            }
        }

        private static void CreateDesertRelief(Transform root, Material sand, Material stone)
        {
            const int n = 105;
            const float spacing = 240f;
            var v = new Vector3[n * n];
            var floor = new List<int>();
            var cliffs = new List<int>();
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float px = (x - n / 2) * spacing;
                    float pz = (z - n / 2) * spacing;
                    float corridor = Mathf.Abs(px - 490f * Mathf.Sin(pz * 0.00052f));
                    float runwayKeepClear = Mathf.Abs(px) < 280f && Mathf.Abs(pz) < 1800f ? 0f : 1f;
                    float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(850, 3700, corridor)) * runwayKeepClear;
                    float noise = Mathf.PerlinNoise(px * 0.00023f + 32f, pz * 0.00023f + 71f);
                    float detail = Mathf.PerlinNoise(px * 0.00081f + 12f, pz * 0.00081f + 5f);
                    float y = -4f + rise * (220f + 1250f * noise * noise + 380f * detail);
                    int i = z * n + x;
                    v[i] = new Vector3(px, y, pz);
                    if (z == 0 || x == 0) continue;
                    var group = y > 430f && detail > 0.42f ? cliffs : floor;
                    group.AddRange(new[] { i - n - 1, i - 1, i, i - n - 1, i, i - n });
                }
            }
            BuildMeshObject(root, "DesertRidgelines", v, floor, cliffs, sand, stone, true);
        }

        private static void CreateCanyonRelief(Transform root, Material sand, Material stone)
        {
            Material ochre = JetVisualBuilder.MakeMat("CanyonOchre", new Color(0.71f, 0.36f, 0.21f), 0.14f, 0f);
            Material redCliff = JetVisualBuilder.MakeMat("CanyonCliff", new Color(0.45f, 0.21f, 0.14f), 0.12f, 0f);

            const int n = 120;
            const float spacing = 210f;
            var v = new Vector3[n * n];
            var floor = new List<int>();
            var cliffs = new List<int>();
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float px = (x - n / 2) * spacing;
                    float pz = (z - n / 2) * spacing;
                    float centerline = 720f * Mathf.Sin(pz * 0.00048f) + 260f * Mathf.Cos(pz * 0.0011f);
                    float dist = Mathf.Abs(px - centerline);
                    // Keep southern takeoff runway zone flat
                    if (pz < -2400f && Mathf.Abs(px) < 420f) dist = 0f;
                    float wall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(340f, 920f, dist));
                    float plateauNoise = Mathf.PerlinNoise(px * 0.00045f + 19f, pz * 0.00045f + 87f);
                    float crags = Mathf.PerlinNoise(px * 0.0014f + 4f, pz * 0.0014f + 13f);
                    float y = -3f + wall * (560f + 420f * plateauNoise + 160f * crags);
                    int i = z * n + x;
                    v[i] = new Vector3(px, y, pz);
                    if (z == 0 || x == 0) continue;
                    var group = y > 220f ? cliffs : floor;
                    group.AddRange(new[] { i - n - 1, i - 1, i, i - n - 1, i, i - n });
                }
            }
            BuildMeshObject(root, "RedCanyonWalls", v, floor, cliffs, ochre, redCliff, true);
        }

        private static void CreateHighAltitudeClouds(Transform root)
        {
            Material cloudMat = JetVisualBuilder.MakeMat("StratosphereClouds", new Color(0.92f, 0.95f, 0.98f), 0.05f, 0f);
            Material lowerSea = JetVisualBuilder.MakeMat("OceanBelow", new Color(0.11f, 0.25f, 0.42f), 0.65f, 0.1f);

            // Deep ocean far below at y = 0
            var sea = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sea.name = "DistantOcean";
            sea.transform.SetParent(root, false);
            sea.transform.localPosition = new Vector3(0f, -2f, 0f);
            sea.transform.localScale = new Vector3(36000f, 2f, 36000f);
            sea.GetComponent<Renderer>().sharedMaterial = lowerSea;
            sea.layer = LayerMask.NameToLayer("Terrain");

            // Expansive cloud deck around 700-1100 m altitude
            var deck = new GameObject("CloudDeck").transform;
            deck.SetParent(root, false);
            Random.State prev = Random.state;
            Random.InitState(505);
            for (int i = 0; i < 65; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(puff.GetComponent<Collider>());
                puff.name = "CloudBank_" + i;
                puff.transform.SetParent(deck, false);
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(400f, 11000f);
                puff.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * dist,
                    Random.Range(680f, 1080f),
                    Mathf.Sin(angle) * dist + 1500f);
                puff.transform.localScale = new Vector3(
                    Random.Range(650f, 1550f),
                    Random.Range(110f, 240f),
                    Random.Range(650f, 1550f));
                puff.GetComponent<Renderer>().sharedMaterial = cloudMat;
            }
            Random.state = prev;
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
                float zPos = -980f + i * 165f;
                PropBox(baseGroup, $"Hangar_{i}", new Vector3(112f, 8f, zPos), new Vector3(42f, 16f, 52f), hangarMat, terrainLayer);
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
            for (int z = -1250; z <= 1250; z += 250)
            {
                PropBox(baseGroup, "RunwayLightL_" + z, new Vector3(-32f, 0.6f, z), new Vector3(1.1f, 1.1f, 1.1f), beaconMat, terrainLayer);
                PropBox(baseGroup, "RunwayLightR_" + z, new Vector3(32f, 0.6f, z), new Vector3(1.1f, 1.1f, 1.1f), beaconMat, terrainLayer);
            }
        }

        private static void CreateClouds(Transform root, float altitude, int count)
        {
            Material cloudMat = JetVisualBuilder.MakeMat("SkyCloud", new Color(0.96f, 0.96f, 0.95f), 0.04f, 0f);
            var clouds = new GameObject("AmbientClouds").transform;
            clouds.SetParent(root, false);
            Random.State prev = Random.state;
            Random.InitState(777);
            for (int i = 0; i < count; i++)
            {
                var cluster = new GameObject("CloudCluster_" + i).transform;
                cluster.SetParent(clouds, false);
                cluster.localPosition = new Vector3(
                    Random.Range(-8500f, 8500f),
                    altitude + Random.Range(-180f, 420f),
                    Random.Range(-5500f, 10500f));

                int puffs = Random.Range(3, 6);
                for (int p = 0; p < puffs; p++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.Destroy(puff.GetComponent<Collider>());
                    puff.transform.SetParent(cluster, false);
                    puff.transform.localPosition = new Vector3(
                        Random.Range(-320f, 320f),
                        Random.Range(-35f, 55f),
                        Random.Range(-280f, 280f));
                    puff.transform.localScale = new Vector3(
                        Random.Range(420f, 880f),
                        Random.Range(95f, 190f),
                        Random.Range(380f, 820f));
                    puff.GetComponent<Renderer>().sharedMaterial = cloudMat;
                }
            }
            Random.state = prev;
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

        private static void BuildMeshObject(Transform root, string name, Vector3[] verts, List<int> sub0, List<int> sub1, Material mat0, Material mat1, bool addCollider)
        {
            var mesh = new Mesh { name = name, vertices = verts, subMeshCount = 2 };
            mesh.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetTriangles(sub0, 0);
            mesh.SetTriangles(sub1, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.layer = LayerMask.NameToLayer("Terrain");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat0, mat1 };
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<FlightMeshLifetime>().mesh = mesh;
        }
    }
}
