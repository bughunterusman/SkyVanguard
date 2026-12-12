using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyVanguard
{
    public sealed class ResultsController : MonoBehaviour
    {
        public AudioClip clickClip;
        private Transform jetPivot;
        private AudioSource uiAudio;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;

            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("ResultsCamera");
                cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
                go.AddComponent<AudioListener>();
            }
            cam.backgroundColor = new Color(0.025f, 0.032f, 0.045f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 36f;
            cam.transform.position = new Vector3(-3.8f, 2.5f, -11.5f);
            cam.transform.LookAt(new Vector3(0.5f, 0.1f, 0f));

            jetPivot = new GameObject("DebriefJetPivot").transform;
            jetPivot.position = new Vector3(2.2f, 0.2f, 0f);
            JetVisualBuilder.BuildPlayerJet(jetPivot, GameSessionData.GetSelectedJet(), false);

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pad.GetComponent<Collider>());
            pad.transform.position = new Vector3(2.2f, -1.0f, 0f);
            pad.transform.localScale = new Vector3(13f, 0.08f, 13f);
            pad.GetComponent<Renderer>().sharedMaterial = JetVisualBuilder.MakeMat("DebriefPad", new Color(0.045f, 0.055f, 0.07f), 0.9f, 0.4f);

            var key = new GameObject("DebriefKeyLight").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 2.4f;
            key.transform.rotation = Quaternion.Euler(35f, -40f, 0f);

            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.38f, 0.44f);
        }

        private void Update()
        {
            if (jetPivot != null)
                jetPivot.Rotate(Vector3.up, 10f * Time.unscaledDeltaTime);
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
            float h = Screen.height / scale;

            RunResults res = GameSessionData.LastResult ?? new RunResults
            {
                IsMission = true,
                MissionNumber = 1,
                MissionTitle = "MISSION 01  ·  SCRAMBLE",
                JetName = "Kestrel F-16C",
                SceneName = "Desert",
                Passed = true,
                Reason = "Sortie debrief preview",
                FlightSeconds = 64.2f,
                Score = 1500,
                CheckpointsPassed = 3,
                CheckpointsTotal = 3,
                AirEnemiesDestroyed = 2,
                AirEnemiesTotal = 2
            };

            ViperTheme.Box(new Rect(0, 0, 480, h), new Color(0.02f, 0.028f, 0.038f, 0.88f));
            ViperTheme.Text(44, 52, 420, "SORTIE DEBRIEF", 12, ViperTheme.Gold, true);
            string headline = res.Passed ? "MISSION COMPLETE" : "SORTIE FAILED";
            Color headCol = res.Passed ? ViperTheme.Gold : ViperTheme.Danger;
            ViperTheme.Text(44, 78, 420, headline, 34, headCol, true);
            ViperTheme.Text(44, 128, 420, res.MissionTitle, 15, ViperTheme.White, true);
            ViperTheme.Text(44, 154, 410, res.Reason, 14, ViperTheme.Muted);
            ViperTheme.Box(new Rect(44, 188, 380, 1), new Color(1f, 1f, 1f, 0.14f));

            float rowY = 208;
            DrawStat(ref rowY, "AIRCRAFT", res.JetName);
            DrawStat(ref rowY, "FINAL SCORE", $"{res.Score:N0} PTS");
            DrawStat(ref rowY, "FLIGHT TIME", $"{res.FlightSeconds:0.0} s");
            if (res.CheckpointsTotal > 0)
                DrawStat(ref rowY, "WAYPOINTS", $"{res.CheckpointsPassed} / {res.CheckpointsTotal}");
            if (res.AirEnemiesTotal > 0)
                DrawStat(ref rowY, "BANDITS SPLASHED", $"{res.AirEnemiesDestroyed} / {res.AirEnemiesTotal}");
            if (res.RadarsTotal > 0)
                DrawStat(ref rowY, "RADARS DESTROYED", $"{res.RadarsDestroyed} / {res.RadarsTotal}");
            if (res.Landings > 0)
                DrawStat(ref rowY, "SAFE LANDINGS", $"{res.Landings}  (sink {res.LastSinkRate:0.0} m/s)");

            float btnY = 472;
            if (res.Passed && res.IsMission && res.MissionNumber < GameSessionData.CampaignMissions.Length)
            {
                if (ViperTheme.Button(new Rect(44, btnY, 360, 52), "NEXT MISSION", true))
                {
                    Click();
                    GameSessionData.IsFreeFlight = false;
                    GameSessionData.SelectedMissionIndex = res.MissionNumber; // 1-based next index
                    SceneManager.LoadScene(GameSessionData.ActiveSceneName);
                }
                btnY += 64;
            }

            if (ViperTheme.Button(new Rect(44, btnY, 360, 48), "FLY AGAIN", !(res.Passed && res.IsMission && res.MissionNumber < GameSessionData.CampaignMissions.Length)))
            {
                Click();
                SceneManager.LoadScene(string.IsNullOrEmpty(res.SceneName) ? "Desert" : res.SceneName);
            }
            btnY += 60;

            if (ViperTheme.Button(new Rect(44, btnY, 360, 46), "MAIN MENU"))
            {
                Click();
                SceneManager.LoadScene("MainMenu");
            }

            GUI.matrix = old;
        }

        private static void DrawStat(ref float y, string label, string value)
        {
            ViperTheme.Text(44, y, 180, label, 12, ViperTheme.Muted, true);
            ViperTheme.Text(new Rect(230, y - 1, 194, 24), value, 14, ViperTheme.White, TextAnchor.UpperRight, true);
            y += 32;
        }
    }
}
