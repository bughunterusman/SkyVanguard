using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SkyVanguard.Editor
{
    public static class SkyVanguardSetup
    {
        private const string Root = "Assets/_Game/";
        private const string ScenesRoot = Root + "Scenes/";
        private const string PrefabsRoot = Root + "Prefabs/";
        private const string JetsResourceRoot = Root + "Resources/Jets/";
        private const string MatsResourceRoot = Root + "Resources/Materials/";
        private static readonly string[] Layers = { "Player", "Enemy", "Terrain", "Projectile", "Trigger" };

        [MenuItem("Sky Vanguard/Build Complete Project Assets & Scenes")]
        private static void ConfirmRegeneration()
        {
            if (!EditorUtility.DisplayDialog("Recreate Sky Vanguard assets?",
                "This overwrites the five scenes, generated prefabs, materials and aircraft data. " +
                "Back up your edits first. To keep them, use Build Windows Executable instead.",
                "Recreate project assets", "Cancel")) return;
            BuildAllAssetsAndScenes();
        }

        public static void BuildAllAssetsAndScenes()
        {
            if (GraphicsSettings.currentRenderPipeline == null || Shader.Find("Universal Render Pipeline/Lit") == null)
                throw new System.InvalidOperationException("Open the project with URP active.");

            EnsureFolders();
            ConfigureLayersAndPlayerSettings();
            CreateShaderTemplateMaterials();

            Material sand = Paint("Sand", "#BD9166");
            Material asphalt = Paint("Asphalt", "#39444C");
            Material white = Paint("Chalk", "#E6E1CD");
            Material orange = Paint("Signal", "#FFAD4A");
            Material metal = Paint("Airframe", "#899EA4");
            Material glass = Paint("Canopy", "#254450");
            Material rubber = Paint("Rubber", "#232629");
            Material stone = Paint("Stone", "#6A5B4E");

            GameObject explosionPrefab = CreateExplosionPrefab();
            GameObject tracerPrefab = CreateCannonTracerPrefab();
            GameObject missilePrefab = CreateMissilePrefab();
            GameObject checkpointPrefab = CreateCheckpointPrefab();
            GameObject enemyJetPrefab = CreateEnemyJetPrefab(explosionPrefab);
            GameObject radarSitePrefab = CreateRadarSitePrefab(explosionPrefab);

            GameObject kestrelPrefab = UpgradePlayerPrefab(metal, glass, orange, rubber, tracerPrefab, missilePrefab, explosionPrefab);
            CreateAllJetAssets(kestrelPrefab);

            BuildMenuScene();
            BuildGameplayScene("Desert", sand, stone, asphalt, white, orange, metal, kestrelPrefab,
                checkpointPrefab, enemyJetPrefab, radarSitePrefab, tracerPrefab, missilePrefab, explosionPrefab);
            BuildGameplayScene("Canyon", sand, stone, asphalt, white, orange, metal, kestrelPrefab,
                checkpointPrefab, enemyJetPrefab, radarSitePrefab, tracerPrefab, missilePrefab, explosionPrefab);
            BuildGameplayScene("HighAltitude", sand, stone, asphalt, white, orange, metal, kestrelPrefab,
                checkpointPrefab, enemyJetPrefab, radarSitePrefab, tracerPrefab, missilePrefab, explosionPrefab);
            BuildResultsScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesRoot + "MainMenu.unity", true),
                new EditorBuildSettingsScene(ScenesRoot + "Desert.unity", true),
                new EditorBuildSettingsScene(ScenesRoot + "Canyon.unity", true),
                new EditorBuildSettingsScene(ScenesRoot + "HighAltitude.unity", true),
                new EditorBuildSettingsScene(ScenesRoot + "Results.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Sky Vanguard complete project assets and 5 scenes built successfully.");
        }

        [MenuItem("Sky Vanguard/Build Windows Executable")]
        public static void BuildWindowsPlayer()
        {
            // Build the edited assets on disk. Regeneration is a separate, explicit action.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.SaveAssets();
            string outDir = Path.GetFullPath("Builds/Windows");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "Sky Vanguard.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    ScenesRoot + "MainMenu.unity",
                    ScenesRoot + "Desert.unity",
                    ScenesRoot + "Canyon.unity",
                    ScenesRoot + "HighAltitude.unity",
                    ScenesRoot + "Results.unity"
                },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows build failed: " + report.summary.result);

            Debug.Log($"Windows build succeeded at {exePath} ({report.summary.totalSize / (1024f * 1024f):0.1f} MB)");
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { "Scenes", "Materials", "Prefabs", "Resources" })
                if (!AssetDatabase.IsValidFolder(Root + folder))
                    AssetDatabase.CreateFolder("Assets/_Game", folder);
            if (!AssetDatabase.IsValidFolder(JetsResourceRoot.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Resources", "Jets");
            if (!AssetDatabase.IsValidFolder(MatsResourceRoot.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Resources", "Materials");
        }

        private static void CreateShaderTemplateMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            SaveTemplateMat("LitTemplate.mat", lit, new Color(0.7f, 0.7f, 0.7f), Color.black, false);
            SaveTemplateMat("EmissiveTemplate.mat", lit, Color.white, Color.white, false);
            SaveTemplateMat("HudGlass.mat", lit, new Color(0.22f, 0.78f, 0.48f, 0.16f), new Color(0.10f, 0.42f, 0.24f), true);
        }

        private static void SaveTemplateMat(string fileName, Shader shader, Color baseCol, Color emission, bool transparent)
        {
            string path = MatsResourceRoot + fileName;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", baseCol);
            if (emission != Color.black && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            if (transparent && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(mat);
        }

        private static void ConfigureLayersAndPlayerSettings()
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
                if (id == -1) throw new System.InvalidOperationException("No free layer for " + layer);
                ids.Add(id);
            }
            tags.ApplyModifiedPropertiesWithoutUndo();

            Object physics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0];
            for (int a = 0; a < Layers.Length; a++)
            {
                for (int b = a; b < Layers.Length; b++)
                {
                    bool allow = a < 2 || b < 2 || (a == 2 && b == 3) || (a == 3 && b == 2);
                    Physics.IgnoreLayerCollision(ids[a], ids[b], !allow);
                }
            }
            EditorUtility.SetDirty(physics);

            PlayerSettings.companyName = "Sky Vanguard";
            PlayerSettings.productName = "Sky Vanguard";
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
        }

        private static void CreateAllJetAssets(GameObject playerPrefab)
        {
            // Keep existing Kestrel.asset synced
            var kestrelBase = AssetDatabase.LoadAssetAtPath<JetData>(Root + "Data/Kestrel.asset");
            if (kestrelBase != null)
            {
                ConfigureJetData(kestrelBase, "f16c", "Kestrel F-16C", "LIGHT MULTI-ROLE FIGHTER",
                    "Nimble single-engine multi-role fighter with razor-sharp roll response and balanced thrust.",
                    playerPrefab, false, false, false, new Color(0.56f, 0.63f, 0.67f), new Color(1f, 0.67f, 0.28f),
                    7, 7, 8, 8, 6, 100f, 9000f, 80000f, 125000f, 400f, 60f, 180f, 480, 6);
                EditorUtility.SetDirty(kestrelBase);
            }

            CreateOrUpdateResourceJet("Jet_01_F16C.asset", "f16c", "Kestrel F-16C", "LIGHT MULTI-ROLE FIGHTER",
                "Nimble single-engine multi-role fighter with razor-sharp roll response and balanced thrust.",
                playerPrefab, false, false, false, new Color(0.56f, 0.63f, 0.67f), new Color(1f, 0.67f, 0.28f),
                7, 7, 8, 8, 6, 100f, 9000f, 80000f, 125000f, 400f, 60f, 180f, 480, 6);

            CreateOrUpdateResourceJet("Jet_02_F35C.asset", "f35c", "Phantom F-35C", "STEALTH STRIKE FIGHTER",
                "Heavy-armoured stealth strike platform with canted twin tails and expanded internal missile bay.",
                playerPrefab, false, true, true, new Color(0.32f, 0.36f, 0.40f), new Color(0.42f, 0.78f, 0.96f),
                8, 8, 7, 7, 9, 130f, 10500f, 94000f, 148000f, 420f, 58f, 165f, 520, 8);

            CreateOrUpdateResourceJet("Jet_03_FA18E.asset", "fa18e", "Hornet F/A-18E", "CARRIER TWIN-JET MULTI-ROLE",
                "Twin-engine strike fighter featuring forward LEX strakes for tight sustained low-speed turning.",
                playerPrefab, true, true, true, new Color(0.48f, 0.52f, 0.56f), new Color(0.95f, 0.72f, 0.34f),
                7, 8, 9, 8, 8, 120f, 9800f, 92000f, 142000f, 405f, 68f, 185f, 560, 8);

            CreateOrUpdateResourceJet("Jet_04_F14D.asset", "f14d", "Tomcat F-14D", "LONG-RANGE FLEET INTERCEPTOR",
                "High-speed twin-afterburner interceptor built to outrun missiles and dominate upper altitude.",
                playerPrefab, true, true, false, new Color(0.54f, 0.56f, 0.59f), new Color(0.92f, 0.32f, 0.24f),
                10, 9, 7, 7, 8, 125f, 11500f, 112000f, 178000f, 465f, 56f, 155f, 600, 8);

            CreateOrUpdateResourceJet("Jet_05_MiG29.asset", "mig29", "Fulcrum MiG-29", "AIR SUPERIORITY FIGHTER",
                "Twin-tail dogfighter tuned for snap pitch authority, rapid climb, and aggressive roll rates.",
                playerPrefab, true, true, true, new Color(0.42f, 0.48f, 0.46f), new Color(0.94f, 0.52f, 0.20f),
                8, 9, 9, 9, 7, 110f, 9200f, 96000f, 154000f, 435f, 70f, 200f, 480, 6);

            CreateOrUpdateResourceJet("Jet_06_Su57.asset", "su57", "Felon Su-57", "5TH-GEN SUPERMANEUVERABLE",
                "Flagship twin-engine stealth air-dominance fighter with unmatched thrust, speed, and ordnance.",
                playerPrefab, true, true, true, new Color(0.26f, 0.31f, 0.36f), new Color(0.95f, 0.72f, 0.34f),
                10, 10, 10, 9, 9, 140f, 10200f, 118000f, 188000f, 475f, 74f, 205f, 650, 10);
        }

        private static void CreateOrUpdateResourceJet(string fileName, string id, string displayName, string role, string desc,
            GameObject prefab, bool twinExhaust, bool twinTails, bool forwardStrake, Color hull, Color accent,
            int spd, int acc, int turn, int roll, int arm, float hp, float mass, float dryThrust, float abThrust, float maxSpd,
            float pitchRate, float rollRate, int cannon, int missiles)
        {
            string path = JetsResourceRoot + fileName;
            var jet = AssetDatabase.LoadAssetAtPath<JetData>(path);
            if (jet == null)
            {
                jet = ScriptableObject.CreateInstance<JetData>();
                AssetDatabase.CreateAsset(jet, path);
            }
            ConfigureJetData(jet, id, displayName, role, desc, prefab, twinExhaust, twinTails, forwardStrake, hull, accent,
                spd, acc, turn, roll, arm, hp, mass, dryThrust, abThrust, maxSpd, pitchRate, rollRate, cannon, missiles);
            EditorUtility.SetDirty(jet);
        }

        private static void ConfigureJetData(JetData jet, string id, string displayName, string role, string desc,
            GameObject prefab, bool twinExhaust, bool twinTails, bool forwardStrake, Color hull, Color accent,
            int spd, int acc, int turn, int roll, int arm, float hp, float mass, float dryThrust, float abThrust, float maxSpd,
            float pitchRate, float rollRate, int cannon, int missiles)
        {
            jet.jetId = id;
            jet.displayName = displayName;
            jet.roleTag = role;
            jet.description = desc;
            jet.prefab = prefab;
            jet.twinExhaust = twinExhaust;
            jet.cantedTwinTails = twinTails;
            jet.sweptForwardStrake = forwardStrake;
            jet.hullTint = hull;
            jet.accentTint = accent;
            jet.speedStat = spd;
            jet.accelerationStat = acc;
            jet.turnStat = turn;
            jet.rollStat = roll;
            jet.armourStat = arm;
            jet.unlockMission = 0;
            jet.maxHealth = hp;
            jet.cannonAmmo = cannon;
            jet.missileCount = missiles;
            jet.mass = mass;
            jet.maxThrust = dryThrust;
            jet.afterburnerThrust = abThrust;
            jet.maxSpeed = maxSpd;
            jet.pitchRate = pitchRate;
            jet.rollRate = rollRate;
        }

        private static GameObject UpgradePlayerPrefab(Material metal, Material glass, Material orange, Material rubber,
            GameObject tracerPrefab, GameObject missilePrefab, GameObject explosionPrefab)
        {
            string path = PrefabsRoot + "Kestrel.prefab";
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null)
                throw new IOException("Expected Kestrel.prefab at " + path);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(root);
            var fc = instance.GetComponent<FlightController>();
            if (fc.jet == null) fc.jet = AssetDatabase.LoadAssetAtPath<JetData>(Root + "Data/Kestrel.asset");

            var weapons = instance.GetComponent<WeaponSystem>() ?? instance.AddComponent<WeaponSystem>();
            weapons.cannonTracerPrefab = tracerPrefab;
            weapons.missilePrefab = missilePrefab;
            weapons.explosionPrefab = explosionPrefab;

            if (instance.GetComponent<ChaseCameraRig>() == null)
                instance.AddComponent<ChaseCameraRig>();

            var audio = instance.GetComponent<JetAudioController>() ?? instance.AddComponent<JetAudioController>();
            audio.engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/JetEngine.wav");
            audio.afterburnerClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Afterburner.wav");
            audio.cannonClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Cannon.wav");
            audio.missileClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/MissileLaunch.wav");
            audio.lockClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/LockTone.wav");
            audio.checkpointClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Checkpoint.wav");
            audio.hitConfirmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/HitConfirm.wav");
            audio.explosionClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Explosion.wav");

            var input = instance.GetComponent<PlayerInputReader>();
            if (input != null && input.bindings == null)
                input.bindings = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Data/Flight.inputactions");

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return saved;
        }

        private static GameObject CreateExplosionPrefab()
        {
            string path = PrefabsRoot + "ExplosionVFX.prefab";
            var go = new GameObject("ExplosionVFX");
            go.AddComponent<ExplosionVfx>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateCannonTracerPrefab()
        {
            string path = PrefabsRoot + "CannonTracer.prefab";
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "CannonTracer";
            go.layer = LayerMask.NameToLayer("Projectile");
            go.transform.localScale = new Vector3(0.24f, 0.24f, 4.5f);
            Material mat = GetOrCreateEmissiveAsset("TracerAmber", new Color(1f, 0.85f, 0.35f), new Color(3.2f, 2.0f, 0.4f));
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<CannonTracer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateMissilePrefab()
        {
            string path = PrefabsRoot + "Missile.prefab";
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Missile";
            go.layer = LayerMask.NameToLayer("Projectile");
            go.transform.localScale = new Vector3(0.32f, 0.32f, 1.9f);
            go.GetComponent<Renderer>().sharedMaterial = Paint("MissileShell", "#EAEAEA");
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 1.4f;
            trail.startWidth = 0.48f;
            trail.endWidth = 0.06f;
            trail.sharedMaterial = GetOrCreateEmissiveAsset("MissileTrailMat", new Color(1f, 0.72f, 0.35f), new Color(2.5f, 1.1f, 0.3f));
            go.AddComponent<MissileProjectile>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateCheckpointPrefab()
        {
            string path = PrefabsRoot + "CheckpointRing.prefab";
            var go = new GameObject("CheckpointRing");
            go.layer = LayerMask.NameToLayer("Trigger");
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 125f;
            go.AddComponent<LineRenderer>();
            go.AddComponent<CheckpointGate>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateEnemyJetPrefab(GameObject explosionPrefab)
        {
            string path = PrefabsRoot + "EnemyJet.prefab";
            var go = new GameObject("EnemyJet");
            go.layer = LayerMask.NameToLayer("Enemy");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(11f, 3.2f, 10f);
            var dmg = go.AddComponent<Damageable>();
            dmg.maxHealth = 100f;
            dmg.scoreValue = 450;
            dmg.isAirTarget = true;
            dmg.explosionPrefab = explosionPrefab;
            dmg.explosionScale = 1.35f;
            go.AddComponent<TargetMarker>();
            go.AddComponent<EnemyJetAI>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateRadarSitePrefab(GameObject explosionPrefab)
        {
            string path = PrefabsRoot + "RadarSite.prefab";
            var go = new GameObject("RadarSite");
            go.layer = LayerMask.NameToLayer("Enemy");
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 12f, 0f);
            col.size = new Vector3(26f, 28f, 26f);
            var dmg = go.AddComponent<Damageable>();
            dmg.maxHealth = 100f;
            dmg.scoreValue = 500;
            dmg.isAirTarget = false;
            dmg.explosionPrefab = explosionPrefab;
            dmg.explosionScale = 1.6f;
            var marker = go.AddComponent<TargetMarker>();
            marker.isAirTarget = false;
            marker.displayName = "SAM RADAR";
            go.AddComponent<RadarSite>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var menu = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            menu.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/UiClick.wav");
            EditorSceneManager.SaveScene(scene, ScenesRoot + "MainMenu.unity");
        }

        private static void BuildResultsScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var res = new GameObject("ResultsController").AddComponent<ResultsController>();
            res.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/UiClick.wav");
            EditorSceneManager.SaveScene(scene, ScenesRoot + "Results.unity");
        }

        private static void BuildGameplayScene(string sceneName, Material sand, Material stone, Material asphalt, Material white, Material orange, Material metal,
            GameObject kestrelPrefab, GameObject checkpointPrefab, GameObject enemyJetPrefab, GameObject radarSitePrefab,
            GameObject tracerPrefab, GameObject missilePrefab, GameObject explosionPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ground / Runway collider strip for Desert & Canyon (HighAltitude also has floor collider inside TerrainReliefBuilder)
            if (sceneName != "HighAltitude")
                BuildRunway(sand, asphalt, white, orange, sceneName == "Canyon");

            var player = (GameObject)PrefabUtility.InstantiatePrefab(kestrelPrefab);
            player.transform.position = new Vector3(0f, 1.40f, -1120f);

            var session = new GameObject("Flight session").AddComponent<GameManager>();
            session.player = player.GetComponent<FlightController>();

            var missionCtrl = new GameObject("Mission controller").AddComponent<MissionController>();
            missionCtrl.sandMat = sand;
            missionCtrl.stoneMat = stone;
            missionCtrl.airframeMat = metal;
            missionCtrl.accentMat = orange;
            missionCtrl.checkpointPrefab = checkpointPrefab;
            missionCtrl.enemyJetPrefab = enemyJetPrefab;
            missionCtrl.radarSitePrefab = radarSitePrefab;
            missionCtrl.cannonTracerPrefab = tracerPrefab;
            missionCtrl.missilePrefab = missilePrefab;
            missionCtrl.explosionPrefab = explosionPrefab;
            missionCtrl.engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/JetEngine.wav");
            missionCtrl.afterburnerClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Afterburner.wav");
            missionCtrl.cannonClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Cannon.wav");
            missionCtrl.missileClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/MissileLaunch.wav");
            missionCtrl.lockClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/LockTone.wav");
            missionCtrl.checkpointClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Checkpoint.wav");
            missionCtrl.hitConfirmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/HitConfirm.wav");
            missionCtrl.explosionClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Explosion.wav");

            var camera = new GameObject("Main camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0f, 3.45f, -14.2f);
            camera.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.25f;
            camera.farClipPlane = 24000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.73f, 0.80f);
            camera.gameObject.AddComponent<AudioListener>();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            sun.color = new Color(1f, 0.91f, 0.79f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            EditorSceneManager.SaveScene(scene, ScenesRoot + sceneName + ".unity");
        }

        private static void BuildRunway(Material sand, Material asphalt, Material white, Material orange, bool canyonStrip)
        {
            var range = new GameObject("Flight range").transform;
            var floor = Block("Range surface", range, new Vector3(0f, -1f, 0f), new Vector3(36000f, 2f, 36000f), sand);
            floor.layer = LayerMask.NameToLayer("Terrain");
            floor.AddComponent<BoxCollider>();

            float zOffset = canyonStrip ? -2200f : 0f;
            Block("Runway 36 / 18", range, new Vector3(0f, 0.015f, zOffset), new Vector3(60f, 0.03f, 2600f), asphalt);
            for (int z = -1200; z <= 1200; z += 100)
                Block("Centreline", range, new Vector3(0f, 0.07f, z + zOffset), new Vector3(1.4f, 0.05f, 38f), white);
            foreach (int side in new[] { -1, 1 })
            {
                Block("Edge line", range, new Vector3(28f * side, 0.07f, zOffset), new Vector3(0.6f, 0.05f, 2580f), white);
                for (int z = -1250; z <= 1250; z += 500)
                    Block("Edge marker", range, new Vector3(side * 34f, 1f, z + zOffset), new Vector3(1f, 2f, 1f), orange);
                foreach (int end in new[] { -1, 1 })
                    for (int i = 1; i <= 4; i++)
                        Block("Threshold stripe", range, new Vector3(side * i * 5f, 0.07f, end * 1250f + zOffset),
                            new Vector3(2f, 0.05f, 48f), white);
            }
            Block("North marker", range, new Vector3(100f, 11f, 1260f + zOffset), new Vector3(5f, 22f, 5f), orange);
            Block("South marker L", range, new Vector3(-94f, 7f, -1260f + zOffset), new Vector3(5f, 14f, 5f), orange);
            Block("South marker R", range, new Vector3(-106f, 7f, -1260f + zOffset), new Vector3(5f, 14f, 5f), orange);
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

        private static Material GetOrCreateEmissiveAsset(string name, Color baseCol, Color emission)
        {
            string path = Root + "Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = JetVisualBuilder.MakeEmissiveMat(name, baseCol, emission);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
