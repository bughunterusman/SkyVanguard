using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyVanguard
{
    [RequireComponent(typeof(FlightController), typeof(AudioSource))]
    public sealed class FlightReadout : MonoBehaviour
    {
        [Min(0)] public float greyoutThreshold = 7f, greyoutDelay = 4f;
        public AudioClip gearMotor;

        private FlightController flight;
        private WeaponSystem weapons;
        private ChaseCameraRig camRig;
        private AudioSource warningTone;
        private float highGTime, nextSample;
        private string instrumentLine = "", configuration = "";
        private bool showDiagnostics;

        private void Awake()
        {
            flight = GetComponent<FlightController>();
            weapons = GetComponent<WeaponSystem>();
            camRig = GetComponent<ChaseCameraRig>();
            warningTone = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            flight.Sampled += Sample;
            flight.StallChanged += SetTone;
            GetComponent<LandingGear>().TravelStarted += GearSound;
        }

        private void OnDisable()
        {
            flight.Sampled -= Sample;
            flight.StallChanged -= SetTone;
            GetComponent<LandingGear>().TravelStarted -= GearSound;
            if (warningTone != null) warningTone.Stop();
        }

        private void Update()
        {
            if (Keyboard.current?.f2Key.wasPressedThisFrame == true)
                showDiagnostics = !showDiagnostics;
        }

        private void GearSound()
        {
            if (warningTone != null && gearMotor != null) warningTone.PlayOneShot(gearMotor);
        }

        private void SetTone(bool on)
        {
            if (warningTone == null) return;
            if (on) warningTone.Play();
            else warningTone.Stop();
        }

        private void Sample(FlightController f)
        {
            highGTime = f.LoadG > greyoutThreshold ? highGTime + Time.fixedDeltaTime : 0f;
            if (Time.fixedTime < nextSample) return;
            nextSample = Time.fixedTime + 0.1f;

            float headingDegrees = Mathf.Repeat(transform.eulerAngles.y, 360f);
            instrumentLine = $"{f.Speed:0} m/s   {f.Speed * 1.94384f:0} kt     ALT {transform.position.y:0} m     " +
                $"V/S {f.VerticalSpeed:+0.0;-0.0;0} m/s     HDG {Mathf.RoundToInt(headingDegrees) % 360:000}°";
            string wheels = f.Gear.Grounded ? "ON WHEELS" : "AIRBORNE";
            string power = f.Afterburner ? "  AB" : "";
            string brake = f.Brake ? "  BRAKE" : "";
            string gear = f.Gear.Moving ? "MOVING" : (f.Gear.Down ? "DOWN" : "UP");
            configuration = $"THR {f.Throttle * 100f:0}%{power}     GEAR {gear}{brake}" +
                $"     {wheels}     AoA {f.AngleOfAttack:0}°     {f.LoadG:0.0} G     LANDINGS {f.Gear.Landings}";
        }

        private void OnGUI()
        {
            GameManager game = GameManager.Current;
            if (game == null) return;

            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            if (Event.current.type == EventType.Repaint)
            {
                DrawVignettes(w, h);
                DrawWorldMarkers(w, h, scale);
                DrawFlightHud(w, h, game);
            }

            if (game.State == GameState.Paused)
                DrawPauseMenu(w, h, game);

            GUI.matrix = oldMatrix;
        }

        private void DrawVignettes(float w, float h)
        {
            // High-G greyout vignette
            if (highGTime >= greyoutDelay)
            {
                float edge = h * 0.11f;
                Color shade = new Color(0f, 0f, 0f, 0.56f);
                ViperTheme.Box(new Rect(0, 0, w, edge), shade);
                ViperTheme.Box(new Rect(0, h - edge, w, edge), shade);
                ViperTheme.Box(new Rect(0, edge, edge, h - 2 * edge), shade);
                ViperTheme.Box(new Rect(w - edge, edge, edge, h - 2 * edge), shade);
            }

            // Low-hull damage warning vignette
            if (flight != null && flight.Health < flight.MaxHealth * 0.35f)
            {
                float pulse = 0.15f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
                Color redEdge = new Color(0.85f, 0.1f, 0.1f, pulse);
                ViperTheme.Box(new Rect(0, 0, w, 18), redEdge);
                ViperTheme.Box(new Rect(0, h - 18, w, 18), redEdge);
            }
        }

        private void DrawWorldMarkers(float w, float h, float scale)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            // Project next waypoint ring marker
            MissionController mc = MissionController.Current;
            if (mc != null && mc.ActiveGate != null && mc.ActiveGate.IsActive)
            {
                ProjectMarker(cam, mc.ActiveGate.transform.position, w, h, scale, "WAYPOINT", ViperTheme.Gold, false, 0f, false);
            }

            // Project hostile target markers
            var targets = TargetMarker.ActiveTargets;
            TargetMarker lockedTarget = weapons != null ? weapons.CurrentTarget : null;
            for (int i = 0; i < targets.Count; i++)
            {
                TargetMarker t = targets[i];
                if (t == null || !t.IsTargetable) continue;
                bool isPrimary = t == lockedTarget;
                float lockProg = isPrimary && weapons != null ? weapons.LockProgress : 0f;
                Color c = isPrimary ? (lockProg >= 1f ? ViperTheme.Danger : ViperTheme.Gold) : new Color(1f, 0.55f, 0.25f, 0.9f);
                ProjectMarker(cam, t.transform.position, w, h, scale, t.displayName, c, isPrimary, lockProg, true);
            }
        }

        private static void ProjectMarker(Camera cam, Vector3 worldPos, float w, float h, float scale, string label, Color col, bool isLockedTarget, float lockProgress, bool drawBox)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            float distMeters = Vector3.Distance(cam.transform.position, worldPos);
            string distStr = distMeters >= 1000f ? $"{distMeters / 1000f:0.0} KM" : $"{distMeters:0} M";

            float sx = sp.x / scale;
            float sy = (Screen.height - sp.y) / scale;
            bool behind = sp.z < 0f;
            if (behind)
            {
                sx = w - sx;
                sy = h - sy;
            }
            bool clamped = behind || sx < 40 || sx > w - 40 || sy < 40 || sy > h - 40;
            sx = Mathf.Clamp(sx, 48, w - 48);
            sy = Mathf.Clamp(sy, 48, h - 48);

            float size = isLockedTarget ? 22f : 14f;
            if (drawBox || clamped)
                ViperTheme.Outline(new Rect(sx - size, sy - size, size * 2f, size * 2f), col, isLockedTarget ? 2f : 1.3f);
            if (!clamped)
            {
                float labelY = drawBox ? sy + size + 3 : sy + 42f;
                ViperTheme.ShadowText(new Rect(sx - 90, labelY, 180, 34), $"{label}\n{distStr}", 10, col, TextAnchor.UpperCenter, isLockedTarget);
                if (isLockedTarget && lockProgress > 0.05f)
                {
                    string lockTxt = lockProgress >= 1f ? "LOCKED [F/RMB]" : $"LOCK {lockProgress * 100f:0}%";
                    ViperTheme.ShadowText(new Rect(sx - 75, sy - size - 18, 150, 18), lockTxt, 10, lockProgress >= 1f ? ViperTheme.Danger : ViperTheme.Gold, TextAnchor.LowerCenter, true);
                }
            }
        }

        private void DrawFlightHud(float w, float h, GameManager game)
        {
            MissionController mc = MissionController.Current;

            // Top-left Mission Header & Score
            string title = mc != null ? mc.ActiveTitle : "DESERT FLIGHT RANGE";
            ViperTheme.Box(new Rect(20, 16, 360, 56), new Color(0.03f, 0.04f, 0.055f, 0.65f));
            ViperTheme.Text(32, 22, 340, title, 12, ViperTheme.Gold, true);
            string scoreStr = $"SCORE  {game.Score:N0}     |     TIME  {game.ElapsedSeconds:0.0}s";
            if (mc != null && mc.TimeLimit > 0f)
                scoreStr = $"SCORE  {game.Score:N0}     |     REM  {Mathf.CeilToInt(mc.TimeRemaining)}s";
            ViperTheme.Text(32, 42, 340, scoreStr, 13, ViperTheme.White, true);

            // Top-center Compass & Objective Banner (like Viper 11 frame_04.5.png)
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float hdg = Mathf.Repeat(transform.eulerAngles.y, 360f);
            ViperTheme.Text(new Rect(cx - 160, 14, 320, 22), $"HDG  {Mathf.RoundToInt(hdg) % 360:000}°", 14, ViperTheme.White, TextAnchor.UpperCenter, true);
            string objBanner = BuildObjectiveBanner(mc);
            if (!string.IsNullOrEmpty(objBanner))
                ViperTheme.Text(new Rect(cx - 240, 36, 480, 22), objBanner, 12, ViperTheme.Gold, TextAnchor.UpperCenter, true);

            // Top-right Objectives & View Hint
            ViperTheme.Box(new Rect(w - 300, 16, 280, 74), new Color(0.03f, 0.04f, 0.055f, 0.65f));
            string camMode = camRig != null && camRig.CockpitMode ? "COCKPIT" : "CHASE";
            ViperTheme.Text(new Rect(w - 288, 22, 256, 20), $"[C] VIEW: {camMode}   |   [ESC] PAUSE", 10, ViperTheme.Muted, TextAnchor.UpperRight, true);
            if (mc != null)
            {
                string checklist = "";
                if (mc.CheckpointsTotal > 0) checklist += $"WAYPOINTS  {mc.CheckpointsPassed}/{mc.CheckpointsTotal}\n";
                if (mc.AirEnemiesTotal > 0) checklist += $"BANDITS  {mc.AirEnemiesDestroyed}/{mc.AirEnemiesTotal}\n";
                if (mc.RadarsTotal > 0) checklist += $"RADARS  {mc.RadarsDestroyed}/{mc.RadarsTotal}";
                ViperTheme.Text(new Rect(w - 288, 42, 256, 46), checklist, 11, ViperTheme.White, TextAnchor.UpperRight);
            }

            // Center Gun / Flight Crosshair Pipper
            Color reticleCol = weapons != null && weapons.IsLocked ? ViperTheme.Danger : ViperTheme.HudGreen;
            ViperTheme.Box(new Rect(cx - 18, cy - 1, 10, 2), reticleCol);
            ViperTheme.Box(new Rect(cx + 8, cy - 1, 10, 2), reticleCol);
            ViperTheme.Box(new Rect(cx - 1, cy - 18, 2, 10), reticleCol);
            ViperTheme.Box(new Rect(cx - 1, cy + 8, 2, 10), reticleCol);

            // Left HUD: Airspeed (KT), Throttle/AB Bar, G-Load, Hull HP, Weapons (matches frame_06.5.png)
            float leftY = h * 0.44f;
            ViperTheme.ShadowText(38, leftY, 160, $"{flight.Speed * 1.94384f:0}", 36, ViperTheme.White, true);
            ViperTheme.ShadowText(40, leftY + 42, 120, "KNOTS", 10, ViperTheme.White, true);

            // Gold Throttle / Afterburner bar
            ViperTheme.ProgressBar(new Rect(40, leftY + 68, 126, 6), flight.Throttle, flight.Afterburner ? new Color(1f, 0.82f, 0.35f) : ViperTheme.Gold, new Color(0f, 0f, 0f, 0.38f));
            ViperTheme.ShadowText(40, leftY + 78, 140, flight.Afterburner ? "AFTERBURNER" : $"THR {flight.Throttle * 100f:0}%", 10, flight.Afterburner ? ViperTheme.Gold : ViperTheme.White, true);

            ViperTheme.ShadowText(40, leftY + 104, 150, $"{flight.LoadG:0.0} G", 18, Mathf.Abs(flight.LoadG) > 6.5f ? ViperTheme.Danger : ViperTheme.White, true);

            // Hull Integrity & Armament
            ViperTheme.ShadowText(40, h - 118, 160, $"HULL  {flight.Health:0}/{flight.MaxHealth:0}", 11, ViperTheme.White, true);
            ViperTheme.ProgressBar(new Rect(40, h - 98, 150, 7), flight.Health / Mathf.Max(1f, flight.MaxHealth), flight.Health < 35f ? ViperTheme.Danger : ViperTheme.HudGreen, new Color(0f, 0f, 0f, 0.42f));
            if (weapons != null)
            {
                ViperTheme.ShadowText(40, h - 78, 240, $"20MM CANNON   {weapons.CannonAmmo}", 12, ViperTheme.White, true);
                ViperTheme.ShadowText(40, h - 56, 240, $"AIM-9 MISSILE   {weapons.MissileAmmo}", 12, ViperTheme.Gold, true);
            }

            // Right HUD: Altitude (FT), Heading, Vertical Speed, Gear/Brake (matches frame_06.5.png)
            float rightX = w - 188;
            ViperTheme.ShadowText(new Rect(rightX, leftY, 150, 44), $"{transform.position.y * 3.28084f:N0}", 36, ViperTheme.White, TextAnchor.UpperRight, true);
            ViperTheme.ShadowText(new Rect(rightX, leftY + 42, 150, 18), "FEET", 10, ViperTheme.White, TextAnchor.UpperRight, true);
            ViperTheme.ShadowText(new Rect(rightX, leftY + 68, 150, 22), $"V/S  {flight.VerticalSpeed:+0.0;-0.0;0} m/s", 12, ViperTheme.White, TextAnchor.UpperRight, true);

            string gearTxt = flight.Gear.Moving ? "GEAR TRANSIT" : (flight.Gear.Down ? "GEAR DOWN [G]" : "GEAR UP [G]");
            Color gearCol = flight.Gear.Down ? ViperTheme.HudGreen : ViperTheme.White;
            ViperTheme.ShadowText(new Rect(w - 220, h - 78, 180, 20), gearTxt, 12, gearCol, TextAnchor.UpperRight, true);
            if (flight.Brake)
                ViperTheme.ShadowText(new Rect(w - 220, h - 56, 180, 20), "AIR / WHEEL BRAKE", 12, ViperTheme.Gold, TextAnchor.UpperRight, true);

            // Optional F2 Phase-1 Telemetry Box
            if (showDiagnostics)
            {
                ViperTheme.Box(new Rect(20, 82, 655, 84), ViperTheme.Obsidian);
                ViperTheme.Box(new Rect(20, 82, 3, 84), ViperTheme.Gold);
                ViperTheme.Text(34, 88, 620, "FLIGHT TEST DIAGNOSTICS  [F2]", 13, ViperTheme.Gold, true);
                ViperTheme.Text(34, 112, 625, instrumentLine, 13, ViperTheme.White);
                ViperTheme.Text(34, 136, 625, configuration, 13, ViperTheme.White);
            }

            // Stall / Range / State Alerts
            string notice = "";
            if (game.State != GameState.Playing)
                notice = game.Message;
            else
            {
                if (flight.Stalled) notice = "STALL WARNING   ·   LOWER NOSE & ADD POWER";
                if (game.OutsideSeconds > 0f)
                    notice += $"   RETURN TO RANGE IN {Mathf.CeilToInt(game.returnTime - game.OutsideSeconds)}s";
            }
            if (!string.IsNullOrEmpty(notice))
            {
                ViperTheme.Box(new Rect(cx - 260, 74, 520, 34), new Color(0.15f, 0.03f, 0.03f, 0.88f));
                ViperTheme.Outline(new Rect(cx - 260, 74, 520, 34), ViperTheme.Danger, 1f);
                ViperTheme.Text(new Rect(cx - 250, 79, 500, 24), notice, 13, ViperTheme.White, TextAnchor.MiddleCenter, true);
            }

            // Bottom Center Radio Chatter Subtitles (like frame_05.5.png)
            if (mc != null && !string.IsNullOrEmpty(mc.RadioLine))
            {
                ViperTheme.Box(new Rect(cx - 320, h - 78, 640, 52), new Color(0.02f, 0.03f, 0.04f, 0.72f));
                ViperTheme.Text(new Rect(cx - 310, h - 74, 620, 18), mc.RadioSpeaker, 10, ViperTheme.Gold, TextAnchor.UpperCenter, true);
                ViperTheme.Text(new Rect(cx - 310, h - 56, 620, 26), $"\"{mc.RadioLine}\"", 13, ViperTheme.White, TextAnchor.UpperCenter);
            }
        }

        private static string BuildObjectiveBanner(MissionController mc)
        {
            if (mc == null) return "AIRBORNE EXERCISE";
            if (mc.ActiveGate != null && mc.ActiveGate.IsActive)
                return $"FLY TO WAYPOINT {mc.CheckpointsPassed + 1}/{mc.CheckpointsTotal}";
            if (mc.AirEnemiesTotal > mc.AirEnemiesDestroyed)
                return $"INTERCEPT HOSTILE AIRCRAFT ({mc.AirEnemiesDestroyed}/{mc.AirEnemiesTotal})";
            if (mc.RadarsTotal > mc.RadarsDestroyed)
                return $"DESTROY ENEMY RADARS ({mc.RadarsDestroyed}/{mc.RadarsTotal})";
            return mc.IsFreeFlight ? "FREE FLIGHT ACTIVE" : "MISSION OBJECTIVES COMPLETE";
        }

        private static void DrawPauseMenu(float w, float h, GameManager game)
        {
            ViperTheme.Box(new Rect(0, 0, w, h), new Color(0.01f, 0.015f, 0.025f, 0.68f));
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            Rect box = new Rect(cx - 180, cy - 155, 360, 310);
            ViperTheme.Box(box, ViperTheme.Obsidian);
            ViperTheme.Outline(box, ViperTheme.GoldDim, 1f);

            ViperTheme.Text(new Rect(box.x, box.y + 22, box.width, 30), "FLIGHT PAUSED", 22, ViperTheme.Gold, TextAnchor.UpperCenter, true);
            ViperTheme.Text(new Rect(box.x + 20, box.y + 56, box.width - 40, 24), game.Message, 12, ViperTheme.Muted, TextAnchor.UpperCenter);

            if (ViperTheme.Button(new Rect(box.x + 30, box.y + 98, 300, 44), "RESUME FLIGHT", true))
                game.TogglePause();

            float nextY = box.y + 154;
            MissionController mc = MissionController.Current;
            if (mc != null && mc.IsFreeFlight)
            {
                if (ViperTheme.Button(new Rect(box.x + 30, nextY, 300, 40), "FINISH & DEBRIEF"))
                    mc.FinishFreeFlightToResults();
                nextY += 50;
            }

            if (ViperTheme.Button(new Rect(box.x + 30, nextY, 300, 40), "RESTART SORTIE"))
                game.Restart();

            if (ViperTheme.Button(new Rect(box.x + 30, nextY + 50, 300, 40), "RETURN TO MAIN MENU"))
                game.ReturnToMenu();
        }
    }
}
