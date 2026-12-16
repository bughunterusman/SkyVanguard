using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyVanguard
{
    public enum TimeOfDayMode { Day, Golden, Sunset, Night }

    [Serializable]
    public sealed class MissionDefinition
    {
        public string id;
        public int number;
        public string title;
        public string subtitle;
        public string briefing;
        public string sceneName;
        public TimeOfDayMode timeOfDay;
        public bool airStart;
        public float timeLimitSeconds;
        public int checkpointCount;
        public int airEnemyCount;
        public int groundRadarCount;
        public bool requireLanding;
        public int rewardPoints;
        public string recommendedJet;
        public string areaLabel;
        public string weatherLabel;
    }

    public sealed class RunResults
    {
        public bool IsMission;
        public int MissionNumber;
        public string MissionId;
        public string MissionTitle;
        public string JetName;
        public string SceneName;
        public bool Passed;
        public string Reason;
        public float FlightSeconds;
        public int Score;
        public int CheckpointsPassed;
        public int CheckpointsTotal;
        public int AirEnemiesDestroyed;
        public int AirEnemiesTotal;
        public int RadarsDestroyed;
        public int RadarsTotal;
        public int Landings;
        public float LastSinkRate;
    }

    public static class GameSessionData
    {
        public static bool IsFreeFlight = false;
        public static bool FreeFlightAirStart = true;
        public static bool FreeFlightCombat = true;
        public static bool FlightAssist = true;
        public static string FreeFlightScene = "Desert";
        public static TimeOfDayMode FreeFlightTimeOfDay = TimeOfDayMode.Day;
        public static int SelectedMissionIndex = 0;
        public static string SelectedJetId = "f16c";
        public static RunResults LastResult;

        private static List<JetData> cachedJets;

        public static readonly MissionDefinition[] CampaignMissions =
        {
            new MissionDefinition
            {
                id = "m01_scramble",
                number = 1,
                title = "SCRAMBLE",
                subtitle = "ACT I  ·  FIRST INTERCEPT",
                briefing = "Bandit recon drones have breached the southern sector. Launch from desert airbase, climb through the tactical corridor, and splash both intruding targets.",
                sceneName = "Desert",
                timeOfDay = TimeOfDayMode.Day,
                airStart = false,
                timeLimitSeconds = 240f,
                checkpointCount = 3,
                airEnemyCount = 2,
                groundRadarCount = 0,
                requireLanding = false,
                rewardPoints = 1500,
                recommendedJet = "Kestrel F-16C",
                areaLabel = "Nellis Desert Range",
                weatherLabel = "Clear Visibility"
            },
            new MissionDefinition
            {
                id = "m02_valley_intercept",
                number = 2,
                title = "VALLEY INTERCEPT",
                subtitle = "ACT I  ·  AIR SUPERIORITY",
                briefing = "Hostile interceptors are patrolling the desert valley floor. Thread all four valley waypoints and neutralize every bandit aircraft before fuel reserve expires.",
                sceneName = "Desert",
                timeOfDay = TimeOfDayMode.Golden,
                airStart = true,
                timeLimitSeconds = 240f,
                checkpointCount = 4,
                airEnemyCount = 3,
                groundRadarCount = 0,
                requireLanding = false,
                rewardPoints = 2200,
                recommendedJet = "Hornet F/A-18E",
                areaLabel = "Mojave Corridor",
                weatherLabel = "High Desert Haze"
            },
            new MissionDefinition
            {
                id = "m03_desert_strike",
                number = 3,
                title = "RADAR STRIKE",
                subtitle = "ACT II  ·  SUPPRESSION",
                briefing = "Enemy early-warning radar sites lock down the ridge. Destroy all three radar installations and clear escorting fighters using guided missiles.",
                sceneName = "Desert",
                timeOfDay = TimeOfDayMode.Sunset,
                airStart = true,
                timeLimitSeconds = 270f,
                checkpointCount = 2,
                airEnemyCount = 2,
                groundRadarCount = 3,
                requireLanding = false,
                rewardPoints = 2800,
                recommendedJet = "Phantom F-35C",
                areaLabel = "Obsidian Ridge",
                weatherLabel = "Dusk Thermal"
            },
            new MissionDefinition
            {
                id = "m04_canyon_run",
                number = 4,
                title = "CANYON RUN",
                subtitle = "ACT II  ·  LOW-LEVEL STRIKE",
                briefing = "Fly below radar inside the Red Canyon gorge. Navigate five narrow canyon gates, knock out two SAM radars, and evade canyon wall collisions.",
                sceneName = "Canyon",
                timeOfDay = TimeOfDayMode.Golden,
                airStart = true,
                timeLimitSeconds = 240f,
                checkpointCount = 5,
                airEnemyCount = 1,
                groundRadarCount = 2,
                requireLanding = false,
                rewardPoints = 3400,
                recommendedJet = "Fulcrum MiG-29",
                areaLabel = "Red Rock Gorge",
                weatherLabel = "Crosswind Gusts"
            },
            new MissionDefinition
            {
                id = "m05_above_clouds",
                number = 5,
                title = "ABOVE THE CLOUDS",
                subtitle = "ACT III  ·  STRATOSPHERE DUEL",
                briefing = "Climb above the stratospheric cloud deck at 5,000+ ft and engage an elite four-ship bandit interceptor flight in high-G aerial combat.",
                sceneName = "HighAltitude",
                timeOfDay = TimeOfDayMode.Day,
                airStart = true,
                timeLimitSeconds = 270f,
                checkpointCount = 2,
                airEnemyCount = 4,
                groundRadarCount = 0,
                requireLanding = false,
                rewardPoints = 4000,
                recommendedJet = "Tomcat F-14D",
                areaLabel = "Upper Troposphere",
                weatherLabel = "Dense Cloud Deck"
            },
            new MissionDefinition
            {
                id = "m06_nightfall",
                number = 6,
                title = "NIGHTFALL RAID",
                subtitle = "ACT III  ·  FINAL OPERATION",
                briefing = "Midnight airbase strike. Eliminate the remaining radar network and defeat the Ace squadron under night skies, then clear the final exit corridor.",
                sceneName = "Desert",
                timeOfDay = TimeOfDayMode.Night,
                airStart = true,
                timeLimitSeconds = 300f,
                checkpointCount = 3,
                airEnemyCount = 4,
                groundRadarCount = 3,
                requireLanding = false,
                rewardPoints = 5000,
                recommendedJet = "Felon Su-57",
                areaLabel = "Nellis Night Sector",
                weatherLabel = "Night Operations"
            }
        };

        public static IReadOnlyList<JetData> GetAllJets()
        {
            if (cachedJets != null && cachedJets.Count > 0) return cachedJets;
            var loaded = Resources.LoadAll<JetData>("Jets");
            cachedJets = new List<JetData>();
            if (loaded != null) cachedJets.AddRange(loaded);
            cachedJets.Sort((a, b) => GetJetSortOrder(a.jetId).CompareTo(GetJetSortOrder(b.jetId)));
            return cachedJets;
        }

        private static int GetJetSortOrder(string id)
        {
            return id switch
            {
                "f16c" => 0,
                "f35c" => 1,
                "fa18e" => 2,
                "f14d" => 3,
                "mig29" => 4,
                "su57" => 5,
                _ => 99
            };
        }

        public static JetData GetSelectedJet()
        {
            var jets = GetAllJets();
            string saved = string.IsNullOrEmpty(SelectedJetId)
                ? PlayerPrefs.GetString("SV_SelectedJet", "f16c")
                : SelectedJetId;
            SelectedJetId = saved;
            for (int i = 0; i < jets.Count; i++)
                if (jets[i].jetId == saved) return jets[i];
            return jets.Count > 0 ? jets[0] : null;
        }

        public static void SelectJet(string jetId)
        {
            SelectedJetId = jetId;
            PlayerPrefs.SetString("SV_SelectedJet", jetId);
            PlayerPrefs.Save();
        }

        public static MissionDefinition ActiveMission =>
            CampaignMissions[Mathf.Clamp(SelectedMissionIndex, 0, CampaignMissions.Length - 1)];

        public static string ActiveSceneName => IsFreeFlight ? FreeFlightScene : ActiveMission.sceneName;

        public static TimeOfDayMode ActiveTimeOfDay => IsFreeFlight ? FreeFlightTimeOfDay : ActiveMission.timeOfDay;

        public static bool ActiveAirStart => IsFreeFlight ? FreeFlightAirStart : ActiveMission.airStart;

        public static void RecordRunResult(RunResults result)
        {
            LastResult = result;
            if (!result.IsMission || string.IsNullOrEmpty(result.MissionId)) return;

            int best = PlayerPrefs.GetInt("SV_Best_" + result.MissionId, 0);
            if (result.Score > best)
                PlayerPrefs.SetInt("SV_Best_" + result.MissionId, result.Score);

            if (result.Passed)
                PlayerPrefs.SetInt("SV_Cleared_" + result.MissionId, 1);

            int total = PlayerPrefs.GetInt("SV_CareerScore", 0) + result.Score;
            PlayerPrefs.SetInt("SV_CareerScore", total);
            PlayerPrefs.Save();
        }

        public static bool IsMissionCleared(string missionId) =>
            PlayerPrefs.GetInt("SV_Cleared_" + missionId, 0) == 1;

        public static int GetMissionBestScore(string missionId) =>
            PlayerPrefs.GetInt("SV_Best_" + missionId, 0);

        public static int GetClearedCount()
        {
            int count = 0;
            foreach (var m in CampaignMissions)
                if (IsMissionCleared(m.id)) count++;
            return count;
        }

        public static int GetCareerScore() => PlayerPrefs.GetInt("SV_CareerScore", 0);

        public static string GetPilotRank()
        {
            int cleared = GetClearedCount();
            if (cleared >= 6) return "VANGUARD ACE";
            if (cleared >= 4) return "SQUADRON LEAD";
            if (cleared >= 2) return "FLIGHT LIEUTENANT";
            if (cleared >= 1) return "WINGMAN";
            return "CADET";
        }
    }
}
