using System;
using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public enum WeightChoice { None, Left, Similar, Right }

    [Serializable]
    public struct WeightCubeResult
    {
        public bool present;
        public float verticalRatio;
        public int grabs;
        public float peakHandLiftMeters;
        public float peakCubeLiftMeters;

        public WeightCubeResult(WeightCube cube)
        {
            present = cube != null;
            verticalRatio = present ? cube.verticalRatio : 0;
            grabs = present ? cube.GrabCount : 0;
            peakHandLiftMeters = present ? cube.PeakHandLift : 0;
            peakCubeLiftMeters = present ? cube.PeakCubeLift : 0;
        }
    }

    [Serializable]
    public struct WeightStageResult
    {
        public string museumVisitId;
        public string runId;
        public int stage;
        public WeightCubeResult left;
        public WeightCubeResult right;
        public WeightChoice prediction;
        public WeightChoice choice;
        public int confidence;
        public float predictionSeconds;
        public float decisionSeconds;
    }

    // Gallery-to-Truth-Room API for the current museum visit. CSV retains previous runs.
    public static class WeightResults
    {
        static readonly List<WeightStageResult> stages = new();
        static readonly IReadOnlyList<WeightStageResult> view = stages.AsReadOnly();
        static string visitId;

        public static IReadOnlyList<WeightStageResult> Stages
        {
            get { SyncVisit(); return view; }
        }

        public static bool TryGetFinal(out WeightStageResult result)
        {
            SyncVisit();
            if (stages.Count > 0 && stages[stages.Count - 1].stage == 3)
            {
                result = stages[stages.Count - 1];
                return true;
            }
            result = default;
            return false;
        }

        internal static void BeginRun()
        {
            visitId = Common.MuseumSession.VisitId;
            stages.Clear();
        }

        internal static void Store(WeightStageResult result) => stages.Add(result);

        static void SyncVisit()
        {
            if (visitId != Common.MuseumSession.VisitId) BeginRun();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => BeginRun();
    }
}
