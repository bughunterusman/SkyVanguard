using UnityEngine;

namespace SkyVanguard
{
    [RequireComponent(typeof(FlightController), typeof(AudioSource))]
    public sealed class FlightReadout : MonoBehaviour
    {
        [Min(0)] public float greyoutThreshold = 7f, greyoutDelay = 4f;
        public AudioClip gearMotor;
        private FlightController flight;
        private AudioSource warningTone;
        private float highGTime, nextSample;
        private string instrumentLine = "", configuration = "";
        private GUIStyle text, heading;
        private static readonly Color Ink = new Color(0.043f, 0.059f, 0.078f, 0.92f);
        private static readonly Color Amber = new Color(1f, 0.70f, 0.28f);

        private void Awake()
        {
            flight = GetComponent<FlightController>();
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
            warningTone.Stop();
        }

        private void GearSound() => warningTone.PlayOneShot(gearMotor);

        private void SetTone(bool on)
        {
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

        private static void Fill(Rect area, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnGUI()
        {
            GameManager game = GameManager.Current;
            if (game == null || Event.current.type != EventType.Repaint) return;
            if (text == null)
            {
                text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                text.normal.textColor = new Color(0.91f, 0.93f, 0.95f);
                heading = new GUIStyle(text) { fontStyle = FontStyle.Bold };
                heading.normal.textColor = Amber;
            }
            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 860f, Screen.height / 500f);
            scale = Mathf.Min(scale, 1.6f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale, height = Screen.height / scale;
            if (highGTime >= greyoutDelay)
            {
                float edge = height * 0.09f;
                Color shade = new Color(0f, 0f, 0f, 0.48f);
                Fill(new Rect(0, 0, width, edge), shade);
                Fill(new Rect(0, height - edge, width, edge), shade);
                Fill(new Rect(0, edge, edge, height - 2 * edge), shade);
                Fill(new Rect(width - edge, edge, edge, height - 2 * edge), shade);
            }
            Fill(new Rect(16, 16, 655, 86), Ink);
            Fill(new Rect(16, 16, 3, 86), Amber);
            GUI.Label(new Rect(32, 21, 620, 22), "KESTREL    /    FLIGHT TEST", heading);
            GUI.Label(new Rect(32, 47, 625, 22), instrumentLine, text);
            GUI.Label(new Rect(32, 71, 625, 22), configuration, text);
            string notice = "";
            if (game.State != GameState.Playing)
                notice = game.Message + (game.State == GameState.Paused
                    ? "     Esc / Start to resume     R / D-pad up to restart"
                    : "     R / D-pad up to restart");
            else
            {
                if (flight.Stalled) notice = "STALL   Lower the nose and add power.    ";
                if (game.OutsideSeconds > 0f)
                    notice += $"RETURN TO RANGE   {Mathf.CeilToInt(game.returnTime - game.OutsideSeconds)} s";
            }
            if (notice.Length > 0)
            {
                Fill(new Rect(16, 108, 705, 32), Ink);
                GUI.Label(new Rect(32, 113, 680, 22), notice, heading);
            }
            GUI.matrix = oldMatrix;
        }
    }
}
