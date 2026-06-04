using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class ConditionManager : MonoBehaviour
    {
        public static ConditionManager Instance { get; private set; }

        [Header("Current Condition")]
        public WorkingCondition currentCondition;
        public List<WorkingCondition> availableConditions;

        [Header("References")]
        public DefectGenerator defectGenerator;
        public TunnelEnvironment tunnelEnvironment;
        public HistoricalDataManager historicalDataManager;

        [Header("Rain Effect")]
        public ParticleSystem rainParticleSystem;
        public GameObject rainEffectPrefab;

        [Header("Vibration Effect")]
        public float vibrationIntensity = 0.1f;
        public float vibrationFrequency = 10f;
        public GameObject vibrationTarget;

        private bool isVibrationActive;
        private Vector3 vibrationTargetOriginalPos;
        private float vibrationTime;
        private ParticleSystem activeRainParticles;

        public System.Action<WorkingCondition> OnConditionChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeConditions();
        }

        private void InitializeConditions()
        {
            if (availableConditions == null)
                availableConditions = new List<WorkingCondition>();

            if (availableConditions.Count == 0)
            {
                availableConditions.Add(WorkingCondition.Normal());
                availableConditions.Add(WorkingCondition.RainySeason(15));
                availableConditions.Add(WorkingCondition.RainySeason(30));
                availableConditions.Add(WorkingCondition.TrainVibration(1.0f));
                availableConditions.Add(WorkingCondition.TrainVibration(2.0f));
                availableConditions.Add(WorkingCondition.CombinedStress(1.0f));
                availableConditions.Add(WorkingCondition.FreezeThaw(20));
            }

            if (currentCondition == null)
                currentCondition = availableConditions[0];
        }

        private void Start()
        {
            if (currentCondition != null)
                ApplyCondition(currentCondition);
        }

        private void Update()
        {
            if (isVibrationActive && vibrationTarget != null)
            {
                UpdateVibration();
            }
        }

        public void ApplyCondition(WorkingCondition condition)
        {
            if (condition == null) return;

            currentCondition = condition;

            ApplyConditionToDefects(condition);
            ApplyConditionToEnvironment(condition);
            ApplyVisualEffects(condition);

            OnConditionChanged?.Invoke(condition);

            Debug.Log($"[ConditionManager] 已应用工况: {condition.name} - {condition.description}");
        }

        public void ApplyConditionByType(WorkingConditionType type)
        {
            foreach (var cond in availableConditions)
            {
                if (cond.type == type)
                {
                    ApplyCondition(cond);
                    return;
                }
            }
            Debug.LogWarning($"[ConditionManager] 未找到工况类型: {type}");
        }

        public void ApplyConditionByName(string conditionName)
        {
            foreach (var cond in availableConditions)
            {
                if (cond.name == conditionName)
                {
                    ApplyCondition(cond);
                    return;
                }
            }
            Debug.LogWarning($"[ConditionManager] 未找到工况: {conditionName}");
        }

        private void ApplyConditionToDefects(WorkingCondition condition)
        {
            if (defectGenerator == null) return;

            foreach (var defect in defectGenerator.GeneratedDefects)
            {
                ApplyConditionToDefect(defect, condition);
            }

            foreach (var visualizer in defectGenerator.Visualizers)
            {
                if (visualizer.DefectData != null)
                {
                    UpdateDefectVisual(visualizer, condition);
                }
            }

            defectGenerator.crackWeight *= condition.crackOccurrenceMultiplier;
            defectGenerator.waterLeakageWeight *= condition.waterLeakageOccurrenceMultiplier;

            NormalizeWeights();
        }

        private void ApplyConditionToDefect(DefectRecord defect, WorkingCondition condition)
        {
            float multiplier = condition.GetMultiplierForDefectType(defect.defectType);

            float severityFloat = (int)defect.trueSeverity * multiplier;
            int newSeverity = Mathf.Min(4, Mathf.RoundToInt(severityFloat));
            defect.trueSeverity = (DefectSeverity)Mathf.Max(1, newSeverity);

            defect.size *= condition.crackSizeMultiplier;

            switch (defect.defectType)
            {
                case DefectType.WaterLeakage:
                    defect.size *= condition.waterLeakageSizeMultiplier;
                    defect.description = UpdateDescription(defect, condition);
                    break;
                case DefectType.Crack:
                    defect.size *= condition.crackSizeMultiplier;
                    defect.description = UpdateDescription(defect, condition);
                    break;
            }
        }

        private string UpdateDescription(DefectRecord defect, WorkingCondition condition)
        {
            string baseDesc = defect.description;
            string conditionSuffix = "";

            switch (condition.type)
            {
                case WorkingConditionType.RainySeason:
                    if (defect.defectType == DefectType.WaterLeakage)
                        conditionSuffix = " [雨季加重]";
                    break;
                case WorkingConditionType.TrainVibration:
                    if (defect.defectType == DefectType.Crack)
                        conditionSuffix = " [振动扩展]";
                    break;
                case WorkingConditionType.CombinedStress:
                    conditionSuffix = " [复合应力]";
                    break;
                case WorkingConditionType.FreezeThaw:
                    conditionSuffix = " [冻融循环]";
                    break;
            }

            return baseDesc + conditionSuffix;
        }

        private void UpdateDefectVisual(DefectVisualizer visualizer, WorkingCondition condition)
        {
            var data = visualizer.DefectData;

            visualizer.transform.localScale = Vector3.one * condition.GetMultiplierForDefectType(data.defectType);

            if (data.defectType == DefectType.WaterLeakage && condition.showRainEffect)
            {
                Transform particleTrans = visualizer.transform.Find("WaterDrip");
                if (particleTrans != null)
                {
                    var ps = particleTrans.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var emission = ps.emission;
                        emission.rateOverTime = new ParticleSystem.MinMaxCurve(
                            emission.rateOverTime.constantMin * condition.waterLeakageSeverityMultiplier,
                            emission.rateOverTime.constantMax * condition.waterLeakageSeverityMultiplier);
                    }
                }
            }

            if (data.defectType == DefectType.Crack && condition.showVibrationEffect)
            {
                visualizer.transform.localPosition += new Vector3(
                    Random.Range(-0.001f, 0.001f) * condition.crackSeverityMultiplier,
                    Random.Range(-0.001f, 0.001f) * condition.crackSeverityMultiplier,
                    0);
            }
        }

        private void NormalizeWeights()
        {
            if (defectGenerator == null) return;

            float total = defectGenerator.crackWeight + defectGenerator.waterLeakageWeight +
                         defectGenerator.spallingWeight + defectGenerator.corrosionWeight +
                         defectGenerator.deformationWeight + defectGenerator.jointDamageWeight;

            defectGenerator.crackWeight /= total;
            defectGenerator.waterLeakageWeight /= total;
            defectGenerator.spallingWeight /= total;
            defectGenerator.corrosionWeight /= total;
            defectGenerator.deformationWeight /= total;
            defectGenerator.jointDamageWeight /= total;
        }

        private void ApplyConditionToEnvironment(WorkingCondition condition)
        {
            if (tunnelEnvironment == null) return;

            RenderSettings.ambientIntensity *= condition.ambientLightIntensityMultiplier;
            tunnelEnvironment.SetFogDensity(tunnelEnvironment.fogDensity * condition.fogDensityMultiplier);

            Light[] lights = tunnelEnvironment.transform.GetComponentsInChildren<Light>();
            foreach (var light in lights)
            {
                light.intensity *= condition.ambientLightIntensityMultiplier;
            }
        }

        private void ApplyVisualEffects(WorkingCondition condition)
        {
            if (condition.showRainEffect)
            {
                StartRainEffect();
            }
            else
            {
                StopRainEffect();
            }

            if (condition.showVibrationEffect)
            {
                StartVibrationEffect();
            }
            else
            {
                StopVibrationEffect();
            }
        }

        private void StartRainEffect()
        {
            if (activeRainParticles != null) return;

            if (rainParticleSystem != null)
            {
                rainParticleSystem.Play();
                activeRainParticles = rainParticleSystem;
            }
            else if (rainEffectPrefab != null)
            {
                GameObject rainObj = Instantiate(rainEffectPrefab, transform);
                rainObj.transform.localPosition = new Vector3(0, 5f, 0);
                activeRainParticles = rainObj.GetComponent<ParticleSystem>();

                if (activeRainParticles == null)
                {
                    activeRainParticles = rainObj.AddComponent<ParticleSystem>();
                    var main = activeRainParticles.main;
                    main.maxParticles = 500;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
                    main.startColor = new Color(0.7f, 0.8f, 1f, 0.6f);
                    main.gravityModifier = 1.5f;

                    var shape = activeRainParticles.shape;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(8f, 1f, 200f);

                    var emission = activeRainParticles.emission;
                    emission.rateOverTime = 100;
                }
            }
        }

        private void StopRainEffect()
        {
            if (activeRainParticles != null)
            {
                activeRainParticles.Stop();
                Destroy(activeRainParticles.gameObject, 2f);
                activeRainParticles = null;
            }
        }

        private void StartVibrationEffect()
        {
            if (isVibrationActive) return;

            if (vibrationTarget != null)
            {
                vibrationTargetOriginalPos = vibrationTarget.transform.position;
            }
            isVibrationActive = true;
        }

        private void StopVibrationEffect()
        {
            isVibrationActive = false;

            if (vibrationTarget != null)
            {
                vibrationTarget.transform.position = vibrationTargetOriginalPos;
            }
        }

        private void UpdateVibration()
        {
            if (vibrationTarget == null || currentCondition == null) return;

            vibrationTime += Time.deltaTime;

            float intensity = vibrationIntensity * currentCondition.crackSizeMultiplier;
            float freq = vibrationFrequency;

            float xOffset = Mathf.Sin(vibrationTime * freq) * intensity;
            float yOffset = Mathf.Cos(vibrationTime * freq * 1.3f) * intensity * 0.5f;
            float zOffset = Mathf.Sin(vibrationTime * freq * 0.7f) * intensity * 0.3f;

            vibrationTarget.transform.position = vibrationTargetOriginalPos + new Vector3(xOffset, yOffset, zOffset);

            Light[] lights = FindObjectsOfType<Light>();
            foreach (var light in lights)
            {
                if (light.type == LightType.Spot)
                {
                    float flicker = 0.95f + Mathf.Sin(vibrationTime * 30f + light.GetInstanceID()) * 0.05f;
                    light.intensity = Mathf.Lerp(light.intensity, light.intensity * flicker, 0.1f);
                }
            }
        }

        public void ResetToNormal()
        {
            if (defectGenerator != null)
            {
                defectGenerator.crackWeight = 0.35f;
                defectGenerator.waterLeakageWeight = 0.25f;
                defectGenerator.spallingWeight = 0.2f;
                defectGenerator.corrosionWeight = 0.1f;
                defectGenerator.deformationWeight = 0.05f;
                defectGenerator.jointDamageWeight = 0.05f;
            }

            StopRainEffect();
            StopVibrationEffect();

            if (availableConditions.Count > 0)
            {
                ApplyCondition(availableConditions[0]);
            }
        }

        public List<WorkingCondition> GetAllConditions()
        {
            return new List<WorkingCondition>(availableConditions);
        }

        public string GetCurrentConditionSummary()
        {
            return currentCondition != null ? currentCondition.GetConditionSummary() : "无";
        }

        private void OnDestroy()
        {
            StopRainEffect();
            StopVibrationEffect();
        }
    }
}
