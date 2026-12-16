using System;
using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    [Serializable]
    public struct WeightProductResult
    {
        public string objectId;
        public WeightProductType objectCondition;
        public float movementRatio;
        public int assignedWeightUnit, grabCount, liftCount;
        public Vector3 spawnPosition;
        public float rawHandDisplacement, objectDisplacement, maxHandGap, heldSeconds;
        public bool trackingValid;
        public string label, condition;
        public bool inspected;
        public int gainLimitHits, resetCount;
        public string profile, weightClass;
        public float handPath, objectPath, liftSeconds, twoHandSeconds, dragDistance;
        public bool twoHanded;
        public bool hasObservationSettings, useGravity, kinematic;
        public int validLiftCount;
        public float mass, liftResistance, followSpeed, inertia, hapticAmplitude, impactPitch;
        public Vector3 sceneGravity;
    }

    [Serializable]
    public sealed class WeightOrderResult
    {
        public string participantId, orderId, firstSelectedObject;
        public string[] initialPlacement, firstSortOrder, finalSortOrder, deliveredObjectIds;
        public WeightProductResult[] products;
        public float decisionTime, orderSeconds;
        public int scaleCheckCount, sortingCheckCount;
        public bool orderCompleted, interrupted;
        public string stage;
        public string[] selectedProducts, perceivedOrder;
        public float[] selectedGains, perceivedOrderGains;
        public float inspectionSeconds;
        public int resetCount;
        public string firstConfirmedProduct;
        public bool hasActiveDecisionTime;
        public float activeDecisionSeconds;
        // ROUND 방식 (알고 있는 것 vs 직접 느낀 것)
        public int round;
        public string title;
        public string[] productSpecs;          // "A|큰 나무 상자|wood|0.22m|WP_R1_LargeWood|gain0.95"
        public bool hasInitialChoice;
        public string initialChoice, initialLabel, finalChoice, finalLabel;
        public bool changedChoice;
        public float initialSeconds = -1f, compareSeconds = -1f;
    }

    [Serializable]
    public sealed class WeightSessionResult
    {
        public string participantId, museumVisitId, mode;
        public int totalOrders, deliveries, scaleChecks;
        public float workingSeconds, activeWorkSeconds;
        public bool hasActiveWorkTime;
        public bool completed;
        public string completionStatus = "in_progress", experienceDifference = "미응답", experienceFeeling = "미응답", experienceMagnitude = "미응답", experienceNatural = "미응답", experienceBugLike = "미응답", trustBasis = "미응답";
        public int productsInspected, totalLifts, resets;
        public List<WeightOrderResult> orders = new();
    }

    public static class WeightResults
    {
        static WeightSessionResult latest;
        public static WeightSessionResult Latest =>
            latest != null && latest.museumVisitId == Common.MuseumSession.VisitId ? latest : null;

        public const string ObservationKey = "Weight.observation";

        public static WeightSessionResult ReadObservation()
        {
            if (Latest is { orders: { Count: > 0 } }) return Latest;
            string saved = Common.MuseumSession.Record(ObservationKey);
            if (string.IsNullOrEmpty(saved)) return null;
            try
            {
                var result = JsonUtility.FromJson<WeightSessionResult>(saved);
                return result != null && result.museumVisitId == Common.MuseumSession.VisitId ? result : null;
            }
            catch (ArgumentException) { return null; }
        }

        internal static void Publish(WeightSessionResult session) => latest = session;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => latest = null;
    }
}
