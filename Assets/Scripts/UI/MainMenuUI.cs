using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace TunnelInspection
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject mainMenuPanel;
        public GameObject settingsPanel;
        public GameObject briefingPanel;

        [Header("Main Menu Buttons")]
        public Button startTrainingButton;
        public Button continueButton;
        public Button settingsButton;
        public Button quitButton;

        [Header("Settings")]
        public Slider tunnelLengthSlider;
        public Text tunnelLengthValue;
        public Slider defectDensitySlider;
        public Text defectDensityValue;
        public Slider timeLimitSlider;
        public Text timeLimitValue;
        public Toggle showHintsToggle;
        public Dropdown difficultyDropdown;

        [Header("Briefing")]
        public Text briefingTitleText;
        public Text briefingContentText;
        public Button startInspectionButton;
        public Button backToMenuButton;

        [Header("References")]
        public GameManager gameManager;

        private TrainingConfig tempConfig;

        private void Start()
        {
            SetupButtons();
            tempConfig = new TrainingConfig();
            UpdateSettingsDisplay();

            Show();
        }

        private void SetupButtons()
        {
            if (startTrainingButton != null)
                startTrainingButton.onClick.AddListener(OnStartTraining);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(ShowSettings);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuit);

            if (startInspectionButton != null)
                startInspectionButton.onClick.AddListener(OnStartInspection);

            if (backToMenuButton != null)
                backToMenuButton.onClick.AddListener(ShowMainMenu);

            if (tunnelLengthSlider != null)
                tunnelLengthSlider.onValueChanged.AddListener(OnTunnelLengthChanged);

            if (defectDensitySlider != null)
                defectDensitySlider.onValueChanged.AddListener(OnDefectDensityChanged);

            if (timeLimitSlider != null)
                timeLimitSlider.onValueChanged.AddListener(OnTimeLimitChanged);

            if (showHintsToggle != null)
                showHintsToggle.onValueChanged.AddListener(OnShowHintsChanged);

            if (difficultyDropdown != null)
                difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);
        }

        public void Show()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (briefingPanel != null) briefingPanel.SetActive(false);
        }

        public void Hide()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (briefingPanel != null) briefingPanel.SetActive(false);
        }

        private void ShowSettings()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void ShowMainMenu()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (briefingPanel != null) briefingPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        }

        private void ShowBriefing()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (briefingPanel != null) briefingPanel.SetActive(true);

            if (briefingTitleText != null)
                briefingTitleText.text = "巡检任务简报";

            if (briefingContentText != null)
                briefingContentText.text = GenerateBriefingText();
        }

        private string GenerateBriefingText()
        {
            return $"任务概要:\n" +
                   $"- 隧道长度: {tempConfig.tunnelLength:F0}米\n" +
                   $"- 预计病害数量: 约{tempConfig.defectDensity}处/100米\n" +
                   $"- 时间限制: {tempConfig.timeLimit / 60f:F0}分钟\n\n" +
                   $"巡检要求:\n" +
                   $"- 驾驶巡检小车沿轨道行进\n" +
                   $"- 观察并识别隧道壁面病害\n" +
                   $"- 使用标记工具标记病害位置和严重程度\n" +
                   $"- 病害类型包括: 裂缝、渗水、剥落、腐蚀、变形、接缝损坏\n\n" +
                   $"操作说明:\n" +
                   $"- W/S 或 ↑/↓: 前进/后退\n" +
                   $"- 鼠标: 环视观察\n" +
                   $"- Tab: 切换标记模式\n" +
                   $"- 1-4: 选择严重程度(轻微/中等/严重/紧急)\n" +
                   $"- E 或 左键: 标记病害\n" +
                   $"- Space: 紧急停车\n" +
                   $"- F: 扫描附近病害";
        }

        private void OnStartTraining()
        {
            ShowBriefing();
        }

        private void OnStartInspection()
        {
            if (gameManager != null)
            {
                gameManager.ApplyConfig(tempConfig);
                gameManager.SetState(InspectionState.Inspecting);
            }
        }

        private void OnQuit()
        {
            if (gameManager != null)
                gameManager.QuitApplication();
        }

        private void OnTunnelLengthChanged(float value)
        {
            tempConfig.tunnelLength = value;
            if (tunnelLengthValue != null)
                tunnelLengthValue.text = $"{value:F0}m";
        }

        private void OnDefectDensityChanged(float value)
        {
            tempConfig.defectDensity = Mathf.RoundToInt(value);
            if (defectDensityValue != null)
                defectDensityValue.text = value.ToString();
        }

        private void OnTimeLimitChanged(float value)
        {
            tempConfig.timeLimit = value * 60f;
            if (timeLimitValue != null)
                timeLimitValue.text = $"{value:F0}分钟";
        }

        private void OnShowHintsChanged(bool value)
        {
            tempConfig.showHints = value;
        }

        private void OnDifficultyChanged(int index)
        {
            tempConfig.difficulty = (DifficultyLevel)index;

            switch (tempConfig.difficulty)
            {
                case DifficultyLevel.Easy:
                    tempConfig.tunnelLength = 100f;
                    tempConfig.defectDensity = 8;
                    tempConfig.timeLimit = 600f;
                    tempConfig.showHints = true;
                    break;
                case DifficultyLevel.Normal:
                    tempConfig.tunnelLength = 200f;
                    tempConfig.defectDensity = 15;
                    tempConfig.timeLimit = 480f;
                    tempConfig.showHints = false;
                    break;
                case DifficultyLevel.Hard:
                    tempConfig.tunnelLength = 300f;
                    tempConfig.defectDensity = 22;
                    tempConfig.timeLimit = 360f;
                    tempConfig.showHints = false;
                    break;
                case DifficultyLevel.Expert:
                    tempConfig.tunnelLength = 500f;
                    tempConfig.defectDensity = 30;
                    tempConfig.timeLimit = 240f;
                    tempConfig.showHints = false;
                    break;
            }

            UpdateSettingsDisplay();
        }

        private void UpdateSettingsDisplay()
        {
            if (tunnelLengthSlider != null)
            {
                tunnelLengthSlider.value = tempConfig.tunnelLength;
                if (tunnelLengthValue != null)
                    tunnelLengthValue.text = $"{tempConfig.tunnelLength:F0}m";
            }

            if (defectDensitySlider != null)
            {
                defectDensitySlider.value = tempConfig.defectDensity;
                if (defectDensityValue != null)
                    defectDensityValue.text = tempConfig.defectDensity.ToString();
            }

            if (timeLimitSlider != null)
            {
                timeLimitSlider.value = tempConfig.timeLimit / 60f;
                if (timeLimitValue != null)
                    timeLimitValue.text = $"{tempConfig.timeLimit / 60f:F0}分钟";
            }

            if (showHintsToggle != null)
                showHintsToggle.isOn = tempConfig.showHints;
        }
    }
}
