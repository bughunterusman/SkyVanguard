using UnityEngine;

namespace SkyVanguard
{
    [CreateAssetMenu(menuName = "Sky Vanguard/Jet", fileName = "Kestrel")]
    public sealed class JetData : ScriptableObject
    {
        [Header("Hangar")]
        public string jetId = "f16c";
        public string displayName = "Kestrel F-16C";
        public string roleTag = "LIGHT MULTI-ROLE FIGHTER";
        [TextArea(2, 3)] public string description = "Agile single-seat multi-role fighter with crisp roll response and forgiving stall recovery.";
        public GameObject prefab;
        public bool twinExhaust = false;
        public bool cantedTwinTails = false;
        public bool sweptForwardStrake = false;
        public Color hullTint = new Color(0.55f, 0.62f, 0.66f);
        public Color accentTint = new Color(1f, 0.68f, 0.29f);
        [Range(1, 10)] public int speedStat = 7, accelerationStat = 7, turnStat = 7, rollStat = 7, armourStat = 7;
        [Min(0)] public int unlockMission = 0;
        [Min(1)] public float maxHealth = 100f;

        [Header("Armament")]
        [Min(0)] public int cannonAmmo = 480;
        [Min(0)] public int missileCount = 6;

        [Header("Airframe and engine (SI units)")]
        [Min(1)] public float mass = 9000f;
        [Min(1)] public float maxThrust = 80000f, afterburnerThrust = 125000f;
        [Min(1)] public float wingArea = 28f, maxSpeed = 400f;
        [Min(0.01f)] public float throttleChangePerSecond = 0.35f;
        [Min(0.01f)] public float seaLevelDensity = 1.225f, densityScaleHeight = 8500f;

        [Header("Aerodynamics")]
        public AnimationCurve liftCurve = new AnimationCurve(
            new Keyframe(-90f, 0f), new Keyframe(-10f, -0.5f), new Keyframe(0f, 0.1f),
            new Keyframe(15f, 1.2f), new Keyframe(20f, 1.35f), new Keyframe(30f, 0.7f),
            new Keyframe(90f, 0f));
        [Min(0)] public float baseDrag = 0.02f, inducedDrag = 0.1f;
        [Min(0)] public float gearDrag = 0.025f, brakeDrag = 0.10f, sideForceCoefficient = 0.9f;
        [Min(1)] public float stallSpeed = 70f, recoverySpeed = 78f, rotationSpeed = 85f;
        [Range(1, 80)] public float stallAngle = 24f, recoveryAngle = 16f;
        [Min(0)] public float stallDropRate = 18f;
        [Range(0, 1)] public float stalledAuthority = 0.25f;
        [Min(1)] public float bestTurnMin = 150f, bestTurnMax = 220f;
        [Range(0, 1)] public float lowSpeedAuthority = 0.28f, topSpeedAuthority = 0.42f;
        [Range(1, 15)] public float gLimit = 9f;

        [Header("Body rates (degrees per second)")]
        [Min(1)] public float pitchRate = 60f, rollRate = 180f, yawRate = 20f;
        [Min(0.04f)] public float rateResponseSeconds = 0.16f;
    }
}
