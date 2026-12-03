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
    }

    [Serializable]
    public sealed class WeightSessionResult
    {
        public string participantId, museumVisitId, mode;
        public int totalOrders, deliveries, scaleChecks;
        public float workingSeconds;
        public bool completed;
        public string completionStatus = "in_progress", experienceDifference = "미응답", experienceFeeling = "미응답", experienceMagnitude = "미응답", experienceNatural = "미응답", experienceBugLike = "미응답";
        public int productsInspected, totalLifts, resets;
        public List<WeightOrderResult> orders = new();
    }

    public static class WeightResults
    {
        static WeightSessionResult latest;
        public static WeightSessionResult Latest =>
            latest != null && latest.museumVisitId == Common.MuseumSession.VisitId ? latest : null;

        internal static void Publish(WeightSessionResult session) => latest = session;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => latest = null;
    }
}
