using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyVanguard
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public AudioClip clickClip;
        private enum Page { Home, Missions, Hangar, FreeFlight, Controls }
        private Page page = Page.Home;

        private Camera viewCam;
        private Transform showcasePivot;
        private GameObject showcaseModel;
        private string shownJetId;
        private AudioSource uiAudio;
        private IReadOnlyList<JetData> jets;
        private int hangarIndex;
        private readonly string[] freeScenes = { "Desert", "Canyon", "HighAltitude" };
        private int freeSceneIndex;
        private readonly TimeOfDayMode[] todModes = { TimeOfDayMode.Day, TimeOfDayMode.Golden, TimeOfDayMode.Sunset, TimeOfDayMode.Night };
        private int freeTodIndex;
        private bool freeAirStart = true;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            jets = GameSessionData.GetAllJets();
            JetData selected = GameSessionData.GetSelectedJet();
            if (selected != null && jets.Count > 0)
            {
                for (int i = 0; i < jets.Count; i++)
                    if (jets[i].jetId == selected.jetId) hangarIndex = i;
            }

            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;

            SetupHangarScene();
            RefreshShowcaseJet();
        }

        private void SetupHangarScene()
        {
            viewCam = Camera.main;
            if (viewCam == null)
            {
                var camGo = new GameObject("HangarCamera");
                viewCam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }
            viewCam.backgroundColor = new Color(0.025f, 0.032f, 0.044f);
            viewCam.clearFlags = CameraClearFlags.SolidColor;
            viewCam.fieldOfView = 34f;
            viewCam.transform.position = new Vector3(-4.2f, 2.5f, -11.5f);
            viewCam.transform.LookAt(new Vector3(-1.4f, 0.1f, 0f));

            showcasePivot = new GameObject("ShowcaseJetPivot").transform;
            showcasePivot.position = new Vector3(1.5f, 0.3f, 0f);

            // Reflective dark floor disc like Viper 11 main menu
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pad.GetComponent<Collider>());
            pad.name = "HangarPad";
            pad.transform.position = new Vector3(1.5f, -1.05f, 0f);
            pad.transform.localScale = new Vector3(45f, 0.08f, 45f);
            pad.GetComponent<Renderer>().sharedMaterial = JetVisualBuilder.MakeMat("PadReflect", new Color(0.032f, 0.042f, 0.056f), 0.92f, 0.4f);

            var rimRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(rimRing.GetComponent<Collider>());
            rimRing.name = "HangarPadGlow";
            rimRing.transform.position = new Vector3(1.5f, -1.03f, 0f);
            rimRing.transform.localScale = new Vector3(9.2f, 0.04f, 9.2f);
            rimRing.GetComponent<Renderer>().sharedMaterial = JetVisualBuilder.MakeEmissiveMat("PadGlow", new Color(0.95f, 0.72f, 0.34f), new Color(0.32f, 0.22f, 0.08f));

            var key = new GameObject("HangarKeyLight").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 2.4f;
            key.color = new Color(1f, 0.96f, 0.9f);
            key.transform.rotation = Quaternion.Euler(34f, -38f, 0f);

            var rim = new GameObject("HangarRimLight").AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 1.6f;
            rim.color = new Color(0.45f, 0.70f, 1f);
            rim.transform.rotation = Quaternion.Euler(16f, 138f, 0f);

            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.42f);
        }

        private void Update()
        {
            if (showcasePivot != null)
            {
                bool showJet = page == Page.Home || page == Page.Hangar || page == Page.FreeFlight;
                if (showcasePivot.gameObject.activeSelf != showJet)
                    showcasePivot.gameObject.SetActive(showJet);
                if (!showJet) return;

                showcasePivot.Rotate(Vector3.up, 11f * Time.unscaledDeltaTime);
                Vector3 desiredCamPos = page == Page.Hangar
                    ? new Vector3(-3.6f, 2.3f, -12.6f)
                    : new Vector3(-3.9f, 2.3f, -12.2f);
                Vector3 lookTarget = page == Page.Hangar
                    ? new Vector3(0.4f, -0.35f, 0f)
                    : new Vector3(0.1f, 0.1f, 0f);
                if (viewCam != null)
                {
                    viewCam.transform.position = Vector3.Lerp(viewCam.transform.position, desiredCamPos, Time.unscaledDeltaTime * 4f);
                    viewCam.transform.LookAt(lookTarget);
                }
            }
        }

        private void RefreshShowcaseJet()
        {
            JetData target = jets != null && jets.Count > 0 ? jets[Mathf.Clamp(hangarIndex, 0, jets.Count - 1)] : null;
            string nextId = target != null ? target.jetId : "f16c";
            if (shownJetId == nextId && showcaseModel != null) return;
            shownJetId = nextId;

            if (showcaseModel != null) Destroy(showcaseModel);
            var build = JetVisualBuilder.BuildPlayerJet(showcasePivot, target, false);
            showcaseModel = build.Root;
        }

        private void Click()
        {
            if (uiAudio != null && clickClip != null) uiAudio.PlayOneShot(clickClip, 0.6f);
        }

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            if (page == Page.Home) DrawHome(w, h);
            else if (page == Page.Hangar) DrawHangar(w, h);
            else if (page == Page.Missions) DrawMissions(w, h);
            else if (page == Page.FreeFlight) DrawFreeFlight(w, h);
            else DrawControls(w, h);

            // Top bar drawn on top of any left scrim for crisp legibility
            ViperTheme.Text(44, 24, 520, "SKY VANGUARD   //   COMBAT FLIGHT OPERATIONS", 11, ViperTheme.Muted, true);
            string pilotStats = $"VANGUARD 01   ·   {GameSessionData.GetPilotRank()}     |     {GameSessionData.GetCareerScore()} PTS   ·   {GameSessionData.GetClearedCount()}/6 MISSIONS";
            ViperTheme.Text(new Rect(w - 560, 24, 516, 24), pilotStats, 11, ViperTheme.Gold, TextAnchor.UpperRight, true);

            GUI.matrix = old;
        }

        private void DrawHome(float w, float h)
        {
            // Left translucent scrim for crisp Viper-11 readability
            ViperTheme.Box(new Rect(0, 0, 410, h), new Color(0.02f, 0.028f, 0.038f, 0.78f));
            ViperTheme.Text(44, 72, 650, "S K Y   V A N G U A R D", 38, ViperTheme.White, true);
            ViperTheme.Text(46, 124, 340, "TACTICAL JET INTERCEPTION", 12, ViperTheme.Gold, true);
            ViperTheme.Box(new Rect(46, 152, 300, 1), ViperTheme.GoldDim);

            if (ViperTheme.Button(new Rect(44, 182, 315, 58), "QUICK DOGFIGHT", true, "AIRBORNE START   /   TWO LIVE BANDITS"))
            {
                Click();
                LaunchFreeFlight("Desert", TimeOfDayMode.Golden, true, true);
            }
            if (ViperTheme.Button(new Rect(44, 254, 315, 58), "MISSIONS  ·  CAMPAIGN", false, $"{GameSessionData.GetClearedCount()} / 6 OPERATIONS COMPLETE"))
            {
                Click(); page = Page.Missions;
            }
            if (ViperTheme.Button(new Rect(44, 326, 315, 58), "FREE FLIGHT", false, "DESERT  ·  RED CANYON  ·  CLOUDS"))
            {
                Click(); page = Page.FreeFlight;
            }
            if (ViperTheme.Button(new Rect(44, 398, 315, 58), "HANGAR  ·  PLANES", false, $"{jets?.Count ?? 6} SELECTABLE FIGHTER JETS"))
            {
                Click(); page = Page.Hangar;
            }
            if (ViperTheme.Button(new Rect(44, 470, 315, 52), "CONTROLS & BRIEFING"))
            {
                Click(); page = Page.Controls;
            }
            if (ViperTheme.Button(new Rect(44, 536, 315, 44), "QUIT TO DESKTOP"))
            {
                Click();
                Application.Quit();
            }

            // Bottom-right Active Jet Card (just like Viper 11 home corner card)
            JetData sel = GameSessionData.GetSelectedJet();
            string jetTitle = sel != null ? sel.displayName.ToUpperInvariant() : "KESTREL F-16C";
            string jetRole = sel != null ? sel.roleTag : "LIGHT MULTI-ROLE FIGHTER";
            ViperTheme.Box(new Rect(w - 454, h - 122, 410, 86), ViperTheme.PanelInk);
            ViperTheme.Outline(new Rect(w - 454, h - 122, 410, 86), ViperTheme.GoldDim, 1f);
            ViperTheme.Text(w - 436, h - 110, 250, "ACTIVE AIRFRAME", 10, ViperTheme.Gold, true);
            ViperTheme.Text(w - 436, h - 90, 250, jetTitle, 20, ViperTheme.White, true);
            ViperTheme.Text(w - 436, h - 62, 250, jetRole, 11, ViperTheme.Muted);
            if (ViperTheme.Button(new Rect(w - 172, h - 102, 114, 46), "F L Y", true))
            {
                Click();
                GameSessionData.IsFreeFlight = false;
                SceneManager.LoadScene(GameSessionData.ActiveSceneName);
            }
        }

        private void DrawHangar(float w, float h)
        {
            ViperTheme.Box(new Rect(0, 0, 430, h), new Color(0.02f, 0.028f, 0.038f, 0.85f));
            ViperTheme.Text(44, 58, 420, "P L A N E   H A N G A R", 32, ViperTheme.White, true);
            ViperTheme.Text(46, 102, 340, "SELECT COMBAT AIRCRAFT", 11, ViperTheme.Gold, true);

            if (jets != null)
            {
                for (int i = 0; i < jets.Count; i++)
                {
                    JetData j = jets[i];
                    bool isCur = i == hangarIndex;
                    bool isEquipped = j.jetId == GameSessionData.SelectedJetId;
                    string sub = isEquipped ? $"{j.roleTag}  ·  EQUIPPED" : j.roleTag;
                    Rect btnRect = new Rect(44, 134 + i * 68, 340, 58);
                    if (ViperTheme.Button(btnRect, j.displayName, isCur, sub))
                    {
                        Click();
                        hangarIndex = i;
                        GameSessionData.SelectJet(j.jetId);
                        RefreshShowcaseJet();
                    }
                }
            }

            if (ViperTheme.Button(new Rect(44, h - 78, 180, 44), "BACK TO MENU"))
            {
                Click(); page = Page.Home;
            }

            // Bottom-right Performance Bars (exact match to frame_13.5.png)
            if (jets != null && jets.Count > 0)
            {
                JetData cur = jets[Mathf.Clamp(hangarIndex, 0, jets.Count - 1)];
                Rect statsBox = new Rect(w - 580, h - 298, 536, 260);
                ViperTheme.Box(statsBox, ViperTheme.Obsidian);
                ViperTheme.Outline(statsBox, new Color(1f, 1f, 1f, 0.14f), 1f);

                ViperTheme.Text(statsBox.x + 24, statsBox.y + 18, 320, cur.displayName.ToUpperInvariant(), 20, ViperTheme.White, true);
                ViperTheme.Text(new Rect(statsBox.x + 260, statsBox.y + 22, 252, 22), cur.roleTag, 11, ViperTheme.Gold, TextAnchor.UpperRight, true);
                ViperTheme.Text(new Rect(statsBox.x + 24, statsBox.y + 46, 488, 42), cur.description, 12, ViperTheme.Muted);

                DrawStatBar(statsBox.x + 24, statsBox.y + 92, "SPEED", cur.speedStat / 10f, $"{cur.maxSpeed:0} m/s");
                DrawStatBar(statsBox.x + 24, statsBox.y + 122, "ACCELERATION", cur.accelerationStat / 10f, $"{cur.afterburnerThrust / 1000f:0} kN AB");
                DrawStatBar(statsBox.x + 24, statsBox.y + 152, "TURNING", cur.turnStat / 10f, $"{cur.pitchRate:0}°/s");
                DrawStatBar(statsBox.x + 24, statsBox.y + 182, "ROLL AGILITY", cur.rollStat / 10f, $"{cur.rollRate:0}°/s");
                DrawStatBar(statsBox.x + 24, statsBox.y + 212, "ARMOUR & PAYLOAD", cur.armourStat / 10f, $"{cur.maxHealth:0} HP · {cur.missileCount} MSL");
            }
        }

        private static void DrawStatBar(float x, float y, string label, float value01, string metric)
        {
            ViperTheme.Text(x, y, 145, label, 12, ViperTheme.White);
            ViperTheme.ProgressBar(new Rect(x + 150, y + 5, 255, 8), value01, ViperTheme.White, new Color(1f, 1f, 1f, 0.14f));
            ViperTheme.Text(new Rect(x + 412, y - 1, 95, 20), metric, 11, ViperTheme.Gold, TextAnchor.UpperRight);
        }

        private void DrawMissions(float w, float h)
        {
            ViperTheme.Box(new Rect(0, 0, w, h), new Color(0.02f, 0.028f, 0.038f, 0.88f));
            ViperTheme.Text(44, 56, 560, "M I S S I O N S   ·   C A M P A I G N", 30, ViperTheme.White, true);
            ViperTheme.Box(new Rect(44, 102, w - 88, 1), new Color(1f, 1f, 1f, 0.14f));

            // Horizontal strip of 6 Mission Cards (matching frame_15.5.png)
            var missions = GameSessionData.CampaignMissions;
            float cardW = (w - 88 - 5 * 14f) / missions.Length;
            for (int i = 0; i < missions.Length; i++)
            {
                MissionDefinition m = missions[i];
                bool selected = i == GameSessionData.SelectedMissionIndex;
                bool cleared = GameSessionData.IsMissionCleared(m.id);
                Rect card = new Rect(44 + i * (cardW + 14f), 120, cardW, 138);
                bool hover = card.Contains(Event.current.mousePosition);

                ViperTheme.Box(card, selected ? new Color(0.14f, 0.16f, 0.19f, 0.96f) : (hover ? ViperTheme.CardHover : ViperTheme.CardBg));
                ViperTheme.Outline(card, selected ? ViperTheme.Gold : new Color(1f, 1f, 1f, 0.14f), selected ? 2f : 1f);

                ViperTheme.Text(card.x + 12, card.y + 10, 48, $"{m.number:00}", 20, selected ? ViperTheme.Gold : ViperTheme.Muted, true);
                if (cleared)
                    ViperTheme.Text(new Rect(card.x + 50, card.y + 14, card.width - 62, 20), "CLEARED", 10, ViperTheme.HudGreen, TextAnchor.UpperRight, true);

                ViperTheme.Text(card.x + 12, card.y + 50, card.width - 24, m.title, 13, ViperTheme.White, true);
                ViperTheme.Text(card.x + 12, card.y + 82, card.width - 24, m.areaLabel.ToUpperInvariant(), 10, ViperTheme.Muted);
                ViperTheme.Text(card.x + 12, card.y + 110, card.width - 24, $"{m.timeOfDay.ToString().ToUpperInvariant()}  ·  +{m.rewardPoints} PTS", 10, ViperTheme.Gold);

                if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    Click();
                    GameSessionData.SelectedMissionIndex = i;
                }
            }

            // Bottom Detail Section (Preview + Briefing + Status)
            MissionDefinition active = GameSessionData.ActiveMission;
            Rect leftCol = new Rect(44, 286, 330, 355);
            ViperTheme.Box(leftCol, ViperTheme.PanelInk);
            ViperTheme.Outline(leftCol, new Color(1f, 1f, 1f, 0.12f), 1f);
            Color envTint = active.sceneName == "Canyon" ? new Color(0.55f, 0.25f, 0.14f) : (active.sceneName == "HighAltitude" ? new Color(0.2f, 0.42f, 0.65f) : new Color(0.62f, 0.46f, 0.30f));
            if (active.timeOfDay == TimeOfDayMode.Night) envTint = new Color(0.07f, 0.10f, 0.19f);
            ViperTheme.Box(new Rect(leftCol.x + 14, leftCol.y + 14, leftCol.width - 28, 175), envTint);
            ViperTheme.Text(leftCol.x + 26, leftCol.y + 26, 260, active.sceneName.ToUpperInvariant() + " SECTOR", 13, ViperTheme.White, true);
            ViperTheme.Text(leftCol.x + 26, leftCol.y + 150, 280, $"{active.areaLabel}  ·  {active.timeOfDay}", 11, ViperTheme.White);

            if (ViperTheme.Button(new Rect(leftCol.x + 14, leftCol.y + 208, leftCol.width - 28, 60), "F L Y   M I S S I O N", true))
            {
                Click();
                GameSessionData.IsFreeFlight = false;
                SceneManager.LoadScene(active.sceneName);
            }
            if (ViperTheme.Button(new Rect(leftCol.x + 14, leftCol.y + 282, leftCol.width - 28, 46), "BACK TO MENU"))
            {
                Click(); page = Page.Home;
            }

            // Center Mission Briefing Box
            Rect centerCol = new Rect(394, 286, 510, 355);
            ViperTheme.Box(centerCol, ViperTheme.PanelInk);
            ViperTheme.Outline(centerCol, new Color(1f, 1f, 1f, 0.12f), 1f);
            ViperTheme.Text(centerCol.x + 24, centerCol.y + 18, 420, active.subtitle, 11, ViperTheme.Gold, true);
            ViperTheme.Text(centerCol.x + 24, centerCol.y + 42, 460, active.title, 30, ViperTheme.White, true);
            ViperTheme.Text(new Rect(centerCol.x + 24, centerCol.y + 92, 462, 65), active.briefing, 14, ViperTheme.White);

            ViperTheme.Box(new Rect(centerCol.x + 24, centerCol.y + 168, 462, 1), new Color(1f, 1f, 1f, 0.12f));
            ViperTheme.Text(centerCol.x + 24, centerCol.y + 184, 150, "TIME OF DAY", 10, ViperTheme.Muted, true);
            ViperTheme.Text(centerCol.x + 24, centerCol.y + 202, 150, active.timeOfDay.ToString().ToUpperInvariant(), 14, ViperTheme.White, true);
            ViperTheme.Text(centerCol.x + 184, centerCol.y + 184, 150, "WEATHER", 10, ViperTheme.Muted, true);
            ViperTheme.Text(centerCol.x + 184, centerCol.y + 202, 150, active.weatherLabel, 14, ViperTheme.White, true);
            ViperTheme.Text(centerCol.x + 344, centerCol.y + 184, 150, "TIME LIMIT", 10, ViperTheme.Muted, true);
            ViperTheme.Text(centerCol.x + 344, centerCol.y + 202, 150, $"{active.timeLimitSeconds / 60f:0.0} MIN", 14, ViperTheme.White, true);

            ViperTheme.Text(centerCol.x + 24, centerCol.y + 244, 220, "MISSION OBJECTIVES", 11, ViperTheme.Gold, true);
            string objs = "";
            if (active.checkpointCount > 0) objs += $"• Clear {active.checkpointCount} Tactical Waypoints\n";
            if (active.airEnemyCount > 0) objs += $"• Intercept {active.airEnemyCount} Bandit Aircraft\n";
            if (active.groundRadarCount > 0) objs += $"• Destroy {active.groundRadarCount} SAM Radar Sites\n";
            ViperTheme.Text(new Rect(centerCol.x + 24, centerCol.y + 266, 280, 80), objs, 13, ViperTheme.White);

            ViperTheme.Text(centerCol.x + 340, centerCol.y + 244, 150, "COMPLETION REWARD", 10, ViperTheme.Gold, true);
            ViperTheme.Text(centerCol.x + 340, centerCol.y + 266, 150, $"+{active.rewardPoints} PTS", 22, ViperTheme.Gold, true);

            // Right Loadout / Record Box
            Rect rightCol = new Rect(924, 286, w - 968, 355);
            ViperTheme.Box(rightCol, ViperTheme.PanelInk);
            ViperTheme.Outline(rightCol, new Color(1f, 1f, 1f, 0.12f), 1f);
            JetData selJet = GameSessionData.GetSelectedJet();
            ViperTheme.Text(rightCol.x + 20, rightCol.y + 20, rightCol.width - 40, "SORTIE LOADOUT", 12, ViperTheme.Gold, true);
            ViperTheme.Text(rightCol.x + 20, rightCol.y + 48, rightCol.width - 40, selJet != null ? selJet.displayName : "Kestrel F-16C", 18, ViperTheme.White, true);
            ViperTheme.Text(rightCol.x + 20, rightCol.y + 78, rightCol.width - 40, $"Recommended: {active.recommendedJet}", 12, ViperTheme.Muted);
            ViperTheme.Text(rightCol.x + 20, rightCol.y + 124, rightCol.width - 40, "PERSONAL BEST", 11, ViperTheme.Gold, true);
            ViperTheme.Text(rightCol.x + 20, rightCol.y + 146, rightCol.width - 40, $"{GameSessionData.GetMissionBestScore(active.id)} PTS", 22, ViperTheme.White, true);

            if (ViperTheme.Button(new Rect(rightCol.x + 20, rightCol.y + 212, rightCol.width - 40, 48), "CHANGE AIRCRAFT"))
            {
                Click(); page = Page.Hangar;
            }
        }

        private void DrawFreeFlight(float w, float h)
        {
            ViperTheme.Box(new Rect(0, 0, 500, h), new Color(0.02f, 0.028f, 0.038f, 0.86f));
            ViperTheme.Text(44, 62, 420, "F R E E   F L I G H T", 32, ViperTheme.White, true);
            ViperTheme.Text(46, 106, 360, "CONFIGURE AIRSPACE & SORTIE", 11, ViperTheme.Gold, true);

            ViperTheme.Text(44, 148, 300, "ENVIRONMENT SECTOR", 11, ViperTheme.Muted, true);
            for (int i = 0; i < freeScenes.Length; i++)
            {
                string label = freeScenes[i] == "HighAltitude" ? "HIGH ALTITUDE CLOUDS" : (freeScenes[i] == "Canyon" ? "RED ROCK CANYON" : "DESERT TRAINING RANGE");
                if (ViperTheme.Button(new Rect(44, 174 + i * 50, 380, 42), label, freeSceneIndex == i))
                {
                    Click(); freeSceneIndex = i;
                    if (i == 2) freeAirStart = true;
                }
            }

            ViperTheme.Text(44, 342, 300, "TIME OF DAY", 11, ViperTheme.Muted, true);
            for (int i = 0; i < todModes.Length; i++)
            {
                if (ViperTheme.Button(new Rect(44 + i * 96, 368, 90, 40), todModes[i].ToString().ToUpperInvariant(), freeTodIndex == i))
                {
                    Click(); freeTodIndex = i;
                }
            }

            ViperTheme.Text(44, 428, 300, "SPAWN CONFIGURATION", 11, ViperTheme.Muted, true);
            if (ViperTheme.Button(new Rect(44, 454, 185, 42), "AIRBORNE START", freeAirStart))
            {
                Click(); freeAirStart = true;
            }
            if (freeSceneIndex == 2)
                ViperTheme.Text(245, 467, 190, "AIR START ONLY", 12, ViperTheme.Muted);
            else if (ViperTheme.Button(new Rect(239, 454, 185, 42), "RUNWAY TAKEOFF", !freeAirStart))
            {
                Click(); freeAirStart = false;
            }

            ViperTheme.Text(44, 510, 300, "ENEMY BEHAVIOR", 11, ViperTheme.Muted, true);
            if (ViperTheme.Button(new Rect(44, 532, 185, 42), "LIVE COMBAT", GameSessionData.FreeFlightCombat))
            {
                Click(); GameSessionData.FreeFlightCombat = true;
            }
            if (ViperTheme.Button(new Rect(239, 532, 185, 42), "PRACTICE", !GameSessionData.FreeFlightCombat))
            {
                Click(); GameSessionData.FreeFlightCombat = false;
            }
            ViperTheme.Text(44, 580, 420, GameSessionData.FreeFlightCombat
                ? "Two enemy jets will pursue you and fire live bursts."
                : "Practice targets fly patrols and hold fire.", 12, ViperTheme.Muted);
            if (ViperTheme.Button(new Rect(44, 616, 235, 50), "LAUNCH FREE FLIGHT", true))
            {
                Click();
                LaunchFreeFlight(freeScenes[freeSceneIndex], todModes[freeTodIndex], freeAirStart, GameSessionData.FreeFlightCombat);
            }

            if (ViperTheme.Button(new Rect(290, 616, 160, 50), "BACK TO MENU"))
            {
                Click(); page = Page.Home;
            }
        }

        private static void LaunchFreeFlight(string scene, TimeOfDayMode lighting, bool airborne, bool combat)
        {
            GameSessionData.IsFreeFlight = true;
            GameSessionData.FreeFlightScene = scene;
            GameSessionData.FreeFlightTimeOfDay = lighting;
            GameSessionData.FreeFlightAirStart = airborne;
            GameSessionData.FreeFlightCombat = combat;
            SceneManager.LoadScene(scene);
        }

        private void DrawControls(float w, float h)
        {
            ViperTheme.Box(new Rect(0, 0, w, h), new Color(0.02f, 0.028f, 0.038f, 0.90f));
            ViperTheme.Text(44, 60, 520, "C O N T R O L S   &   F L I G H T   M A N U A L", 28, ViperTheme.White, true);

            Rect card = new Rect(44, 120, 720, 460);
            ViperTheme.Box(card, ViperTheme.PanelInk);
            ViperTheme.Outline(card, ViperTheme.GoldDim, 1f);

            string[,] rows =
            {
                { "PITCH (NOSE UP / DOWN)", "S / W", "Left Stick Y" },
                { "ROLL (BANK LEFT / RIGHT)", "A / D", "Left Stick X" },
                { "YAW / RUNWAY STEER", "Q / E", "LB / RB" },
                { "THROTTLE & AFTERBURNER", "Left Shift / Left Ctrl", "Right Stick Y" },
                { "20MM NOSE CANNON", "Space or Left Click", "Right Trigger" },
                { "GUIDED MISSILE", "F or Right Click", "A / South Button" },
                { "CYCLE LOCK TARGET", "T", "Y / North Button" },
                { "COCKPIT / CHASE CAMERA", "C", "Select / View" },
                { "LANDING GEAR / AIR BRAKE", "G  /  Hold B", "D-Pad Down / B" },
                { "PAUSE / QUICK RESTART", "Esc  /  R", "Start / D-Pad Up" },
                { "TOGGLE FLIGHT ASSIST", "H", "D-Pad Right" },
                { "PRECISION CONTROL", "Hold Left Alt", "Left Trigger" }
            };

            ViperTheme.Text(card.x + 24, card.y + 18, 280, "FLIGHT ACTION", 11, ViperTheme.Gold, true);
            ViperTheme.Text(card.x + 320, card.y + 18, 220, "KEYBOARD / MOUSE", 11, ViperTheme.Gold, true);
            ViperTheme.Text(card.x + 540, card.y + 18, 160, "GAMEPAD", 11, ViperTheme.Gold, true);

            Rect guide = new Rect(790, 120, 435, 300);
            ViperTheme.Box(guide, ViperTheme.PanelInk);
            ViperTheme.Text(816, 141, 360, "FLIGHT ASSIST", 14, ViperTheme.Gold, true);
            ViperTheme.Text(new Rect(816, 177, 385, 128),
                "Hold Shift for power. Pull up with S at 165 knots, then press G to raise the gear.\n\nHold A or D to turn. Release to level out. Hold Left Alt for small adjustments.", 15, ViperTheme.White);
            if (ViperTheme.Button(new Rect(816, 332, 372, 56), GameSessionData.FlightAssist ? "ASSISTED" : "MANUAL",
                true, "Switch between assisted and unrestricted flight"))
            {
                Click();
                GameSessionData.FlightAssist = !GameSessionData.FlightAssist;
            }

            for (int r = 0; r < rows.GetLength(0); r++)
            {
                float ry = card.y + 52 + r * 33;
                if (r % 2 == 0) ViperTheme.Box(new Rect(card.x + 16, ry - 4, card.width - 32, 32), new Color(1f, 1f, 1f, 0.03f));
                ViperTheme.Text(card.x + 24, ry, 280, rows[r, 0], 13, ViperTheme.White, true);
                ViperTheme.Text(card.x + 320, ry, 220, rows[r, 1], 13, ViperTheme.Gold);
                ViperTheme.Text(card.x + 540, ry, 160, rows[r, 2], 13, ViperTheme.Muted);
            }

            if (ViperTheme.Button(new Rect(44, h - 82, 200, 44), "BACK TO MENU"))
            {
                Click(); page = Page.Home;
            }
        }
    }
}
