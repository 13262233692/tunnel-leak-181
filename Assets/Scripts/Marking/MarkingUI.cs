using UnityEngine;
using UnityEngine.UI;

namespace TunnelInspection
{
    public class MarkingUI : MonoBehaviour
    {
        [Header("Marking Panel")]
        public GameObject markingPanel;
        public Transform defectListContent;
        public GameObject defectListItemPrefab;

        [Header("Severity Buttons")]
        public Button minorButton;
        public Button moderateButton;
        public Button severeButton;
        public Button criticalButton;

        [Header("Info Display")]
        public Text defectTypeText;
        public Text defectInfoText;
        public Image severityPreviewImage;
        public RawImage defectCameraView;

        [Header("Status")]
        public Text markedCountText;
        public Text selectedSeverityText;
        public Image crosshairImage;
        public GameObject markingModeIndicator;

        [Header("Colors")]
        public Color minorColor = Color.green;
        public Color moderateColor = Color.yellow;
        public Color severeColor = new Color(1f, 0.5f, 0f);
        public Color criticalColor = Color.red;

        [Header("References")]
        public MarkingTool markingTool;

        private Camera defectCamera;
        private RenderTexture defectRenderTexture;

        private void Start()
        {
            SetupUI();
            SetupDefectCamera();

            if (markingTool != null)
            {
                markingTool.OnDefectSelected += OnDefectSelected;
                markingTool.OnDefectMarked += OnDefectMarked;
                markingTool.OnMarkingModeChanged += OnMarkingModeChanged;
            }
        }

        private void SetupUI()
        {
            if (minorButton != null)
                minorButton.onClick.AddListener(() => SetSeverity(DefectSeverity.Minor));
            if (moderateButton != null)
                moderateButton.onClick.AddListener(() => SetSeverity(DefectSeverity.Moderate));
            if (severeButton != null)
                severeButton.onClick.AddListener(() => SetSeverity(DefectSeverity.Severe));
            if (criticalButton != null)
                criticalButton.onClick.AddListener(() => SetSeverity(DefectSeverity.Critical));

            UpdateMarkedCount();
        }

        private void SetupDefectCamera()
        {
            GameObject camObj = new GameObject("DefectCamera");
            camObj.transform.SetParent(transform);
            defectCamera = camObj.AddComponent<Camera>();
            defectCamera.enabled = false;

            defectRenderTexture = new RenderTexture(256, 256, 16);
            defectCamera.targetTexture = defectRenderTexture;

            if (defectCameraView != null)
                defectCameraView.texture = defectRenderTexture;
        }

        private void Update()
        {
            UpdateCrosshair();
            UpdateMarkingModeIndicator();

            if (markingTool != null)
            {
                if (defectTypeText != null)
                {
                    if (markingTool.SelectedDefect != null)
                    {
                        defectTypeText.text = GetDefectTypeName(markingTool.SelectedDefect.DefectData.defectType);
                        defectInfoText.text = $"位置: {markingTool.SelectedDefect.DefectData.distanceAlongTrack:F1}m\n" +
                                             $"大小: {markingTool.SelectedDefect.DefectData.size:F2f}";
                    }
                    else
                    {
                        defectTypeText.text = "未选中";
                        if (defectInfoText != null) defectInfoText.text = "";
                    }
                }

                if (selectedSeverityText != null)
                    selectedSeverityText.text = GetSeverityName(markingTool.SelectedSeverity);

                UpdateMarkedCount();
            }
        }

        private void UpdateCrosshair()
        {
            if (crosshairImage == null || markingTool == null) return;

            if (markingTool.IsMarkingMode)
            {
                crosshairImage.enabled = true;
                crosshairImage.color = markingTool.SelectedDefect != null ? Color.red : Color.white;
            }
            else
            {
                crosshairImage.enabled = false;
            }
        }

        private void UpdateMarkingModeIndicator()
        {
            if (markingModeIndicator != null && markingTool != null)
                markingModeIndicator.SetActive(markingTool.IsMarkingMode);
        }

        private void UpdateMarkedCount()
        {
            if (markedCountText != null && markingTool != null)
                markedCountText.text = $"已标记: {markingTool.MarkedCount}";
        }

        private void SetSeverity(DefectSeverity severity)
        {
            if (markingTool != null)
            {
                markingTool.SelectedSeverity = severity;

                if (severityPreviewImage != null)
                    severityPreviewImage.color = GetSeverityColor(severity);
            }
        }

        private void OnDefectSelected(DefectVisualizer viz)
        {
            if (viz == null) return;

            if (defectCameraView != null && defectCamera != null)
            {
                defectCamera.transform.position = viz.transform.position - viz.transform.forward * 2f;
                defectCamera.transform.LookAt(viz.transform.position);
                defectCamera.Render();
            }
        }

        private void OnDefectMarked(DefectRecord record)
        {
            AddDefectToList(record);
            UpdateMarkedCount();
        }

        private void OnMarkingModeChanged()
        {
            if (markingPanel != null)
                markingPanel.SetActive(markingTool.IsMarkingMode);
        }

        private void AddDefectToList(DefectRecord record)
        {
            if (defectListContent == null) return;

            GameObject item;
            if (defectListItemPrefab != null)
            {
                item = Instantiate(defectListItemPrefab, defectListContent);
            }
            else
            {
                item = new GameObject($"ListItem_{record.id}");
                item.transform.SetParent(defectListContent);
                item.AddComponent<RectTransform>();
                item.AddComponent<CanvasRenderer>();

                Text text = item.AddComponent<Text>();
                text.font = Resources.GetBuiltinAsset<Font>("Arial.ttf");
                text.fontSize = 12;
                text.alignment = TextAnchor.MiddleLeft;
            }

            Text itemText = item.GetComponent<Text>();
            if (itemText != null)
            {
                itemText.text = $"[{record.id}] {GetDefectTypeName(record.defectType)} - {GetSeverityName(record.markedSeverity)}";
                itemText.color = GetSeverityColor(record.markedSeverity);
            }
        }

        private Color GetSeverityColor(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return minorColor;
                case DefectSeverity.Moderate: return moderateColor;
                case DefectSeverity.Severe: return severeColor;
                case DefectSeverity.Critical: return criticalColor;
                default: return Color.white;
            }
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

        private string GetDefectTypeName(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack: return "裂缝";
                case DefectType.WaterLeakage: return "渗水";
                case DefectType.Spalling: return "剥落";
                case DefectType.Corrosion: return "腐蚀";
                case DefectType.Deformation: return "变形";
                case DefectType.JointDamage: return "接缝损坏";
                default: return "未知";
            }
        }

        private void OnDestroy()
        {
            if (defectRenderTexture != null)
                defectRenderTexture.Release();
        }
    }
}
