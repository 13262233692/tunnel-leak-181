using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class DefectGenerator : MonoBehaviour
    {
        [Header("Generation Parameters")]
        public int defectDensity = 15;
        public float minDistanceBetweenDefects = 3f;
        public bool generateOnStart = true;

        [Header("Type Weights (0-1)")]
        [Range(0f, 1f)] public float crackWeight = 0.35f;
        [Range(0f, 1f)] public float waterLeakageWeight = 0.25f;
        [Range(0f, 1f)] public float spallingWeight = 0.2f;
        [Range(0f, 1f)] public float corrosionWeight = 0.1f;
        [Range(0f, 1f)] public float deformationWeight = 0.05f;
        [Range(0f, 1f)] public float jointDamageWeight = 0.05f;

        [Header("Severity Distribution")]
        [Range(0f, 1f)] public float minorChance = 0.3f;
        [Range(0f, 1f)] public float moderateChance = 0.35f;
        [Range(0f, 1f)] public float severeChance = 0.25f;
        [Range(0f, 1f)] public float criticalChance = 0.1f;

        [Header("Visual Prefab")]
        public GameObject defectVisualizerPrefab;

        [Header("References")]
        public TunnelGenerator tunnelGenerator;
        public TrackSystem trackSystem;

        private List<DefectRecord> generatedDefects = new List<DefectRecord>();
        private List<DefectVisualizer> visualizers = new List<DefectVisualizer>();
        private int defectIdCounter;

        public List<DefectRecord> GeneratedDefects => generatedDefects;
        public List<DefectVisualizer> Visualizers => visualizers;
        public int TotalDefectCount => generatedDefects.Count;

        private void Start()
        {
            if (generateOnStart && tunnelGenerator != null && trackSystem != null)
                GenerateDefects();
        }

        public void GenerateDefects()
        {
            ClearDefects();

            float tunnelLength = tunnelGenerator.TotalLength;
            int totalDefects = Mathf.RoundToInt(defectDensity * tunnelLength / 100f);

            List<float> usedDistances = new List<float>();

            for (int i = 0; i < totalDefects; i++)
            {
                float distance;
                int attempts = 0;
                bool validPosition = false;

                do
                {
                    distance = Random.Range(5f, tunnelLength - 5f);
                    validPosition = true;

                    foreach (float used in usedDistances)
                    {
                        if (Mathf.Abs(distance - used) < minDistanceBetweenDefects)
                        {
                            validPosition = false;
                            break;
                        }
                    }
                    attempts++;
                } while (!validPosition && attempts < 50);

                if (!validPosition) continue;
                usedDistances.Add(distance);

                DefectType type = SelectDefectType();
                DefectSeverity severity = SelectSeverity();
                float angle = SelectSurfaceAngle(type);
                float size = CalculateDefectSize(type, severity);

                DefectRecord record = new DefectRecord
                {
                    id = $"DEF_{defectIdCounter++:D4}",
                    defectType = type,
                    trueSeverity = severity,
                    markedSeverity = DefectSeverity.None,
                    position = trackSystem.GetPositionAtDistance(distance),
                    distanceAlongTrack = distance,
                    angleOnSurface = angle,
                    size = size,
                    description = GenerateDescription(type, severity),
                    isMarked = false,
                    isCorrectlyIdentified = false
                };

                generatedDefects.Add(record);
                CreateDefectVisual(record);
            }

            generatedDefects.Sort((a, b) => a.distanceAlongTrack.CompareTo(b.distanceAlongTrack));
        }

        private DefectType SelectDefectType()
        {
            float totalWeight = crackWeight + waterLeakageWeight + spallingWeight +
                               corrosionWeight + deformationWeight + jointDamageWeight;
            float random = Random.Range(0f, totalWeight);

            float cumulative = 0f;
            cumulative += crackWeight;
            if (random <= cumulative) return DefectType.Crack;

            cumulative += waterLeakageWeight;
            if (random <= cumulative) return DefectType.WaterLeakage;

            cumulative += spallingWeight;
            if (random <= cumulative) return DefectType.Spalling;

            cumulative += corrosionWeight;
            if (random <= cumulative) return DefectType.Corrosion;

            cumulative += deformationWeight;
            if (random <= cumulative) return DefectType.Deformation;

            return DefectType.JointDamage;
        }

        private DefectSeverity SelectSeverity()
        {
            float total = minorChance + moderateChance + severeChance + criticalChance;
            float random = Random.Range(0f, total);

            float cumulative = minorChance;
            if (random <= cumulative) return DefectSeverity.Minor;

            cumulative += moderateChance;
            if (random <= cumulative) return DefectSeverity.Moderate;

            cumulative += severeChance;
            if (random <= cumulative) return DefectSeverity.Severe;

            return DefectSeverity.Critical;
        }

        private float SelectSurfaceAngle(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack:
                    return Random.Range(Mathf.PI * 0.2f, Mathf.PI * 0.8f);
                case DefectType.WaterLeakage:
                    return Random.Range(Mathf.PI * 0.3f, Mathf.PI * 0.9f);
                case DefectType.Spalling:
                    return Random.Range(Mathf.PI * 0.1f, Mathf.PI * 0.7f);
                case DefectType.Corrosion:
                    return Random.Range(Mathf.PI * 0.05f, Mathf.PI * 0.5f);
                case DefectType.Deformation:
                    return Random.Range(Mathf.PI * 0.3f, Mathf.PI * 0.7f);
                case DefectType.JointDamage:
                    return Random.Range(Mathf.PI * 0.1f, Mathf.PI * 0.5f);
                default:
                    return Random.Range(0f, Mathf.PI);
            }
        }

        private float CalculateDefectSize(DefectType type, DefectSeverity severity)
        {
            float baseSize = 0f;
            switch (type)
            {
                case DefectType.Crack: baseSize = 0.5f; break;
                case DefectType.WaterLeakage: baseSize = 0.4f; break;
                case DefectType.Spalling: baseSize = 0.6f; break;
                case DefectType.Corrosion: baseSize = 0.5f; break;
                case DefectType.Deformation: baseSize = 0.8f; break;
                case DefectType.JointDamage: baseSize = 0.4f; break;
            }

            float severityMultiplier = 1f + ((int)severity - 1) * 0.5f;
            return baseSize * severityMultiplier * Random.Range(0.7f, 1.3f);
        }

        private string GenerateDescription(DefectType type, DefectSeverity severity)
        {
            string typeStr = GetTypeDescription(type);
            string severityStr = severity.ToString();
            string location = "隧道壁面";

            if (type == DefectType.WaterLeakage)
                location = "隧道拱部";
            else if (type == DefectType.JointDamage)
                location = "管片接缝处";

            return $"{location}发现{severityStr}等级{typeStr}";
        }

        private string GetTypeDescription(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack: return "裂缝";
                case DefectType.WaterLeakage: return "渗水";
                case DefectType.Spalling: return "剥落";
                case DefectType.Corrosion: return "腐蚀";
                case DefectType.Deformation: return "变形";
                case DefectType.JointDamage: return "接缝损坏";
                default: return "未知病害";
            }
        }

        private void CreateDefectVisual(DefectRecord record)
        {
            GameObject obj;
            if (defectVisualizerPrefab != null)
            {
                obj = Instantiate(defectVisualizerPrefab, transform);
            }
            else
            {
                obj = new GameObject($"Defect_{record.id}");
                obj.transform.SetParent(transform);
                obj.AddComponent<DefectVisualizer>();
            }

            DefectVisualizer visualizer = obj.GetComponent<DefectVisualizer>();
            visualizer.Initialize(record, tunnelGenerator, trackSystem);
            visualizers.Add(visualizer);
        }

        public DefectVisualizer GetNearestDefect(Vector3 position, float maxRange)
        {
            DefectVisualizer nearest = null;
            float nearestDist = maxRange * maxRange;

            foreach (var viz in visualizers)
            {
                if (viz.DefectData.isMarked) continue;

                float dist = (viz.transform.position - position).sqrMagnitude;
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = viz;
                }
            }

            return nearest;
        }

        public List<DefectVisualizer> GetDefectsInRange(Vector3 position, float range)
        {
            List<DefectVisualizer> result = new List<DefectVisualizer>();
            float rangeSq = range * range;

            foreach (var viz in visualizers)
            {
                float dist = (viz.transform.position - position).sqrMagnitude;
                if (dist <= rangeSq)
                    result.Add(viz);
            }

            return result;
        }

        public List<DefectVisualizer> GetDefectsInView(Vector3 position, Vector3 forward, float viewAngle, float maxRange)
        {
            List<DefectVisualizer> result = new List<DefectVisualizer>();
            float cosAngle = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);
            float rangeSq = maxRange * maxRange;

            foreach (var viz in visualizers)
            {
                Vector3 toDefect = viz.transform.position - position;
                float distSq = toDefect.sqrMagnitude;
                if (distSq > rangeSq) continue;

                float dot = Vector3.Dot(forward, toDefect.normalized);
                if (dot >= cosAngle)
                    result.Add(viz);
            }

            return result;
        }

        public void ClearDefects()
        {
            foreach (var viz in visualizers)
            {
                if (viz != null) Destroy(viz.gameObject);
            }
            visualizers.Clear();
            generatedDefects.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        public void ClearGeneratedDefects()
        {
            ClearDefects();
        }

        public Dictionary<DefectType, int> GetDefectTypeCounts()
        {
            Dictionary<DefectType, int> counts = new Dictionary<DefectType, int>();
            foreach (var defect in generatedDefects)
            {
                if (!counts.ContainsKey(defect.defectType))
                    counts[defect.defectType] = 0;
                counts[defect.defectType]++;
            }
            return counts;
        }

        public Dictionary<DefectSeverity, int> GetSeverityCounts()
        {
            Dictionary<DefectSeverity, int> counts = new Dictionary<DefectSeverity, int>();
            foreach (var defect in generatedDefects)
            {
                if (!counts.ContainsKey(defect.trueSeverity))
                    counts[defect.trueSeverity] = 0;
                counts[defect.trueSeverity]++;
            }
            return counts;
        }
    }
}
