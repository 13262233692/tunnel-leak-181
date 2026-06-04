using UnityEngine;
using System;
using System.Collections.Generic;

namespace TunnelInspection
{
    [Serializable]
    public class DefectRecord
    {
        public string id;
        public DefectType defectType;
        public DefectSeverity trueSeverity;
        public DefectSeverity markedSeverity;
        public Vector3 position;
        public float distanceAlongTrack;
        public float angleOnSurface;
        public float size;
        public string description;
        public bool isMarked;
        public bool isCorrectlyIdentified;
        public float markedTimestamp;
        public Texture2D screenshot;
    }

    [Serializable]
    public class InspectionSession
    {
        public string sessionId;
        public System.DateTime startTime;
        public System.DateTime endTime;
        public float totalDistance;
        public List<DefectRecord> allDefects;
        public List<DefectRecord> markedDefects;
        public float totalScore;
        public float accuracyScore;
        public float completenessScore;
        public float timeScore;
        public int totalDefectsCount;
        public int correctlyMarkedCount;
        public int falsePositiveCount;
        public int missedCount;
        public float elapsedSeconds;

        public InspectionSession()
        {
            sessionId = Guid.NewGuid().ToString();
            startTime = System.DateTime.Now;
            allDefects = new List<DefectRecord>();
            markedDefects = new List<DefectRecord>();
        }
    }

    [Serializable]
    public class TunnelSegmentData
    {
        public int segmentIndex;
        public Vector3 startPosition;
        public Vector3 endPosition;
        public Quaternion startRotation;
        public Quaternion endRotation;
        public TunnelSegmentType segmentType;
        public List<DefectRecord> defects;
        public bool isInspected;

        public TunnelSegmentData()
        {
            defects = new List<DefectRecord>();
        }
    }

    [Serializable]
    public class TrainingConfig
    {
        public float tunnelLength = 200f;
        public int defectDensity = 15;
        public float timeLimit = GameConstants.INSPECTION_TIME_LIMIT;
        public bool showHints = false;
        public DifficultyLevel difficulty = DifficultyLevel.Normal;
    }

    public enum DifficultyLevel
    {
        Easy,
        Normal,
        Hard,
        Expert
    }
}
