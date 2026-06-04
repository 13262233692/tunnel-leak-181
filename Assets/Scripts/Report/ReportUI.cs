using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text;

namespace TunnelInspection
{
    public class ReportUI : MonoBehaviour
    {
        public static ReportUI Instance { get; private set; }
        [Header("Main Panel")]
        public GameObject reportPanel;
        public Button showReportButton;
        public Button closeReportButton;
        public Button exportTextButton;
        public Button exportCSVButton;
        public Button exportMapButton;

        [Header("Summary")]
        public Text sessionTimeText;
        public Text distanceText;
        public Text totalDefectsText;
        public Text markedDefectsText;
        public Text missedDefectsText;
        public Text falsePositiveText;

        [Header("Scores")]
        public Text totalScoreText;
        public Text completenessScoreText;
        public Text accuracyScoreText;
        public Text timeScoreText;
        public Slider completenessSlider;
        public Slider accuracySlider;
        public Slider timeSlider;

        [Header("Defect List")]
        public ScrollRect defectScrollRect;
        public Transform defectListContent;
        public GameObject defectListItemPrefab;

        [Header("2D Tunnel Map")]
        public RawImage tunnelMapImage;
        public Text tunnelMapTitleText;
        public Toggle showSeamOverlayToggle;
        public Toggle showUnwrappedViewToggle;
        public Slider mapZoomSlider;
        public Button centerOnVehicleButton;

        [Header("Projection Info")]
        public GameObject projectionInfoPanel;
        public Text projectionAngleText;
        public Text projectionUVText;
        public Text projectionErrorText;
        public Image seamWarningIndicator;
        public Text seamWarningText;

        [Header("Charts")]
        public Image typeChartImage;
        public Image severityChartImage;

        [Header("Detail View")]
        public GameObject detailPanel;
        public Text detailIdText;
        public Text detailTypeText;
        public Text detailTrueSeverityText;
        public Text detailMarkedSeverityText;
        public Text detailPositionText;
        public Text detailStatusText;
        public Text detailProjectionText;
        public RawImage detailImageView;
        public RawImage detailProjectionPreview;

        [Header("References")]
        public InspectionReport inspectionReport;
        public TunnelMapGenerator tunnelMapGenerator;
        public TunnelGenerator tunnelGenerator;
        public InspectionVehicle vehicle;
        public HistoricalDataManager historicalDataManager;
        public TrendAnalyzer trendAnalyzer;
        public TrendUI trendUI;
        public ConditionManager conditionManager;

        private InspectionSession currentSession;
        private List<GameObject> listItemObjects = new List<GameObject>();
        private List<TunnelProjection.DefectProjectedData> projectedDefects;
        private Texture2D currentMapTexture;
        private float currentZoom = 1f;
        private bool showSeamOverlay = true;
        private bool showUnwrappedView = true;
        private int selectedDefectIndex = -1;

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
            if (showReportButton != null)
                showReportButton.onClick.AddListener(ShowReport);
            if (closeReportButton != null)
                closeReportButton.onClick.AddListener(HideReport);
            if (exportTextButton != null)
                exportTextButton.onClick.AddListener(ExportTextReport);
            if (exportCSVButton != null)
                exportCSVButton.onClick.AddListener(ExportCSVReport);
            if (exportMapButton != null)
                exportMapButton.onClick.AddListener(ExportMapImage);

            if (showSeamOverlayToggle != null)
                showSeamOverlayToggle.onValueChanged.AddListener(OnSeamOverlayToggled);
            if (showUnwrappedViewToggle != null)
                showUnwrappedViewToggle.onValueChanged.AddListener(OnUnwrappedViewToggled);
            if (mapZoomSlider != null)
                mapZoomSlider.onValueChanged.AddListener(OnMapZoomChanged);
            if (centerOnVehicleButton != null)
                centerOnVehicleButton.onClick.AddListener(CenterMapOnVehicle);

            if (projectionInfoPanel != null)
                projectionInfoPanel.SetActive(false);
            if (seamWarningIndicator != null)
                seamWarningIndicator.enabled = false;
            if (seamWarningText != null)
                seamWarningText.enabled = false;

            if (reportPanel != null)
                reportPanel.SetActive(false);

            EnsureMapGenerator();
        }

        private void EnsureMapGenerator()
        {
            if (tunnelMapGenerator == null)
            {
                GameObject genObj = new GameObject("TunnelMapGenerator");
                genObj.transform.SetParent(transform);
                tunnelMapGenerator = genObj.AddComponent<TunnelMapGenerator>();
                tunnelMapGenerator.tunnelGenerator = tunnelGenerator;
                tunnelMapGenerator.vehicle = vehicle;

                if (inspectionReport != null)
                {
                    tunnelMapGenerator.defectGenerator = inspectionReport.defectGenerator;
                }
            }
        }

        public void ShowReport()
        {
            if (inspectionReport == null) return;

            currentSession = inspectionReport.GenerateReport();

            if (reportPanel != null)
                reportPanel.SetActive(true);

            UpdateSummaryDisplay();
            UpdateScoreDisplay();
            UpdateDefectList();
            GenerateTunnelMap();
            UpdateCharts();
            CheckForSeamIssues();
        }

        public void HideReport()
        {
            if (reportPanel != null)
                reportPanel.SetActive(false);
        }

        private void GenerateTunnelMap()
        {
            if (currentSession == null || tunnelMapGenerator == null) return;

            float tunnelLength = tunnelGenerator != null ? tunnelGenerator.TotalLength : 200f;

            currentMapTexture = tunnelMapGenerator.GenerateMap(currentSession, tunnelLength);
            projectedDefects = tunnelMapGenerator.ProjectedDefects;

            if (tunnelMapImage != null && currentMapTexture != null)
            {
                tunnelMapImage.texture = currentMapTexture;
                tunnelMapImage.uvRect = new Rect(0, 0, currentZoom, 1);
            }

            if (tunnelMapTitleText != null)
            {
                tunnelMapTitleText.text = $"隧道展开图 ({tunnelLength:F0}m) - 接缝环绕修复已启用";
            }
        }

        private void UpdateSummaryDisplay()
        {
            if (currentSession == null) return;

            if (sessionTimeText != null)
                sessionTimeText.text = $"巡检时长: {currentSession.elapsedSeconds / 60f:F1} 分钟";

            if (distanceText != null)
                distanceText.text = $"巡检距离: {currentSession.totalDistance:F1} 米";

            if (totalDefectsText != null)
                totalDefectsText.text = $"总病害: {currentSession.totalDefectsCount}";

            if (markedDefectsText != null)
                markedDefectsText.text = $"已标记: {currentSession.correctlyMarkedCount}";

            if (missedDefectsText != null)
                missedDefectsText.text = $"漏检: {currentSession.missedCount}";

            if (falsePositiveText != null)
                falsePositiveText.text = $"误报: {currentSession.falsePositiveCount}";
        }

        private void UpdateScoreDisplay()
        {
            if (currentSession == null) return;

            if (totalScoreText != null)
            {
                totalScoreText.text = $"综合得分: {currentSession.totalScore:F1}";
                if (currentSession.totalScore >= 90)
                    totalScoreText.color = Color.green;
                else if (currentSession.totalScore >= 70)
                    totalScoreText.color = Color.yellow;
                else
                    totalScoreText.color = Color.red;
            }

            if (completenessScoreText != null)
                completenessScoreText.text = $"完整度: {currentSession.completenessScore:F1}";

            if (accuracyScoreText != null)
                accuracyScoreText.text = $"准确度: {currentSession.accuracyScore:F1}";

            if (timeScoreText != null)
                timeScoreText.text = $"时间: {currentSession.timeScore:F1}";

            if (completenessSlider != null)
                completenessSlider.value = currentSession.completenessScore / 100f;

            if (accuracySlider != null)
                accuracySlider.value = currentSession.accuracyScore / 100f;

            if (timeSlider != null)
                timeSlider.value = currentSession.timeScore / 100f;
        }

        private void UpdateDefectList()
        {
            ClearDefectList();

            if (currentSession == null || defectListContent == null) return;

            for (int i = 0; i < currentSession.allDefects.Count; i++)
            {
                var defect = currentSession.allDefects[i];
                GameObject item = CreateListItem(defect, i);
                listItemObjects.Add(item);
            }
        }

        private GameObject CreateListItem(DefectRecord defect, int index)
        {
            GameObject item;
            if (defectListItemPrefab != null)
            {
                item = Instantiate(defectListItemPrefab, defectListContent);
            }
            else
            {
                item = new GameObject($"Item_{defect.id}");
                item.transform.SetParent(defectListContent);

                RectTransform rt = item.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(600f, 40f);

                item.AddComponent<CanvasRenderer>();

                Text text = item.AddComponent<Text>();
                text.font = Resources.GetBuiltinAsset<Font>("Arial.ttf");
                text.fontSize = 11;
                text.alignment = TextAnchor.MiddleLeft;

                Image bg = item.AddComponent<Image>();
                bg.color = defect.isMarked ? new Color(0.2f, 0.3f, 0.2f) : new Color(0.3f, 0.2f, 0.2f);
                bg.transform.SetAsFirstSibling();
            }

            Text itemText = item.GetComponent<Text>();
            if (itemText != null)
            {
                string status = defect.isMarked
                    ? (defect.isCorrectlyIdentified ? "✓" : "△")
                    : "✗";

                string seamMarker = IsNearSeam(defect) ? " ⚠" : "";

                itemText.text = $"{status} [{defect.id}] {GetDefectTypeName(defect.defectType)} | " +
                               $"实际:{GetSeverityName(defect.trueSeverity)} | " +
                               $"标记:{(defect.isMarked ? GetSeverityName(defect.markedSeverity) : "-")} | " +
                               $"{defect.distanceAlongTrack:F1}m{seamMarker}";

                if (defect.isMarked && defect.isCorrectlyIdentified)
                    itemText.color = Color.green;
                else if (defect.isMarked)
                    itemText.color = Color.yellow;
                else
                    itemText.color = Color.red;

                if (IsNearSeam(defect))
                {
                    itemText.color = Color.Lerp(itemText.color, new Color(1f, 0.3f, 0.3f), 0.5f);
                }
            }

            Button btn = item.GetComponent<Button>();
            if (btn == null) btn = item.AddComponent<Button>();
            int idx = index;
            btn.onClick.AddListener(() => ShowDefectDetail(defect, idx));

            return item;
        }

        private bool IsNearSeam(DefectRecord defect)
        {
            return TunnelProjection.SeamCorrection.IsNearLeftSeam(defect.angleOnSurface) ||
                   TunnelProjection.SeamCorrection.IsNearRightSeam(defect.angleOnSurface);
        }

        private void ShowDefectDetail(DefectRecord defect, int index)
        {
            if (detailPanel == null) return;

            selectedDefectIndex = index;
            detailPanel.SetActive(true);

            if (detailIdText != null)
                detailIdText.text = $"编号: {defect.id}";

            if (detailTypeText != null)
                detailTypeText.text = $"类型: {GetDefectTypeName(defect.defectType)}";

            if (detailTrueSeverityText != null)
                detailTrueSeverityText.text = $"实际等级: {GetSeverityName(defect.trueSeverity)}";

            if (detailMarkedSeverityText != null)
                detailMarkedSeverityText.text = defect.isMarked
                    ? $"标记等级: {GetSeverityName(defect.markedSeverity)}"
                    : "标记等级: 未标记";

            if (detailPositionText != null)
                detailPositionText.text = $"位置: {defect.distanceAlongTrack:F1}m, 角度: {defect.angleOnSurface * Mathf.Rad2Deg:F1}°";

            if (detailStatusText != null)
            {
                if (!defect.isMarked)
                {
                    detailStatusText.text = "状态: 漏检";
                    detailStatusText.color = Color.red;
                }
                else if (defect.isCorrectlyIdentified)
                {
                    detailStatusText.text = "状态: 正确标记";
                    detailStatusText.color = Color.green;
                }
                else
                {
                    detailStatusText.text = "状态: 等级偏差";
                    detailStatusText.color = Color.yellow;
                }
            }

            if (detailProjectionText != null || projectionInfoPanel != null)
            {
                float tunnelLength = tunnelGenerator != null ? tunnelGenerator.TotalLength : 200f;
                var proj = TunnelProjection.ProjectTo2D(defect, tunnelLength);

                if (detailProjectionText != null)
                {
                    detailProjectionText.text = $"投影信息:\n" +
                                               $"  UV: ({proj.uv.x:F4}, {proj.uv.y:F4})\n" +
                                               $"  2D坐标: ({proj.world2D.x:F2}, {proj.world2D.y:F2})\n" +
                                               $"  角误差: {proj.angularError:F3}\n" +
                                               $"  接缝位置: {proj.isOnSeam}\n" +
                                               $"  象限: {proj.seamQuadrant}";
                }

                if (projectionInfoPanel != null)
                {
                    projectionInfoPanel.SetActive(true);

                    if (projectionAngleText != null)
                        projectionAngleText.text = $"角度: {defect.angleOnSurface * Mathf.Rad2Deg:F1}°";

                    if (projectionUVText != null)
                        projectionUVText.text = $"UV: ({proj.uv.x:F3}, {proj.uv.y:F3})";

                    if (projectionErrorText != null)
                        projectionErrorText.text = $"角误差: {proj.angularError:F3}";
                }

                if (seamWarningIndicator != null)
                    seamWarningIndicator.enabled = proj.isOnSeam;

                if (seamWarningText != null)
                {
                    seamWarningText.enabled = proj.isOnSeam;
                    if (proj.isOnSeam)
                        seamWarningText.text = "⚠ 位于接缝处 - 已应用环绕修复";
                }

                if (detailProjectionPreview != null)
                {
                    Texture2D previewTex = CreateProjectionPreview(defect, proj);
                    detailProjectionPreview.texture = previewTex;
                }
            }

            HighlightDefectOnMap(index);
        }

        private Texture2D CreateProjectionPreview(DefectRecord defect, TunnelProjection.ProjectionResult proj)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    Color c = new Color(0.1f, 0.1f, 0.15f);

                    float tunnelRadius = 0.4f;
                    if (Mathf.Abs(dist - tunnelRadius) < 0.02f)
                        c = new Color(0.4f, 0.4f, 0.5f);

                    float defectAngle = Mathf.Atan2(dy, dx) + Mathf.PI;
                    float angleDiff = Mathf.Abs(Mathf.DeltaAngle(defectAngle * Mathf.Rad2Deg,
                                                                defect.angleOnSurface * Mathf.Rad2Deg));
                    if (angleDiff < 5f && dist > tunnelRadius * 0.5f)
                        c = Color.red;

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        private void HighlightDefectOnMap(int defectIndex)
        {
            if (projectedDefects == null || defectIndex < 0 || defectIndex >= projectedDefects.Count)
                return;

            var defect = projectedDefects[defectIndex];

            if (tunnelMapImage != null && tunnelGenerator != null)
            {
                float tunnelLength = tunnelGenerator.TotalLength;
                float viewCenter = defect.projection.uv.x;

                if (defect.projection.isOnSeam && defect.projection.uv.x > 0.5f)
                    viewCenter = defect.projection.uv.x - 1f;

                float halfView = 0.15f / currentZoom;
                float viewLeft = Mathf.Clamp01(viewCenter - halfView);
                float viewWidth = Mathf.Min(0.3f / currentZoom, 1f - viewLeft);

                tunnelMapImage.uvRect = new Rect(viewLeft, 0, viewWidth, 1);
            }
        }

        private void UpdateCharts()
        {
            if (currentSession == null) return;

            Dictionary<DefectType, int> typeCounts = new Dictionary<DefectType, int>();
            foreach (var d in currentSession.allDefects)
            {
                if (!typeCounts.ContainsKey(d.defectType)) typeCounts[d.defectType] = 0;
                typeCounts[d.defectType]++;
            }

            if (typeChartImage != null)
            {
                Texture2D typeChartTex = GenerateTypeChart(typeCounts);
                typeChartImage.sprite = Sprite.Create(typeChartTex,
                    new Rect(0, 0, typeChartTex.width, typeChartTex.height), Vector2.zero);
            }

            Dictionary<DefectSeverity, int> severityCounts = new Dictionary<DefectSeverity, int>();
            foreach (var d in currentSession.allDefects)
            {
                if (!severityCounts.ContainsKey(d.trueSeverity)) severityCounts[d.trueSeverity] = 0;
                severityCounts[d.trueSeverity]++;
            }

            if (severityChartImage != null)
            {
                Texture2D sevChartTex = GenerateSeverityChart(severityCounts);
                severityChartImage.sprite = Sprite.Create(sevChartTex,
                    new Rect(0, 0, sevChartTex.width, sevChartTex.height), Vector2.zero);
            }
        }

        private Texture2D GenerateTypeChart(Dictionary<DefectType, int> counts)
        {
            int width = 200;
            int height = 150;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            Color[] colors = new Color[]
            {
                new Color(0.9f, 0.2f, 0.2f),
                new Color(0.2f, 0.6f, 0.9f),
                new Color(0.9f, 0.7f, 0.2f),
                new Color(0.6f, 0.4f, 0.2f),
                new Color(0.8f, 0.3f, 0.8f),
                new Color(0.2f, 0.8f, 0.5f)
            };

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.12f));

            int total = 0;
            foreach (var kv in counts) total += kv.Value;

            int barWidth = width / counts.Count;
            int barIndex = 0;

            foreach (var kv in counts)
            {
                float ratio = (float)kv.Value / Mathf.Max(1, total);
                int barHeight = Mathf.RoundToInt(ratio * (height - 20));

                Color barColor = colors[barIndex % colors.Length];

                for (int y = 10; y < 10 + barHeight; y++)
                {
                    for (int x = barIndex * barWidth + 5; x < (barIndex + 1) * barWidth - 5; x++)
                    {
                        if (x >= 0 && x < width && y >= 0 && y < height)
                            tex.SetPixel(x, y, barColor);
                    }
                }

                barIndex++;
            }

            tex.Apply();
            return tex;
        }

        private Texture2D GenerateSeverityChart(Dictionary<DefectSeverity, int> counts)
        {
            int width = 200;
            int height = 150;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.12f));

            int total = 0;
            foreach (var kv in counts) total += kv.Value;

            float startAngle = -Mathf.PI / 2f;
            float currentAngle = startAngle;

            DefectSeverity[] severities = { DefectSeverity.Minor, DefectSeverity.Moderate,
                                            DefectSeverity.Severe, DefectSeverity.Critical };
            Color[] sevColors = { new Color(0.3f, 0.8f, 0.3f),
                                  new Color(0.9f, 0.8f, 0.2f),
                                  new Color(0.9f, 0.4f, 0.1f),
                                  new Color(0.9f, 0.2f, 0.2f) };

            Vector2 center = new Vector2(width / 2f, height / 2f);
            float radius = Mathf.Min(width, height) * 0.4f;

            foreach (var sev in severities)
            {
                if (!counts.ContainsKey(sev)) continue;

                float sliceAngle = (float)counts[sev] / total * Mathf.PI * 2f;

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        Vector2 toPixel = new Vector2(x - center.x, y - center.y);
                        float dist = toPixel.magnitude;
                        if (dist > radius) continue;

                        float angle = Mathf.Atan2(toPixel.y, toPixel.x);
                        if (angle < startAngle) angle += Mathf.PI * 2f;

                        float currentAngleNorm = currentAngle < startAngle ? currentAngle + Mathf.PI * 2f : currentAngle;

                        if (angle >= currentAngleNorm && angle < currentAngleNorm + sliceAngle)
                        {
                            Color c = sevColors[(int)sev - 1];
                            c.a = 1f;
                            tex.SetPixel(x, y, c);
                        }
                    }
                }

                currentAngle += sliceAngle;
            }

            tex.Apply();
            return tex;
        }

        private void CheckForSeamIssues()
        {
            if (currentSession == null) return;

            int seamDefectCount = 0;
            foreach (var defect in currentSession.allDefects)
            {
                if (IsNearSeam(defect))
                    seamDefectCount++;
            }

            if (seamDefectCount > 0)
            {
                Debug.Log($"[ReportUI] 检测到 {seamDefectCount} 个病害位于接缝附近，已自动应用环绕投影修复");
            }
        }

        private void OnSeamOverlayToggled(bool value)
        {
            showSeamOverlay = value;
            GenerateTunnelMap();
        }

        private void OnUnwrappedViewToggled(bool value)
        {
            showUnwrappedView = value;
        }

        private void OnMapZoomChanged(float value)
        {
            currentZoom = Mathf.Clamp(value, 0.5f, 5f);
            if (tunnelMapImage != null)
            {
                Rect rect = tunnelMapImage.uvRect;
                rect.width = currentZoom;
                tunnelMapImage.uvRect = rect;
            }
        }

        private void CenterMapOnVehicle()
        {
            if (tunnelMapImage == null || vehicle == null || tunnelGenerator == null) return;

            float progress = vehicle.CurrentDistance / tunnelGenerator.TotalLength;
            float halfView = 0.15f / currentZoom;
            float viewLeft = Mathf.Clamp01(progress - halfView);

            tunnelMapImage.uvRect = new Rect(viewLeft, 0, halfView * 2, 1);
        }

        private void ClearDefectList()
        {
            foreach (var obj in listItemObjects)
            {
                if (obj != null) Destroy(obj);
            }
            listItemObjects.Clear();
        }

        private void ExportTextReport()
        {
            if (inspectionReport == null) return;
            string path = System.IO.Path.Combine(Application.persistentDataPath,
                $"InspectionReport_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt");
            inspectionReport.SaveReportToFile(path);
            Debug.Log($"报告已导出: {path}");
        }

        private void ExportCSVReport()
        {
            if (inspectionReport == null) return;
            string path = System.IO.Path.Combine(Application.persistentDataPath,
                $"InspectionData_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            inspectionReport.SaveCSVToFile(path);
            Debug.Log($"CSV已导出: {path}");
        }

        private void ExportMapImage()
        {
            if (currentMapTexture == null) return;

            string path = System.IO.Path.Combine(Application.persistentDataPath,
                $"TunnelMap_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");

            byte[] bytes = currentMapTexture.EncodeToPNG();
            System.IO.File.WriteAllBytes(path, bytes);
            Debug.Log($"隧道地图已导出: {path}");
        }

        public void ShowTrendComparison(HistoricalRecord historicalRecord)
        {
            if (historicalRecord == null) return;

            Debug.Log($"[ReportUI] 显示历史记录对比: {historicalRecord.GetSummary()}");

            if (trendUI != null)
            {
                trendUI.ShowPanel();
            }

            ShowComparisonOverlay(historicalRecord);
        }

        private void ShowComparisonOverlay(HistoricalRecord historicalRecord)
        {
            if (currentSession == null) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("═══════════ 历史对比 ═══════════");
            sb.AppendLine();
            sb.AppendLine($"历史记录: {historicalRecord.inspectionDate:yyyy-MM-dd}");
            sb.AppendLine($"历史工况: {historicalRecord.condition?.name ?? "未知"}");
            sb.AppendLine($"当前记录: {System.DateTime.Now:yyyy-MM-dd}");
            sb.AppendLine($"当前工况: {conditionManager?.GetCurrentConditionSummary() ?? "未知"}");
            sb.AppendLine();
            sb.AppendLine($"            历史   当前   变化");
            sb.AppendLine($"──────────────────────────────");
            sb.AppendLine($"总病害:   {historicalRecord.totalDefects,5}  {currentSession.totalDefectsCount,5}  " +
                        $"{(currentSession.totalDefectsCount - historicalRecord.totalDefects >= 0 ? "+" : "")}" +
                        $"{currentSession.totalDefectsCount - historicalRecord.totalDefects}");
            sb.AppendLine($"紧急:     {historicalRecord.criticalDefects,5}  {CountSeverity(currentSession.allDefects, DefectSeverity.Critical),5}");
            sb.AppendLine($"严重:     {historicalRecord.severeDefects,5}  {CountSeverity(currentSession.allDefects, DefectSeverity.Severe),5}");
            sb.AppendLine($"中等:     {historicalRecord.moderateDefects,5}  {CountSeverity(currentSession.allDefects, DefectSeverity.Moderate),5}");
            sb.AppendLine($"轻微:     {historicalRecord.minorDefects,5}  {CountSeverity(currentSession.allDefects, DefectSeverity.Minor),5}");
            sb.AppendLine();
            sb.AppendLine($"得分:     {historicalRecord.totalScore,5:F0}  {currentSession.totalScore,5:F0}  " +
                        $"{(currentSession.totalScore - historicalRecord.totalScore >= 0 ? "+" : "")}" +
                        $"{currentSession.totalScore - historicalRecord.totalScore:F1}");

            Debug.Log(sb.ToString());
        }

        private int CountSeverity(List<DefectRecord> defects, DefectSeverity severity)
        {
            int count = 0;
            foreach (var d in defects)
            {
                if (d.trueSeverity == severity) count++;
            }
            return count;
        }

        public void AddCurrentSessionToHistory()
        {
            if (historicalDataManager == null || currentSession == null) return;

            WorkingCondition condition = conditionManager != null ? conditionManager.currentCondition : WorkingCondition.Normal();
            historicalDataManager.AddRecordFromSession(currentSession, condition);

            Debug.Log("[ReportUI] 当前会话已添加到历史记录");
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
            if (currentMapTexture != null)
                Destroy(currentMapTexture);
        }
    }
}
