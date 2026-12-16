using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public sealed class MissionController : MonoBehaviour
    {
        public Material sandMat;
        public Material stoneMat;
        public Material airframeMat;
        public Material accentMat;

        public GameObject checkpointPrefab;
        public GameObject enemyJetPrefab;
        public GameObject radarSitePrefab;
        public GameObject cannonTracerPrefab;
        public GameObject missilePrefab;
        public GameObject explosionPrefab;

        public AudioClip engineClip;
        public AudioClip afterburnerClip;
        public AudioClip cannonClip;
        public AudioClip missileClip;
        public AudioClip lockClip;
        public AudioClip checkpointClip;
        public AudioClip hitConfirmClip;
        public AudioClip explosionClip;

        public static MissionController Current { get; private set; }

        public string ActiveTitle { get; private set; }
        public string ActiveSubtitle { get; private set; }
        public bool IsFreeFlight { get; private set; }
        public float TimeRemaining { get; private set; }
        public float TimeLimit { get; private set; }
        public int CheckpointsPassed { get; private set; }
        public int CheckpointsTotal { get; private set; }
        public int AirEnemiesDestroyed { get; private set; }
        public int AirEnemiesTotal { get; private set; }
        public int RadarsDestroyed { get; private set; }
        public int RadarsTotal { get; private set; }
        public CheckpointGate ActiveGate { get; private set; }
        public string RadioSpeaker { get; private set; }
        public string RadioLine { get; private set; }

        public Material HostileTracer { get; private set; }
        private float radioExpireTime;
        private readonly List<CheckpointGate> gates = new List<CheckpointGate>();
        private FlightController player;
        private JetAudioController audioCtrl;
        private MissionDefinition mission;
        private bool finishing;
        private float finishDelayTimer;
        private bool pendingWon;
        private string pendingReason;

        private void Awake()
        {
            Current = this;
            HostileTracer = JetVisualBuilder.MakeEmissiveMat("Hostile streak", new Color(1f, 0.12f, 0.04f), new Color(4f, 0.12f, 0.025f));
            HostileTracer.SetInt("_Cull", 0);
        }

        private void Start()
        {
            var gm = GameManager.Current;
            if (gm == null || gm.player == null) return;
            player = gm.player;

            string sceneName = gameObject.scene.name;
            IsFreeFlight = GameSessionData.IsFreeFlight;
            mission = GameSessionData.ActiveMission;

            // Ensure scene matches free flight if launched directly in Editor
            if (!IsFreeFlight && mission.sceneName != sceneName)
            {
                // Pick first mission matching this scene if tested standalone in Editor
                bool matched = false;
                for (int i = 0; i < GameSessionData.CampaignMissions.Length; i++)
                {
                    if (GameSessionData.CampaignMissions[i].sceneName == sceneName)
                    {
                        mission = GameSessionData.CampaignMissions[i];
                        GameSessionData.SelectedMissionIndex = i;
                        matched = true;
                        break;
                    }
                }
                if (!matched) IsFreeFlight = true;
            }

            SetupSelectedJet();
            SetupEnvironment(sceneName, GameSessionData.ActiveTimeOfDay);
            SetupPlayerSpawn(sceneName);
            SetupMissionObjectives(sceneName);

            gm.StateChanged += OnGameStateChanged;
        }

        private void OnDestroy()
        {
            if (HostileTracer != null) Destroy(HostileTracer);
            if (Current == this) Current = null;
            if (GameManager.Current != null) GameManager.Current.StateChanged -= OnGameStateChanged;
        }

        private void SetupSelectedJet()
        {
            JetData selected = GameSessionData.GetSelectedJet();
            if (selected != null)
                player.ApplyJetConfig(selected);

            // Hide Phase 1 primitive block meshes and install the sleek sculpted jet visual
            foreach (string partName in new[] { "Fuselage", "Main wing", "Canopy", "Tailplane", "Fin", "Nose band", "Air brake hinge" })
            {
                Transform part = player.transform.Find(partName);
                if (part != null)
                {
                    foreach (Renderer r in part.GetComponentsInChildren<Renderer>())
                        r.enabled = false;
                }
            }

            var visualBuild = JetVisualBuilder.BuildPlayerJet(player.transform, selected ?? player.jet, true);
            var visuals = player.gameObject.GetComponent<JetVisuals>() ?? player.gameObject.AddComponent<JetVisuals>();
            visuals.Bind(player, visualBuild.AfterburnerCones, visualBuild.WingtipTrails, visualBuild.FlameMaterial);

            audioCtrl = player.gameObject.GetComponent<JetAudioController>() ?? player.gameObject.AddComponent<JetAudioController>();
            audioCtrl.engineClip = engineClip;
            audioCtrl.afterburnerClip = afterburnerClip;
            audioCtrl.cannonClip = cannonClip;
            audioCtrl.missileClip = missileClip;
            audioCtrl.lockClip = lockClip;
            audioCtrl.checkpointClip = checkpointClip;
            audioCtrl.hitConfirmClip = hitConfirmClip;
            audioCtrl.explosionClip = explosionClip;

            var weapons = player.gameObject.GetComponent<WeaponSystem>() ?? player.gameObject.AddComponent<WeaponSystem>();
            weapons.cannonTracerPrefab = cannonTracerPrefab;
            weapons.missilePrefab = missilePrefab;
            weapons.explosionPrefab = explosionPrefab;

            var camRig = player.gameObject.GetComponent<ChaseCameraRig>() ?? player.gameObject.AddComponent<ChaseCameraRig>();
            camRig.Initialize(Camera.main, player, weapons, visualBuild.Root);
        }

        private void SetupEnvironment(string sceneName, TimeOfDayMode tod)
        {
            TerrainReliefBuilder.CreateEnvironment(transform, sceneName, airframeMat, stoneMat, accentMat);
            ApplyLighting(sceneName, tod);
        }

        private void ApplyLighting(string sceneName, TimeOfDayMode tod)
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                var sunObj = GameObject.Find("Desert sun") ?? GameObject.Find("Sun");
                if (sunObj != null) sun = sunObj.GetComponent<Light>();
            }
            Camera cam = Camera.main;

            Color sky = new Color(0.55f, 0.73f, 0.80f);
            Color sunCol = new Color(1f, 0.91f, 0.79f);
            float sunIntensity = 1.55f;
            Vector3 sunAngles = new Vector3(40f, -35f, 0f);
            float fogDensity = 0.00010f;

            if (sceneName == "HighAltitude" && tod == TimeOfDayMode.Day)
            {
                sky = new Color(0.24f, 0.48f, 0.74f);
                sunCol = new Color(1f, 0.97f, 0.91f);
                sunIntensity = 1.75f;
                sunAngles = new Vector3(32f, -45f, 0f);
                fogDensity = 0.000045f;
            }
            else if (tod == TimeOfDayMode.Golden)
            {
                sky = new Color(0.73f, 0.61f, 0.49f);
                sunCol = new Color(1f, 0.78f, 0.50f);
                sunIntensity = 1.45f;
                sunAngles = new Vector3(20f, -55f, 0f);
                fogDensity = 0.00012f;
            }
            else if (tod == TimeOfDayMode.Sunset)
            {
                sky = new Color(0.58f, 0.36f, 0.32f);
                sunCol = new Color(1f, 0.54f, 0.28f);
                sunIntensity = 1.25f;
                sunAngles = new Vector3(11f, -68f, 0f);
                fogDensity = 0.00014f;
            }
            else if (tod == TimeOfDayMode.Night)
            {
                sky = new Color(0.03f, 0.05f, 0.10f);
                sunCol = new Color(0.42f, 0.56f, 0.82f);
                sunIntensity = 0.48f;
                sunAngles = new Vector3(35f, 120f, 0f);
                fogDensity = 0.00016f;
                RenderSettings.ambientSkyColor = new Color(0.10f, 0.14f, 0.22f);
                RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.14f);
                RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.07f);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            if (tod != TimeOfDayMode.Night)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(sky, Color.white, 0.35f);
                RenderSettings.ambientEquatorColor = sky * 0.72f;
                RenderSettings.ambientGroundColor = new Color(0.36f, 0.29f, 0.22f);
            }

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(sunAngles);
                sun.color = sunCol;
                sun.intensity = sunIntensity;
            }
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = sky;
            }
            RenderSettings.fog = true;
            RenderSettings.fogColor = sky;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fogDensity;
            if (cam != null) FlightAtmosphere.Create(cam, sun, tod, sceneName == "HighAltitude");
        }

        private void SetupPlayerSpawn(string sceneName)
        {
            bool airStart = GameSessionData.ActiveAirStart || sceneName == "HighAltitude";
            if (airStart)
            {
                Vector3 pos = sceneName switch
                {
                    "HighAltitude" => new Vector3(0f, 1550f, -1500f),
                    "Canyon" => new Vector3(0f, 360f, -2600f),
                    _ => new Vector3(0f, 520f, -1200f)
                };
                player.StartAirborne(pos, 168f);
                var camRig = player.GetComponent<ChaseCameraRig>();
                if (camRig != null && !IsFreeFlight && mission.number == 1)
                    camRig.SetCockpitMode(true);
            }
            else
            {
                float runwayZ = sceneName == "Canyon" ? -3300f : -1120f;
                player.transform.position = new Vector3(0f, 1.40f, runwayZ);
                player.transform.rotation = Quaternion.identity;
            }
        }

        private void SetupMissionObjectives(string sceneName)
        {
            if (IsFreeFlight)
            {
                string sector = sceneName == "HighAltitude" ? "HIGH ALTITUDE" : sceneName.ToUpperInvariant();
                ActiveTitle = (GameSessionData.FreeFlightCombat ? "LIVE COMBAT" : "PRACTICE") + "  ·  " + sector;
                ActiveSubtitle = "FREE FLIGHT";
                TimeLimit = 0f;
                TimeRemaining = 0f;

                SpawnRoute(sceneName, 3);
                SpawnAirEnemies(2, sceneName, GameSessionData.FreeFlightCombat);
                Speak("OVERLORD", GameSessionData.FreeFlightCombat
                    ? "Two bandits inbound. Turn hard on the red missile warning."
                    : "Practice airspace clear. Training drones will hold fire.");
                return;
            }

            ActiveTitle = $"MISSION {mission.number:00}  ·  {mission.title}";
            ActiveSubtitle = mission.subtitle;
            TimeLimit = mission.timeLimitSeconds;
            TimeRemaining = mission.timeLimitSeconds;

            SpawnRoute(sceneName, mission.checkpointCount);
            SpawnAirEnemies(mission.airEnemyCount, sceneName, true);
            SpawnRadarSites(mission.groundRadarCount, sceneName);

            string callout = mission.airStart
                ? $"Vanguard 01 airborne. {mission.briefing}"
                : $"Vanguard One-One, cleared for immediate scramble takeoff. Full afterburner, good hunting.";
            Speak("OVERLORD", callout, 6.5f);
        }

        private void SpawnRoute(string sceneName, int count)
        {
            CheckpointsTotal = count;
            CheckpointsPassed = 0;
            gates.Clear();
            if (count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = GetWaypointPosition(sceneName, i, count);
                Vector3 nextPos = i + 1 < count ? GetWaypointPosition(sceneName, i + 1, count) : pos + Vector3.forward * 500f;
                GameObject go = checkpointPrefab != null
                    ? Instantiate(checkpointPrefab, pos, Quaternion.identity, transform)
                    : new GameObject($"CheckpointGate_{i + 1}");
                if (checkpointPrefab == null)
                {
                    go.transform.SetParent(transform, false);
                    go.transform.position = pos;
                }
                Vector3 dir = (nextPos - pos).normalized;
                if (dir.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(dir);

                var gate = go.GetComponent<CheckpointGate>() ?? go.AddComponent<CheckpointGate>();
                gate.Configure(i, i == 0, player.transform);
                gate.Passed += OnGatePassed;
                gates.Add(gate);
            }
            ActiveGate = gates.Count > 0 ? gates[0] : null;
        }

        private Vector3 GetWaypointPosition(string sceneName, int index, int total)
        {
            float z = 900f + index * 1450f;
            if (sceneName == "Canyon")
            {
                float cz = -850f + index * 1200f;
                float cx = TerrainReliefBuilder.CanyonCenter(cz);
                return new Vector3(cx, 250f + (index % 2) * 55f, cz);
            }
            if (sceneName == "HighAltitude")
                return new Vector3((index % 2 == 0 ? 1 : -1) * 280f, 1520f + index * 90f, 400f + index * 1500f);

            float x = Mathf.Sin(index * 1.15f) * 240f;
            float y = 340f + index * 65f;
            return new Vector3(x, y, z);
        }

        private void SpawnAirEnemies(int count, string sceneName, bool aggressive)
        {
            AirEnemiesTotal = count;
            AirEnemiesDestroyed = 0;
            float baseAlt = sceneName == "HighAltitude" ? 1620f : (sceneName == "Canyon" ? 560f : 680f);

            for (int i = 0; i < count; i++)
            {
                float startZ = sceneName == "Canyon" ? -2600f : sceneName == "HighAltitude" ? -1500f : -1200f;
                float approach = GameSessionData.ActiveAirStart ? 2260f : 3700f;
                float flank = (i % 2 == 0 ? 1f : -1f) * (490f + i * 140f);
                Vector3 pos = new Vector3(flank, baseAlt + (i % 2) * 145f, startZ + approach + i * 780f);
                if (sceneName == "Canyon") pos.x = TerrainReliefBuilder.CanyonCenter(pos.z) + flank * 0.28f;

                GameObject go = enemyJetPrefab != null
                    ? Instantiate(enemyJetPrefab, pos, Quaternion.LookRotation(Vector3.back), transform)
                    : new GameObject($"Bandit_{i + 1}");

                if (enemyJetPrefab == null)
                {
                    go.transform.SetParent(transform, false);
                    go.transform.position = pos;
                    go.layer = LayerMask.NameToLayer("Enemy");
                    var col = go.AddComponent<BoxCollider>();
                    col.size = new Vector3(11f, 3.2f, 10f);
                }

                var dmg = go.GetComponent<Damageable>() ?? go.AddComponent<Damageable>();
                dmg.SetInitialHealth(!IsFreeFlight && mission.number >= 5 ? 150f : 100f);
                dmg.scoreValue = 450;
                dmg.isAirTarget = true;
                dmg.explosionPrefab = explosionPrefab;
                dmg.explosionScale = 1.35f;
                dmg.Destroyed += OnEnemyDestroyed;

                var marker = go.GetComponent<TargetMarker>() ?? go.AddComponent<TargetMarker>();
                marker.displayName = $"BANDIT 0{i + 1}";
                marker.isAirTarget = true;
                marker.scoreValue = dmg.scoreValue;

                var ai = go.GetComponent<EnemyJetAI>() ?? go.AddComponent<EnemyJetAI>();
                ai.patrolCenter = new Vector3(0f, baseAlt, 2800f);
                ai.Slot = i;
                ai.engageRange = 8500f;
                ai.minAltitude = sceneName == "HighAltitude" ? 1120f : 185f;
                ai.aggressive = aggressive;
                ai.cruiseSpeed = IsFreeFlight ? 155f : 138f + mission.number * 6f;
            }
        }

        private void SpawnRadarSites(int count, string sceneName)
        {
            RadarsTotal = count;
            RadarsDestroyed = 0;
            for (int i = 0; i < count; i++)
            {
                float z = sceneName == "Canyon" ? 600f + i * 1900f : 1950f + i * 1150f;
                float x = sceneName == "Canyon" ? TerrainReliefBuilder.CanyonCenter(z)
                    : 490f * Mathf.Sin(z * 0.00052f) + (i - 1) * 465f;
                Vector3 pos = new Vector3(x, 0f, z);

                GameObject go = radarSitePrefab != null
                    ? Instantiate(radarSitePrefab, pos, Quaternion.identity, transform)
                    : new GameObject($"RadarSite_{i + 1}");

                if (radarSitePrefab == null)
                {
                    go.transform.SetParent(transform, false);
                    go.transform.position = pos;
                    go.layer = LayerMask.NameToLayer("Enemy");
                    var box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 12f, 0f);
                    box.size = new Vector3(26f, 28f, 26f);
                }

                var dmg = go.GetComponent<Damageable>() ?? go.AddComponent<Damageable>();
                dmg.maxHealth = 100f;
                dmg.scoreValue = 500;
                dmg.isAirTarget = false;
                dmg.explosionPrefab = explosionPrefab;
                dmg.explosionScale = 1.6f;
                dmg.Destroyed += OnRadarDestroyed;

                var marker = go.GetComponent<TargetMarker>() ?? go.AddComponent<TargetMarker>();
                marker.displayName = $"SAM RADAR 0{i + 1}";
                marker.isAirTarget = false;
                marker.scoreValue = dmg.scoreValue;

                if (go.GetComponent<RadarSite>() == null)
                    go.AddComponent<RadarSite>();
            }
        }

        private void OnGatePassed(CheckpointGate gate)
        {
            CheckpointsPassed++;
            if (audioCtrl != null) audioCtrl.PlayCheckpoint();
            int nextIndex = gate.gateIndex + 1;
            if (nextIndex < gates.Count)
            {
                ActiveGate = gates[nextIndex];
                ActiveGate.SetActiveGate(true);
                Speak("VANGUARD 01", $"Waypoint {CheckpointsPassed} cleared. Proceeding to next mark.", 3.5f);
            }
            else
            {
                ActiveGate = null;
                Speak("OVERLORD", "All tactical waypoints cleared.", 3.5f);
            }
            CheckMissionCompletion();
        }

        private void OnEnemyDestroyed(Damageable target)
        {
            AirEnemiesDestroyed++;
            Speak("VANGUARD 01", $"Splash one bandit! ({AirEnemiesDestroyed}/{AirEnemiesTotal})", 3.5f);
            CheckMissionCompletion();
        }

        private void OnRadarDestroyed(Damageable target)
        {
            RadarsDestroyed++;
            Speak("OVERLORD", $"Direct hit on enemy radar installation! ({RadarsDestroyed}/{RadarsTotal})", 3.5f);
            CheckMissionCompletion();
        }

        // One shared attack beat keeps larger groups from firing simultaneously.
        private const float MissileInterval = 7.5f;
        private float missileClock;
        private int nextAttacker;
        public MissileProjectile IncomingMissile { get; private set; }

        private void FixedUpdate()
        {
            var game = GameManager.Current;
            if (game == null || game.State != GameState.Playing || player == null || player.IsFailed
                || (IsFreeFlight && !GameSessionData.FreeFlightCombat)) return;
            if (player.Gear.Grounded || player.transform.position.y < 30f)
            {
                missileClock = 0f;
                return;
            }
            missileClock += Time.fixedDeltaTime;
            if (missileClock + 0.0001f < MissileInterval) return;
            var targets = TargetMarker.ActiveTargets;
            for (int i = 0; i < targets.Count; i++)
            {
                int index = (nextAttacker + i) % targets.Count;
                var marker = targets[index];
                if (marker == null || !marker.IsTargetable || !marker.isAirTarget ||
                    !marker.TryGetComponent(out EnemyJetAI enemy) || !enemy.isActiveAndEnabled || !enemy.aggressive)
                    continue;
                IncomingMissile = MissileProjectile.SpawnHostile(missilePrefab, enemy.transform.position, player, HostileTracer);
                audioCtrl?.PlayMissile();
                nextAttacker = index + 1;
                missileClock = 0f;
                break;
            }
        }

        private void Update()
        {
            if (finishing)
            {
                finishDelayTimer -= Time.unscaledDeltaTime;
                if (finishDelayTimer <= 0f)
                {
                    DispatchToResults(pendingWon, pendingReason);
                }
                return;
            }

            if (GameManager.Current == null || GameManager.Current.State != GameState.Playing) return;

            if (!IsFreeFlight && TimeLimit > 0f)
            {
                TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
                if (TimeRemaining <= 0f)
                    GameManager.Current.Lose("Mission time limit reached");
            }

            if (Time.time > radioExpireTime)
                RadioLine = string.Empty;
        }

        private void CheckMissionCompletion()
        {
            if (IsFreeFlight || finishing) return;
            bool gatesDone = CheckpointsPassed >= CheckpointsTotal;
            bool airDone = AirEnemiesDestroyed >= AirEnemiesTotal;
            bool radarDone = RadarsDestroyed >= RadarsTotal;
            if (gatesDone && airDone && radarDone)
            {
                if (GameManager.Current != null)
                {
                    GameManager.Current.AddScore(mission.rewardPoints);
                    GameManager.Current.Win($"{mission.title} accomplished");
                }
            }
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state == GameState.Won)
            {
                Speak("OVERLORD", "All mission objectives complete. Great flying, Vanguard 01!", 4f);
                BeginFinishTransition(true, GameManager.Current.Message, 1.5f);
            }
            else if (state == GameState.Lost)
            {
                BeginFinishTransition(false, GameManager.Current.Message, player != null && player.IsFailed ? 2.3f : 1.25f);
            }
        }

        public void FinishFreeFlightToResults()
        {
            DispatchToResults(true, "Free flight debrief completed");
        }

        private void BeginFinishTransition(bool won, string reason, float delay)
        {
            if (finishing) return;
            finishing = true;
            pendingWon = won;
            pendingReason = reason;
            finishDelayTimer = delay;
        }

        private void DispatchToResults(bool won, string reason)
        {
            var gm = GameManager.Current;
            JetData jet = player != null ? player.jet : GameSessionData.GetSelectedJet();
            var res = new RunResults
            {
                IsMission = !IsFreeFlight,
                MissionNumber = IsFreeFlight ? 0 : mission.number,
                MissionId = IsFreeFlight ? "freeflight" : mission.id,
                MissionTitle = ActiveTitle,
                JetName = jet != null ? jet.displayName : "Kestrel",
                SceneName = gameObject.scene.name,
                Passed = won,
                Reason = string.IsNullOrEmpty(reason) ? (won ? "Mission complete" : "Flight terminated") : reason,
                FlightSeconds = gm != null ? gm.ElapsedSeconds : 0f,
                Score = gm != null ? gm.Score : 0,
                CheckpointsPassed = CheckpointsPassed,
                CheckpointsTotal = CheckpointsTotal,
                AirEnemiesDestroyed = AirEnemiesDestroyed,
                AirEnemiesTotal = AirEnemiesTotal,
                RadarsDestroyed = RadarsDestroyed,
                RadarsTotal = RadarsTotal,
                Landings = player != null && player.Gear != null ? player.Gear.Landings : 0,
                LastSinkRate = player != null && player.Gear != null ? player.Gear.LastSinkRate : 0f
            };
            GameSessionData.RecordRunResult(res);
            if (gm != null) gm.GoToResults();
        }

        public void Speak(string speaker, string text, float duration = 4.5f)
        {
            RadioSpeaker = speaker;
            RadioLine = text;
            radioExpireTime = Time.time + duration;
        }
    }
}
