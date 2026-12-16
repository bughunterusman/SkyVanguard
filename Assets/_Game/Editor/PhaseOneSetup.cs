using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SkyVanguard.Editor
{
    public static class PhaseOneSetup
    {
        private const string Root = "Assets/_Game/";
        private const string ScenePath = Root + "Scenes/Desert.unity";
        private const string PrefabPath = Root + "Prefabs/Kestrel.prefab";
        private static readonly string[] Layers = { "Player", "Enemy", "Terrain", "Projectile", "Trigger" };

        [MenuItem("Sky Vanguard/Phase 1/Open or create flight range")]
        public static void OpenRange()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (GraphicsSettings.currentRenderPipeline == null || Shader.Find("Universal Render Pipeline/Lit") == null)
                throw new System.InvalidOperationException("Open the kit in a Universal 3D project with URP active.");
            foreach (string folder in new[] { "Scenes", "Materials", "Prefabs" })
                if (!AssetDatabase.IsValidFolder(Root + folder)) AssetDatabase.CreateFolder("Assets/_Game", folder);
            ConfigureLayers();
            if (File.Exists(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
            else
                CreateRange();

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            // Opening the range must leave the full game's MainMenu at index zero.
            if (!scenes.Exists(s => s.path == ScenePath))
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Desert is ready. Press Play, focus the Game view and hold Left Shift.");
        }

        private static void ConfigureLayers()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var slots = tags.FindProperty("layers");
            var ids = new List<int>();
            foreach (string layer in Layers)
            {
                int id = LayerMask.NameToLayer(layer);
                if (id == -1)
                {
                    for (int i = 8; i < slots.arraySize; i++)
                    {
                        if (slots.GetArrayElementAtIndex(i).stringValue != "") continue;
                        slots.GetArrayElementAtIndex(i).stringValue = layer;
                        id = i;
                        break;
                    }
                }
                if (id == -1) throw new System.InvalidOperationException("A free user layer is needed for " + layer);
                ids.Add(id);
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
            Object physics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0];
            // Aircraft meet everything; projectiles hit terrain. Triggers detect aircraft only.
            for (int a = 0; a < Layers.Length; a++)
            {
                for (int b = a; b < Layers.Length; b++)
                {
                    bool allow = a < 2 || b < 2 || (a == 2 && b == 3) || (a == 3 && b == 2);
                    Physics.IgnoreLayerCollision(ids[a], ids[b], !allow);
                }
            }
            EditorUtility.SetDirty(physics);
        }

        private static void CreateRange()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sand = Paint("Sand", "#BD9166");
            var asphalt = Paint("Asphalt", "#39444C");
            var white = Paint("Chalk", "#E6E1CD");
            var orange = Paint("Signal", "#FFAD4A");
            var metal = Paint("Airframe", "#899EA4");
            var glass = Paint("Canopy", "#254450");
            var rubber = Paint("Rubber", "#232629");
            BuildRunway(sand, asphalt, white, orange);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab = BuildJet(metal, glass, orange, rubber);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.position = new Vector3(0f, 1.40f, -1120f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            var session = new GameObject("Flight session").AddComponent<GameManager>();
            session.player = player.GetComponent<FlightController>();

            // A fixed camera mount keeps the cube visible from parking to touchdown.
            var camera = new GameObject("Test camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0, 3.6f, -15);
            camera.transform.localRotation = Quaternion.Euler(8, 0, 0);
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.25f;
            camera.farClipPlane = 16000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.73f, 0.80f);
            camera.gameObject.AddComponent<AudioListener>();

            var sun = new GameObject("Desert sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40, -35, 0);
            sun.color = new Color(1f, 0.91f, 0.79f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.70f, 0.77f, 0.83f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.49f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.39f, 0.33f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00012f;
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            Selection.activeGameObject = player;
        }

        private static void BuildRunway(Material sand, Material asphalt, Material white, Material orange)
        {
            var range = new GameObject("Flight range").transform;
            // One continuous collider gives the wheels a smooth surface across all painted pieces.
            var floor = Block("Range surface", range, new Vector3(0, -1, 0),
                new Vector3(36000, 2, 36000), sand);
            floor.layer = LayerMask.NameToLayer("Terrain");
            floor.AddComponent<BoxCollider>();
            Block("Runway 36 / 18", range, new Vector3(0, 0.015f, 0), new Vector3(60, 0.03f, 2600), asphalt);
            for (int z = -1200; z <= 1200; z += 100)
                Block("Centreline", range, new Vector3(0, 0.07f, z), new Vector3(1.4f, 0.05f, 38), white);
            foreach (int side in new[] { -1, 1 })
            {
                Block("Edge line", range, new Vector3(28 * side, 0.07f, 0), new Vector3(0.6f, 0.05f, 2580), white);
                for (int z = -1250; z <= 1250; z += 500)
                    Block("Edge marker", range, new Vector3(side * 34, 1, z), new Vector3(1, 2, 1), orange);
                foreach (int end in new[] { -1, 1 })
                    for (int i = 1; i <= 4; i++)
                        Block("Threshold stripe", range, new Vector3(side * i * 5, 0.07f, end * 1250),
                            new Vector3(2, 0.05f, 48), white);
            }
            // One tall reference at the north end and two at the south make circuits easy to read.
            Block("North marker", range, new Vector3(100, 11, 1260), new Vector3(5, 22, 5), orange);
            Block("South marker L", range, new Vector3(-94, 7, -1260), new Vector3(5, 14, 5), orange);
            Block("South marker R", range, new Vector3(-106, 7, -1260), new Vector3(5, 14, 5), orange);
        }

        private static GameObject BuildJet(Material metal, Material glass, Material orange, Material rubber)
        {
            const string dataPath = Root + "Data/Kestrel.asset";
            var jet = AssetDatabase.LoadAssetAtPath<JetData>(dataPath);
            if (!jet)
            {
                jet = ScriptableObject.CreateInstance<JetData>();
                AssetDatabase.CreateAsset(jet, dataPath);
            }
            var root = new GameObject("Kestrel");
            root.layer = LayerMask.NameToLayer("Player");
            var body = root.AddComponent<Rigidbody>();
            body.mass = jet.mass;
            body.linearDamping = body.angularDamping = 0f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var fuselage = Block("Fuselage", root.transform, Vector3.zero, new Vector3(1.5f, 0.85f, 7.8f), metal);
            fuselage.AddComponent<BoxCollider>();
            var wing = Block("Main wing", root.transform, new Vector3(0, 0, -0.2f), new Vector3(8.8f, 0.18f, 1.8f), metal);
            wing.AddComponent<BoxCollider>();
            Block("Canopy", root.transform, new Vector3(0, 0.52f, 1.15f), new Vector3(1.05f, 0.50f, 2.4f), glass);
            Block("Tailplane", root.transform, new Vector3(0, 0.18f, -3.1f), new Vector3(3.6f, 0.14f, 0.9f), metal);
            Block("Fin", root.transform, new Vector3(0, 0.78f, -3.05f), new Vector3(0.18f, 1.3f, 1.0f), orange);
            Block("Nose band", root.transform, new Vector3(0, 0, 3.22f), new Vector3(1.52f, 0.88f, 0.27f), orange);
            var gear = root.AddComponent<LandingGear>();
            gear.ground = LayerMask.GetMask("Terrain");
            var positions = new[] { new Vector3(0,-0.24f,2.65f), new Vector3(-1.50f,-0.24f,-0.75f),
                new Vector3(1.50f,-0.24f,-0.75f) };
            gear.wheels = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var mount = new GameObject(new[] { "Nose gear", "Left main gear", "Right main gear" }[i]).transform;
                mount.SetParent(root.transform, false);
                mount.localPosition = positions[i];
                mount.gameObject.layer = root.layer;
                gear.wheels[i] = Block("Wheel", mount, new Vector3(0,-0.98f,0), new Vector3(0.28f,0.44f,0.54f), rubber).transform;
            }
            var hinge = new GameObject("Air brake hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.gameObject.layer = root.layer;
            hinge.localPosition = new Vector3(0, 0.47f, -0.25f);
            Block("Air brake panel", hinge, new Vector3(0, 0, -0.62f), new Vector3(1.3f, 0.07f, 1.24f), orange);
            var controller = root.AddComponent<FlightController>();
            controller.jet = jet;
            controller.brakeHinge = hinge;
            var input = root.AddComponent<PlayerInputReader>();
            input.bindings = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Data/Flight.inputactions");
            var speaker = root.AddComponent<AudioSource>();
            speaker.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Stall.wav");
            speaker.playOnAwake = false;
            speaker.loop = true;
            speaker.spatialBlend = 0f;
            speaker.volume = 0.25f;
            if (!input.bindings || !speaker.clip) throw new IOException("Import the complete _Game folder including Data and Audio.");
            var readout = root.AddComponent<FlightReadout>();
            readout.gearMotor = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/GearMotor.wav");
            if (!readout.gearMotor) throw new IOException("GearMotor.wav is missing.");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (!prefab) throw new IOException("Could not save " + PrefabPath);
            Object.DestroyImmediate(root);
            jet.prefab = prefab;
            EditorUtility.SetDirty(jet);
            return prefab;
        }

        private static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material Paint(string name, string html)
        {
            string path = Root + "Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            ColorUtility.TryParseHtmlString(html, out Color colour);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", 0.22f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
