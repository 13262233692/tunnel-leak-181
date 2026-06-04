using UnityEngine;
using UnityEngine.UI;

namespace TunnelInspection
{
    public class HUDUI : MonoBehaviour
    {
        [Header("HUD Panel")]
        public GameObject hudPanel;

        [Header("Time Display")]
        public Text timeText;
        public Image timeWarningImage;
        public float timeWarningThreshold = 60f;
        public Color timeWarningColor = Color.red;

        [Header("Progress")]
        public Slider progressSlider;
        public Text progressText;
        public Text distanceText;

        [Header("Speed")]
        public Text speedText;
        public Slider speedSlider;
        public Image speedFillImage;

        [Header("Marking Info")]
        public GameObject markingInfoPanel;
        public Text markingModeText;
        public Text selectedSeverityText;
        public Text markedCountText;
        public Image selectedSeverityColor;

        [Header("Defect Proximity")]
        public GameObject defectProximityIndicator;
        public Text defectProximityText;
        public float proximityWarningRange = 10f;

        [Header("Minimap")]
        public RawImage minimapImage;
        public float minimapUpdateInterval = 0.5f;

        [Header("Crosshair")]
        public Image crosshairImage;
        public Sprite defaultCrosshair;
        public Sprite targetingCrosshair;

        [Header("Notifications")]
        public Text notificationText;
        public float notificationDuration = 3f;

        [Header("Pause")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button restartButton;
        public Button quitButton;

        [Header("Controls Help")]
        public GameObject controlsHelpPanel;
        public Text controlsHelpText;
        public float controlsHelpDisplayTime = 10f;

        [Header("References")]
        public GameManager gameManager;
        public InspectionVehicle vehicle;
        public MarkingTool markingTool;
        public DefectGenerator defectGenerator;

        private float notificationTimer;
        private float minimapTimer;
        private float controlsHelpTimer;
        private Camera minimapCamera;
        private RenderTexture minimapRenderTexture;

        private void Start()
        {
            SetupPauseButtons();
            CreateMinimapCamera();
            ShowControlsHelp();
        }

        private void SetupPauseButtons()
        {
            if (resumeButton != null)
                resumeButton.onClick.AddListener(OnResume);
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestart);
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuit);
        }

        private void CreateMinimapCamera()
        {
            if (minimapImage == null) return;

            GameObject camObj = new GameObject("MinimapCamera");
            camObj.transform.SetParent(transform);
            minimapCamera = camObj.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = 30f;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = new Color(0.05f, 0.05f, 0.1f);
            minimapCamera.cullingMask = -1;

            minimapRenderTexture = new RenderTexture(256, 64, 0);
            minimapCamera.targetTexture = minimapRenderTexture;
            minimapImage.texture = minimapRenderTexture;
        }

        private void Update()
        {
            if (gameManager == null) return;

            UpdateTimeDisplay();
            UpdateProgressDisplay();
            UpdateSpeedDisplay();
            UpdateMarkingDisplay();
            UpdateDefectProximity();
            UpdateMinimap();
            UpdateNotifications();
            UpdatePauseDisplay();
            UpdateControlsHelp();
        }

        private void UpdateTimeDisplay()
        {
            if (timeText != null)
            {
                timeText.text = gameManager.GetTimeDisplay();

                if (gameManager.RemainingTime < timeWarningThreshold)
                {
                    timeText.color = timeWarningColor;
                    if (timeWarningImage != null)
                        timeWarningImage.enabled = true;
                }
                else
                {
                    timeText.color = Color.white;
                    if (timeWarningImage != null)
                        timeWarningImage.enabled = false;
                }
            }
        }

        private void UpdateProgressDisplay()
        {
            if (vehicle == null) return;

            if (progressSlider != null)
                progressSlider.value = vehicle.Progress;

            if (progressText != null)
                progressText.text = $"{vehicle.Progress * 100f:F0}%";

            if (distanceText != null)
                distanceText.text = $"{vehicle.CurrentDistance:F0}m / {vehicle.GetDistanceToEnd():F0}m";
        }

        private void UpdateSpeedDisplay()
        {
            if (vehicle == null) return;

            float speedKmh = vehicle.CurrentSpeed * 3.6f;

            if (speedText != null)
                speedText.text = $"{speedKmh:F1} km/h";

            if (speedSlider != null)
                speedSlider.value = Mathf.Abs(vehicle.CurrentSpeed) / GameConstants.VEHICLE_MAX_SPEED;
        }

        private void UpdateMarkingDisplay()
        {
            if (markingTool == null) return;

            if (markingInfoPanel != null)
                markingInfoPanel.SetActive(markingTool.IsMarkingMode);

            if (markingModeText != null)
                markingModeText.text = markingTool.IsMarkingMode ? "标记模式" : "观察模式";

            if (selectedSeverityText != null)
                selectedSeverityText.text = GetSeverityName(markingTool.SelectedSeverity);

            if (selectedSeverityColor != null)
                selectedSeverityColor.color = markingTool.GetSeverityColor(markingTool.SelectedSeverity);

            if (markedCountText != null)
                markedCountText.text = $"已标记: {markingTool.MarkedCount}";

            if (crosshairImage != null)
            {
                if (markingTool.IsMarkingMode)
                {
                    crosshairImage.sprite = targetingCrosshair;
                    crosshairImage.color = markingTool.SelectedDefect != null ? Color.red : Color.white;
                }
                else
                {
                    crosshairImage.sprite = defaultCrosshair;
                    crosshairImage.color = new Color(1f, 1f, 1f, 0.5f);
                }
            }
        }

        private void UpdateDefectProximity()
        {
            if (defectProximityIndicator == null || defectGenerator == null || vehicle == null) return;

            DefectVisualizer nearest = defectGenerator.GetNearestDefect(vehicle.transform.position, proximityWarningRange);

            if (nearest != null && !nearest.DefectData.isMarked)
            {
                float dist = Vector3.Distance(vehicle.transform.position, nearest.transform.position);
                defectProximityIndicator.SetActive(true);

                if (defectProximityText != null)
                    defectProximityText.text = $"附近病害 {dist:F1}m";
            }
            else
            {
                defectProximityIndicator.SetActive(false);
            }
        }

        private void UpdateMinimap()
        {
            if (minimapCamera == null || vehicle == null) return;

            minimapTimer += Time.deltaTime;
            if (minimapTimer < minimapUpdateInterval) return;
            minimapTimer = 0f;

            Vector3 camPos = vehicle.transform.position;
            camPos.y += 30f;
            minimapCamera.transform.position = camPos;
            minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void UpdateNotifications()
        {
            if (notificationTimer > 0)
            {
                notificationTimer -= Time.deltaTime;
                if (notificationText != null)
                {
                    Color c = notificationText.color;
                    c.a = Mathf.Clamp01(notificationTimer / 0.5f);
                    notificationText.color = c;
                }
            }
        }

        private void UpdatePauseDisplay()
        {
            if (pausePanel != null)
                pausePanel.SetActive(gameManager.IsPaused);
        }

        private void UpdateControlsHelp()
        {
            if (controlsHelpPanel == null) return;

            if (controlsHelpTimer < controlsHelpDisplayTime)
            {
                controlsHelpTimer += Time.unscaledDeltaTime;
                controlsHelpPanel.SetActive(true);

                if (controlsHelpText != null)
                {
                    controlsHelpText.text = "W/S: 前进/后退 | 鼠标: 环视 | Tab: 标记模式\n" +
                                           "1-4: 严重程度 | E/左键: 标记 | Space: 停车 | Esc: 暂停";
                }

                float alpha = 1f;
                if (controlsHelpTimer > controlsHelpDisplayTime - 2f)
                    alpha = (controlsHelpDisplayTime - controlsHelpTimer) / 2f;

                CanvasGroup cg = controlsHelpPanel.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = alpha;
            }
            else
            {
                controlsHelpPanel.SetActive(false);
            }
        }

        public void ShowNotification(string message)
        {
            if (notificationText != null)
            {
                notificationText.text = message;
                notificationText.color = Color.white;
                notificationTimer = notificationDuration;
            }
        }

        public void Show()
        {
            if (hudPanel != null) hudPanel.SetActive(true);
        }

        public void Hide()
        {
            if (hudPanel != null) hudPanel.SetActive(false);
        }

        private void OnResume()
        {
            if (gameManager != null)
                gameManager.TogglePause();
        }

        private void OnRestart()
        {
            if (gameManager != null)
                gameManager.RestartTraining();
        }

        private void OnQuit()
        {
            if (gameManager != null)
                gameManager.QuitApplication();
        }

        private string GetSeverityName(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return "轻微";
                case DefectSeverity.Moderate: return "中等";
                case DefectSeverity.Severe: return "严重";
                case DefectSeverity.Critical: return "紧急";
                default: return "未定";
            }
        }

        private void OnDestroy()
        {
            if (minimapRenderTexture != null)
                minimapRenderTexture.Release();
        }
    }
}
