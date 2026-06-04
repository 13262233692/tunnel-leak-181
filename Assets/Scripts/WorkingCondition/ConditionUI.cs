using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class ConditionUI : MonoBehaviour
    {
        public static ConditionUI Instance { get; private set; }

        [Header("Main Panel")]
        public GameObject conditionPanel;
        public Button toggleButton;
        public Button closeButton;
        public Text currentConditionText;
        public Text conditionDescriptionText;

        [Header("Condition List")]
        public Transform conditionListContent;
        public GameObject conditionItemPrefab;

        [Header("Condition Settings")]
        public Slider rainyDaysSlider;
        public Text rainyDaysValueText;
        public Slider vibrationIntensitySlider;
        public Text vibrationIntensityValueText;

        [Header("Buttons")]
        public Button applyButton;
        public Button resetButton;
        public Button regenerateButton;

        [Header("Effects Preview")]
        public Toggle rainEffectToggle;
        public Toggle vibrationEffectToggle;

        [Header("References")]
        public ConditionManager conditionManager;
        public DefectGenerator defectGenerator;
        public TunnelEnvironment tunnelEnvironment;

        [Header("Visual")]
        public Color selectedColor = new Color(0.2f, 0.6f, 0.9f);
        public Color normalColor = new Color(0.3f, 0.3f, 0.4f);

        private WorkingConditionType selectedConditionType = WorkingConditionType.Normal;
        private List<GameObject> conditionItems = new List<GameObject>();
        private int selectedItemIndex = 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            EnsureReferences();

            if (toggleButton != null)
                toggleButton.onClick.AddListener(TogglePanel);

            if (closeButton != null)
                closeButton.onClick.AddListener(HidePanel);

            if (applyButton != null)
                applyButton.onClick.AddListener(ApplySelectedCondition);

            if (resetButton != null)
                resetButton.onClick.AddListener(ResetToNormal);

            if (regenerateButton != null)
                regenerateButton.onClick.AddListener(RegenerateDefects);

            if (rainyDaysSlider != null)
            {
                rainyDaysSlider.onValueChanged.AddListener(OnRainyDaysChanged);
                if (rainyDaysValueText != null)
                    rainyDaysValueText.text = $"{rainyDaysSlider.value:F0}天";
            }

            if (vibrationIntensitySlider != null)
            {
                vibrationIntensitySlider.onValueChanged.AddListener(OnVibrationIntensityChanged);
                if (vibrationIntensityValueText != null)
                    vibrationIntensityValueText.text = $"{vibrationIntensitySlider.value:F1}x";
            }

            if (rainEffectToggle != null)
                rainEffectToggle.onValueChanged.AddListener(OnRainEffectToggle);

            if (vibrationEffectToggle != null)
                vibrationEffectToggle.onValueChanged.AddListener(OnVibrationEffectToggle);

            if (conditionPanel != null)
                conditionPanel.SetActive(false);

            PopulateConditionList();
            UpdateCurrentConditionDisplay();
        }

        private void EnsureReferences()
        {
            if (conditionManager == null)
                conditionManager = FindObjectOfType<ConditionManager>();

            if (defectGenerator == null)
                defectGenerator = FindObjectOfType<DefectGenerator>();

            if (tunnelEnvironment == null)
                tunnelEnvironment = FindObjectOfType<TunnelEnvironment>();
        }

        private void PopulateConditionList()
        {
            if (conditionListContent == null || conditionItemPrefab == null || conditionManager == null) return;

            foreach (var item in conditionItems)
                Destroy(item);
            conditionItems.Clear();

            var conditions = conditionManager.GetAllConditions();
            var distinctTypes = new List<WorkingConditionType>();

            foreach (var cond in conditions)
            {
                if (!distinctTypes.Contains(cond.type))
                    distinctTypes.Add(cond.type);
            }

            for (int i = 0; i < distinctTypes.Count; i++)
            {
                GameObject itemObj = Instantiate(conditionItemPrefab, conditionListContent);
                conditionItems.Add(itemObj);

                WorkingConditionType type = distinctTypes[i];
                Text[] texts = itemObj.GetComponentsInChildren<Text>();

                if (texts.Length >= 2)
                {
                    texts[0].text = GetConditionTypeName(type);
                    texts[1].text = GetConditionTypeDescription(type);
                }

                Image bgImage = itemObj.GetComponent<Image>();
                if (bgImage != null)
                {
                    bgImage.color = normalColor;
                }

                Button button = itemObj.GetComponent<Button>();
                if (button != null)
                {
                    int index = i;
                    button.onClick.AddListener(() => SelectConditionType(type, index));
                }

                if (conditionManager.currentCondition != null &&
                    conditionManager.currentCondition.type == type)
                {
                    SelectConditionType(type, i);
                }
            }
        }

        private void SelectConditionType(WorkingConditionType type, int index)
        {
            selectedConditionType = type;
            selectedItemIndex = index;

            for (int i = 0; i < conditionItems.Count; i++)
            {
                Image bgImage = conditionItems[i].GetComponent<Image>();
                if (bgImage != null)
                {
                    bgImage.color = i == index ? selectedColor : normalColor;
                }
            }

            UpdateSettingsVisibility();
            UpdateConditionDescription();
        }

        private void UpdateSettingsVisibility()
        {
            if (rainyDaysSlider != null && rainyDaysSlider.transform.parent != null)
            {
                rainyDaysSlider.transform.parent.gameObject.SetActive(
                    selectedConditionType == WorkingConditionType.RainySeason ||
                    selectedConditionType == WorkingConditionType.CombinedStress);
            }

            if (vibrationIntensitySlider != null && vibrationIntensitySlider.transform.parent != null)
            {
                vibrationIntensitySlider.transform.parent.gameObject.SetActive(
                    selectedConditionType == WorkingConditionType.TrainVibration ||
                    selectedConditionType == WorkingConditionType.CombinedStress ||
                    selectedConditionType == WorkingConditionType.FreezeThaw);
            }
        }

        private void UpdateConditionDescription()
        {
            if (conditionDescriptionText == null) return;

            string desc = GetConditionTypeDescription(selectedConditionType);
            string effect = "";

            switch (selectedConditionType)
            {
                case WorkingConditionType.RainySeason:
                    effect = $" 渗水×{WorkingCondition.RainySeason().waterLeakageSeverityMultiplier:F1} " +
                            $"裂缝×{WorkingCondition.RainySeason().crackSeverityMultiplier:F1}";
                    break;
                case WorkingConditionType.TrainVibration:
                    float intensity = 1.0f;
                    if (vibrationIntensitySlider != null)
                        intensity = vibrationIntensitySlider.value;
                    effect = $" 裂缝×{WorkingCondition.TrainVibration(intensity).crackSeverityMultiplier:F1} " +
                            $"接缝×{WorkingCondition.TrainVibration(intensity).jointDamageMultiplier:F1}";
                    break;
                case WorkingConditionType.CombinedStress:
                    float combinedIntensity = 1.0f;
                    if (vibrationIntensitySlider != null)
                        combinedIntensity = vibrationIntensitySlider.value;
                    effect = $" 综合×{WorkingCondition.CombinedStress(combinedIntensity).crackSeverityMultiplier:F1}";
                    break;
                case WorkingConditionType.FreezeThaw:
                    effect = $" 剥落×{WorkingCondition.FreezeThaw().spallingMultiplier:F1} " +
                            $"裂缝×{WorkingCondition.FreezeThaw().crackSeverityMultiplier:F1}";
                    break;
            }

            conditionDescriptionText.text = desc + effect;
        }

        private void OnRainyDaysChanged(float value)
        {
            if (rainyDaysValueText != null)
                rainyDaysValueText.text = $"{value:F0}天";
            UpdateConditionDescription();
        }

        private void OnVibrationIntensityChanged(float value)
        {
            if (vibrationIntensityValueText != null)
                vibrationIntensityValueText.text = $"{value:F1}x";
            UpdateConditionDescription();
        }

        private void OnRainEffectToggle(bool value)
        {
            if (conditionManager == null) return;
            if (conditionManager.currentCondition != null)
                conditionManager.currentCondition.showRainEffect = value;
        }

        private void OnVibrationEffectToggle(bool value)
        {
            if (conditionManager == null) return;
            if (conditionManager.currentCondition != null)
                conditionManager.currentCondition.showVibrationEffect = value;
        }

        private void ApplySelectedCondition()
        {
            if (conditionManager == null) return;

            WorkingCondition condition = CreateConditionFromSelection();
            conditionManager.ApplyCondition(condition);

            UpdateCurrentConditionDisplay();
            UpdateToggleStates();

            Debug.Log($"[ConditionUI] 已应用工况: {condition.name}");
        }

        private WorkingCondition CreateConditionFromSelection()
        {
            int rainyDays = 15;
            if (rainyDaysSlider != null)
                rainyDays = Mathf.RoundToInt(rainyDaysSlider.value);

            float vibrationIntensity = 1.0f;
            if (vibrationIntensitySlider != null)
                vibrationIntensity = vibrationIntensitySlider.value;

            WorkingCondition condition;

            switch (selectedConditionType)
            {
                case WorkingConditionType.RainySeason:
                    condition = WorkingCondition.RainySeason(rainyDays);
                    break;
                case WorkingConditionType.TrainVibration:
                    condition = WorkingCondition.TrainVibration(vibrationIntensity);
                    break;
                case WorkingConditionType.CombinedStress:
                    condition = WorkingCondition.CombinedStress(vibrationIntensity);
                    break;
                case WorkingConditionType.FreezeThaw:
                    condition = WorkingCondition.FreezeThaw(Mathf.RoundToInt(vibrationIntensity * 10));
                    break;
                case WorkingConditionType.Normal:
                default:
                    condition = WorkingCondition.Normal();
                    break;
            }

            if (rainEffectToggle != null)
                condition.showRainEffect = rainEffectToggle.isOn;
            if (vibrationEffectToggle != null)
                condition.showVibrationEffect = vibrationEffectToggle.isOn;

            return condition;
        }

        private void ResetToNormal()
        {
            if (conditionManager == null) return;

            conditionManager.ResetToNormal();
            selectedConditionType = WorkingConditionType.Normal;
            PopulateConditionList();
            UpdateCurrentConditionDisplay();
            UpdateToggleStates();
        }

        private void RegenerateDefects()
        {
            if (defectGenerator == null) return;

            WorkingCondition condition = CreateConditionFromSelection();
            conditionManager.ApplyCondition(condition);

            defectGenerator.ClearGeneratedDefects();
            defectGenerator.GenerateDefects();

            conditionManager.ApplyCondition(condition);

            UpdateCurrentConditionDisplay();
            Debug.Log($"[ConditionUI] 已重新生成病害 - 工况: {condition.name}");
        }

        private void UpdateCurrentConditionDisplay()
        {
            if (currentConditionText == null || conditionManager == null) return;

            string summary = conditionManager.GetCurrentConditionSummary();
            currentConditionText.text = $"当前工况: {summary}";

            if (conditionManager.currentCondition != null)
            {
                currentConditionText.color = GetConditionColor(conditionManager.currentCondition.type);
            }
        }

        private void UpdateToggleStates()
        {
            if (conditionManager == null || conditionManager.currentCondition == null) return;

            if (rainEffectToggle != null)
                rainEffectToggle.isOn = conditionManager.currentCondition.showRainEffect;

            if (vibrationEffectToggle != null)
                vibrationEffectToggle.isOn = conditionManager.currentCondition.showVibrationEffect;
        }

        private Color GetConditionColor(WorkingConditionType type)
        {
            switch (type)
            {
                case WorkingConditionType.Normal: return new Color(0.3f, 0.8f, 0.4f);
                case WorkingConditionType.RainySeason: return new Color(0.3f, 0.6f, 1f);
                case WorkingConditionType.TrainVibration: return new Color(0.9f, 0.6f, 0.3f);
                case WorkingConditionType.CombinedStress: return new Color(0.9f, 0.4f, 0.4f);
                case WorkingConditionType.FreezeThaw: return new Color(0.5f, 0.8f, 0.9f);
                case WorkingConditionType.Construction: return new Color(0.8f, 0.7f, 0.3f);
                default: return Color.white;
            }
        }

        private string GetConditionTypeName(WorkingConditionType type)
        {
            switch (type)
            {
                case WorkingConditionType.Normal: return "正常运营";
                case WorkingConditionType.RainySeason: return "雨季工况";
                case WorkingConditionType.TrainVibration: return "列车振动";
                case WorkingConditionType.CombinedStress: return "复合应力";
                case WorkingConditionType.FreezeThaw: return "冻融循环";
                case WorkingConditionType.Construction: return "施工影响";
                default: return "未知";
            }
        }

        private string GetConditionTypeDescription(WorkingConditionType type)
        {
            switch (type)
            {
                case WorkingConditionType.Normal:
                    return "日常运营条件，无特殊应力作用";
                case WorkingConditionType.RainySeason:
                    return "地下水位升高，渗水病害加重";
                case WorkingConditionType.TrainVibration:
                    return "列车振动导致裂缝扩展，结构疲劳";
                case WorkingConditionType.CombinedStress:
                    return "多雨加列车振动的复合作用";
                case WorkingConditionType.FreezeThaw:
                    return "温度交变导致材料劣化";
                case WorkingConditionType.Construction:
                    return "周边施工影响，变形加剧";
                default:
                    return "未知工况";
            }
        }

        public void TogglePanel()
        {
            if (conditionPanel == null) return;

            bool isActive = conditionPanel.activeSelf;
            conditionPanel.SetActive(!isActive);

            if (!isActive)
            {
                PopulateConditionList();
                UpdateCurrentConditionDisplay();
                UpdateToggleStates();
            }
        }

        public void ShowPanel()
        {
            if (conditionPanel != null)
            {
                conditionPanel.SetActive(true);
                PopulateConditionList();
                UpdateCurrentConditionDisplay();
                UpdateToggleStates();
            }
        }

        public void HidePanel()
        {
            if (conditionPanel != null)
                conditionPanel.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
            {
                TogglePanel();
            }

            if (conditionManager != null && conditionManager.currentCondition != null)
            {
                if (currentConditionText != null &&
                    currentConditionText.text != conditionManager.GetCurrentConditionSummary())
                {
                    UpdateCurrentConditionDisplay();
                }
            }
        }
    }
}
