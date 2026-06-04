using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public enum WorkingConditionType
    {
        Normal,
        RainySeason,
        TrainVibration,
        CombinedStress,
        FreezeThaw,
        Construction,
    }

    [System.Serializable]
    public class WorkingCondition
    {
        public string id;
        public string name;
        public string description;
        public WorkingConditionType type;

        [Header("Water Leakage Multipliers")]
        public float waterLeakageSeverityMultiplier = 1.0f;
        public float waterLeakageSizeMultiplier = 1.0f;
        public float waterLeakageOccurrenceMultiplier = 1.0f;

        [Header("Crack Multipliers")]
        public float crackSeverityMultiplier = 1.0f;
        public float crackSizeMultiplier = 1.0f;
        public float crackOccurrenceMultiplier = 1.0f;

        [Header("Other Multipliers")]
        public float spallingMultiplier = 1.0f;

        public float corrosionMultiplier = 1.0f;

        public float deformationMultiplier = 1.0f;

        public float jointDamageMultiplier = 1.0f;

        [Header("Visual Effects")]
        public bool showRainEffect = false;
        public bool showVibrationEffect = false;
        public float ambientLightIntensityMultiplier = 1.0f;

        public float fogDensityMultiplier = 1.0f;

        [Header("Historical Data")]
        public float conditionDurationDays = 30;

        public System.DateTime simulationDate;

        public WorkingCondition()
        {
            id = System.Guid.NewGuid().ToString();
            name = "Normal";
            description = "Normal conditions";
            type = WorkingConditionType.Normal;
            simulationDate = System.DateTime.Now;
        }

        public static WorkingCondition Normal()
        {
            return new WorkingCondition
            {
                id = System.Guid.NewGuid().ToString(),
                name = "正常工况",
                description = "日常运营条件",
                type = WorkingConditionType.Normal,
                waterLeakageSeverityMultiplier = 1.0f,
                waterLeakageSizeMultiplier = 1.0f,
                waterLeakageOccurrenceMultiplier = 1.0f,
                crackSeverityMultiplier = 1.0f,
                crackSizeMultiplier = 1.0f,
                crackOccurrenceMultiplier = 1.0f,
                spallingMultiplier = 1.0f,
                corrosionMultiplier = 1.0f,
                deformationMultiplier = 1.0f,
                jointDamageMultiplier = 1.0f,
                showRainEffect = false,
                showVibrationEffect = false,
                ambientLightIntensityMultiplier = 1.0f,
                fogDensityMultiplier = 1.0f,
                conditionDurationDays = 0,
                simulationDate = System.DateTime.Now
            };
        }

        public static WorkingCondition RainySeason(int severityDays = 15)
        {
            return new WorkingCondition
            {
                id = System.Guid.NewGuid().ToString(),
                name = "雨季工况",
                description = "连续降雨导致地下水位升高，渗水病害加重",
                type = WorkingConditionType.RainySeason,
                waterLeakageSeverityMultiplier = 1.8f,
                waterLeakageSizeMultiplier = 1.5f,
                waterLeakageOccurrenceMultiplier = 2.0f,
                crackSeverityMultiplier = 1.2f,
                crackSizeMultiplier = 1.1f,
                crackOccurrenceMultiplier = 1.0f,
                spallingMultiplier = 1.0f,
                corrosionMultiplier = 1.3f,
                deformationMultiplier = 1.0f,
                jointDamageMultiplier = 1.2f,
                showRainEffect = true,
                showVibrationEffect = false,
                ambientLightIntensityMultiplier = 0.85f,
                fogDensityMultiplier = 1.3f,
                conditionDurationDays = severityDays,
                simulationDate = System.DateTime.Now.AddDays(-severityDays)
            };
        }

        public static WorkingCondition TrainVibration(float intensity = 1.0f)
        {
            return new WorkingCondition
            {
                id = System.Guid.NewGuid().ToString(),
                name = "列车振动工况",
                description = "长期列车振动导致裂缝扩展，结构疲劳",
                type = WorkingConditionType.TrainVibration,
                waterLeakageSeverityMultiplier = 1.1f,
                waterLeakageSizeMultiplier = 1.0f,
                waterLeakageOccurrenceMultiplier = 1.0f,
                crackSeverityMultiplier = 1.5f * intensity,
                crackSizeMultiplier = 1.4f * intensity,
                crackOccurrenceMultiplier = 1.8f * intensity,
                spallingMultiplier = 1.3f * intensity,
                corrosionMultiplier = 1.0f,
                deformationMultiplier = 1.2f * intensity,
                jointDamageMultiplier = 1.4f * intensity,
                showRainEffect = false,
                showVibrationEffect = true,
                ambientLightIntensityMultiplier = 1.0f,
                fogDensityMultiplier = 1.0f,
                conditionDurationDays = (int)(365 * intensity),
                simulationDate = System.DateTime.Now.AddYears(-(int)intensity)
            };
        }

        public static WorkingCondition CombinedStress(float intensity = 1.0f)
        {
            return new WorkingCondition
            {
                id = System.Guid.NewGuid().ToString(),
                name = "复合应力工况",
                description = "多雨加列车振动的复合作用",
                type = WorkingConditionType.CombinedStress,
                waterLeakageSeverityMultiplier = 2.0f * intensity,
                waterLeakageSizeMultiplier = 1.8f * intensity,
                waterLeakageOccurrenceMultiplier = 2.5f * intensity,
                crackSeverityMultiplier = 1.8f * intensity,
                crackSizeMultiplier = 1.6f * intensity,
                crackOccurrenceMultiplier = 2.2f * intensity,
                spallingMultiplier = 1.5f * intensity,
                corrosionMultiplier = 1.4f * intensity,
                deformationMultiplier = 1.4f * intensity,
                jointDamageMultiplier = 1.6f * intensity,
                showRainEffect = true,
                showVibrationEffect = true,
                ambientLightIntensityMultiplier = 0.8f,
                fogDensityMultiplier = 1.4f,
                conditionDurationDays = (int)(365 * intensity * 0.5f),
                simulationDate = System.DateTime.Now.AddYears(-(int)intensity)
            };
        }

        public static WorkingCondition FreezeThaw(int cycles = 10)
        {
            return new WorkingCondition
            {
                id = System.Guid.NewGuid().ToString(),
                name = "冻融循环工况",
                description = "温度交变导致材料劣化",
                type = WorkingConditionType.FreezeThaw,
                waterLeakageSeverityMultiplier = 1.4f,
                waterLeakageSizeMultiplier = 1.3f,
                waterLeakageOccurrenceMultiplier = 1.3f,
                crackSeverityMultiplier = 1.6f,
                crackSizeMultiplier = 1.5f,
                crackOccurrenceMultiplier = 1.5f,
                spallingMultiplier = 1.8f,
                corrosionMultiplier = 1.2f,
                deformationMultiplier = 1.3f,
                jointDamageMultiplier = 1.5f,
                showRainEffect = false,
                showVibrationEffect = true,
                ambientLightIntensityMultiplier = 1.0f,
                fogDensityMultiplier = 1.1f,
                conditionDurationDays = cycles * 3,
                simulationDate = System.DateTime.Now.AddMonths(-cycles)
            };
        }

        public float GetMultiplierForDefectType(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack: return crackSeverityMultiplier;
                case DefectType.WaterLeakage: return waterLeakageSeverityMultiplier;
                case DefectType.Spalling: return spallingMultiplier;
                case DefectType.Corrosion: return corrosionMultiplier;
                case DefectType.Deformation: return deformationMultiplier;
                case DefectType.JointDamage: return jointDamageMultiplier;
                default: return 1.0f;
            }
        }

        public float GetOccurrenceMultiplier(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack: return crackOccurrenceMultiplier;
                case DefectType.WaterLeakage: return waterLeakageOccurrenceMultiplier;
                default: return 1.0f;
            }
        }

        public string GetConditionSummary()
        {
            return $"{name} ({conditionDurationDays}天)";
        }
    }
}
