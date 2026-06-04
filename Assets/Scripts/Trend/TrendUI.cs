using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class TrendUI : MonoBehaviour
    {
        public static TrendUI Instance { get; private set; }

        [Header("Main Panel")]
        public GameObject trendPanel;
        public Button toggleButton;
        public Button closeButton;

        [Header("Chart Display")]
        public RawImage chartImage;
        public Text chartTitleText;
        public Image chartBackground;

        [Header("Chart Type Selection")]
        public Button totalDefectsButton;
        public Button scoreButton;
        public Button defectByTypeButton;
        public Button severityButton;
        public Button conditionButton;

        [Header("Trend Information")]
        public Text trendDirectionText;
        public Text trendRateText;
        public Text trendSummaryText;

        [Header("Warnings")]
        public Text warningsText;
        public GameObject warningsPanel;

        [Header("Historical Records")]
        public Transform recordsListContent;
        public GameObject recordItemPrefab;

        [Header("References")]
        public TrendAnalyzer analyzer;
        public TrendChartGenerator chartGenerator;
        public HistoricalDataManager historyManager;
        public ConditionManager conditionManager;

        [Header("Colors")]
        public Color selectedButtonColor = new Color(0.2f, 0.6f, 0.9f);
        public Color normalButtonColor = new Color(0.3f, 0.3f, 0.4f);

        [Header("Settings")]
        public bool showOnStart = false;

        private TrendDataType currentDataType = TrendDataType.TotalDefects;
        private List<Button> chartTypeButtons;
        private List<GameObject> recordItems = new List<GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            chartTypeButtons = new List<Button>
            {
                totalDefectsButton, scoreButton, defectByTypeButton,
                severityButton, conditionButton
            };
        }

        private void Start()
        {
            EnsureReferences();

            if (toggleButton != null)
                toggleButton.onClick.AddListener(ToggleTrendPanel);

            if (closeButton != null)
                closeButton.onClick.AddListener(HidePanel);

            SetupChartTypeButtons();

            if (trendPanel != null)
                trendPanel.SetActive(showOnStart);

            if (showOnStart)
            {
                RefreshTrendData();
            }
        }

        private void EnsureReferences()
        {
            if (analyzer == null)
                analyzer = FindObjectOfType<TrendAnalyzer>();

            if (historyManager == null)
                historyManager = FindObjectOfType<HistoricalDataManager>();

            if (conditionManager == null)
                conditionManager = FindObjectOfType<ConditionManager>();

            if (chartGenerator == null)
                chartGenerator = GetComponent<TrendChartGenerator>() ?? gameObject.AddComponent<TrendChartGenerator>();
        }

        private void SetupChartTypeButtons()
        {
            if (totalDefectsButton != null)
                totalDefectsButton.onClick.AddListener(() => SetChartType(TrendDataType.TotalDefects));

            if (scoreButton != null)
                scoreButton.onClick.AddListener(() => SetChartType(TrendDataType.Score));

            if (defectByTypeButton != null)
                defectByTypeButton.onClick.AddListener(() => SetChartType(TrendDataType.DefectByType));

            if (severityButton != null)
                severityButton.onClick.AddListener(() => SetChartType(TrendDataType.SeverityDistribution));

            if (conditionButton != null)
                conditionButton.onClick.AddListener(() => SetChartType(TrendDataType.ConditionImpact));
        }

        public void ToggleTrendPanel()
        {
            if (trendPanel == null) return;

            bool isActive = trendPanel.activeSelf;
            trendPanel.SetActive(!isActive);

            if (!isActive)
            {
                RefreshTrendData();
            }
        }

        public void ShowPanel()
        {
            if (trendPanel != null)
            {
                trendPanel.SetActive(true);
                RefreshTrendData();
            }
        }

        public void HidePanel()
        {
            if (trendPanel != null)
                trendPanel.SetActive(false);
        }

        public void SetChartType(TrendDataType type)
        {
            currentDataType = type;
            UpdateButtonStates();
            GenerateChart();
        }

        private void UpdateButtonStates()
        {
            Dictionary<TrendDataType, Button> typeButtonMap = new Dictionary<TrendDataType, Button>
            {
                { TrendDataType.TotalDefects, totalDefectsButton },
                { TrendDataType.Score, scoreButton },
                { TrendDataType.DefectByType, defectByTypeButton },
                { TrendDataType.SeverityDistribution, severityButton },
                { TrendDataType.ConditionImpact, conditionButton }
            };

            foreach (var map in typeButtonMap)
            {
                if (map.Value != null)
                {
                    var colors = map.Value.colors;
                    colors.normalColor = map.Key == currentDataType ? selectedButtonColor : normalButtonColor;
                    colors.selectedColor = colors.normalColor;
                    map.Value.colors = colors;
                }
            }
        }

        public void RefreshTrendData()
        {
            EnsureReferences();

            if (analyzer == null) return;

            UpdateTrendInfo();
            UpdateWarnings();
            UpdateRecordsList();
            UpdateButtonStates();
            GenerateChart();
        }

        private void UpdateTrendInfo()
        {
            if (historyManager == null || analyzer == null) return;

            var trendDir = analyzer.GetOverallTrend();
            string dirString = "";
            Color dirColor = Color.white;

            switch (trendDir)
            {
                case TrendDirection.Improving:
                    dirString = "✓ 改善中";
                    dirColor = new Color(0.3f, 0.9f, 0.4f);
                    break;
                case TrendDirection.Stable:
                    dirString = "— 稳定";
                    dirColor = new Color(0.8f, 0.8f, 0.4f);
                    break;
                case TrendDirection.Deteriorating:
                    dirString = "⚠ 恶化中";
                    dirColor = new Color(0.9f, 0.4f, 0.4f);
                    break;
                default:
                    dirString = "? 数据不足";
                    dirColor = Color.gray;
                    break;
            }

            if (trendDirectionText != null)
            {
                trendDirectionText.text = dirString;
                trendDirectionText.color = dirColor;
            }

            if (trendRateText != null)
            {
                float defectRate = analyzer.GetTrendRatePerMonth(TrendDataType.TotalDefects);
                float scoreRate = analyzer.GetTrendRatePerMonth(TrendDataType.Score);

                string rateStr = "";
                if (Mathf.Abs(defectRate) > 0.01f)
                {
                    rateStr += $"病害数: {(defectRate >= 0 ? "+" : "")}{defectRate:F1}/月\n";
                }
                if (Mathf.Abs(scoreRate) > 0.01f)
                {
                    rateStr += $"得分: {(scoreRate >= 0 ? "+" : "")}{scoreRate:F1}/月";
                }
                if (rateStr == "")
                {
                    rateStr = "变化率: 平稳";
                }

                trendRateText.text = rateStr;
            }

            if (trendSummaryText != null && historyManager.records.Count >= 2)
            {
                var latest = historyManager.GetLatestRecord();
                var oldest = historyManager.GetOldestRecord();

                if (latest != null && oldest != null)
                {
                    int defectChange = latest.totalDefects - oldest.totalDefects;
                    float scoreChange = latest.totalScore - oldest.totalScore;

                    string condition = conditionManager != null ?
                        conditionManager.GetCurrentConditionSummary() : "未知";

                    trendSummaryText.text =
                        $"隧道: {historyManager.tunnelName}\n" +
                        $"记录跨度: {historyManager.GetTotalRecordsCount()} 次巡检\n" +
                        $"最早: {oldest.inspectionDate:yyyy-MM-dd}\n" +
                        $"最新: {latest.inspectionDate:yyyy-MM-dd}\n" +
                        $"当前工况: {condition}\n" +
                        $"----------------\n" +
                        $"病害变化: {(defectChange >= 0 ? "+" : "")}{defectChange} 处\n" +
                        $"得分变化: {(scoreChange >= 0 ? "+" : "")}{scoreChange:F1} 分";
                }
            }
        }

        private void UpdateWarnings()
        {
            if (analyzer == null || warningsText == null || warningsPanel == null) return;

            var warnings = analyzer.GetTrendWarnings();

            if (warnings.Count == 0)
            {
                warningsPanel.SetActive(false);
                return;
            }

            warningsPanel.SetActive(true);

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("风险预警:");
            sb.AppendLine();

            foreach (var warning in warnings)
            {
                sb.AppendLine(warning);
                sb.AppendLine();
            }

            warningsText.text = sb.ToString();
        }

        private void UpdateRecordsList()
        {
            if (historyManager == null || recordsListContent == null) return;

            foreach (var item in recordItems)
            {
                Destroy(item);
            }
            recordItems.Clear();

            var records = historyManager.records;
            if (records == null || records.Count == 0) return;

            for (int i = 0; i < records.Count; i++)
            {
                GameObject itemObj = Instantiate(recordItemPrefab, recordsListContent);
                recordItems.Add(itemObj);

                HistoricalRecord record = records[i];

                Text[] texts = itemObj.GetComponentsInChildren<Text>();
                if (texts.Length >= 3)
                {
                    texts[0].text = record.inspectionDate.ToString("yyyy-MM-dd");
                    texts[1].text = record.condition != null ? record.condition.name : "未知";
                    texts[2].text = $"{record.totalDefects}处 | {record.totalScore:F0}分";

                    Color bgColor = GetRecordColor(record);
                    Image bgImage = itemObj.GetComponent<Image>();
                    if (bgImage != null)
                    {
                        bgColor.a = 0.3f;
                        bgImage.color = bgColor;
                    }
                }

                Button button = itemObj.GetComponent<Button>();
                if (button != null)
                {
                    int index = i;
                    button.onClick.AddListener(() => ShowRecordDetail(index));
                }
            }
        }

        private Color GetRecordColor(HistoricalRecord record)
        {
            if (record.condition == null) return Color.gray;

            switch (record.condition.type)
            {
                case WorkingConditionType.Normal:
                    return new Color(0.3f, 0.8f, 0.4f);
                case WorkingConditionType.RainySeason:
                    return new Color(0.3f, 0.6f, 1f);
                case WorkingConditionType.TrainVibration:
                    return new Color(0.9f, 0.6f, 0.3f);
                case WorkingConditionType.CombinedStress:
                    return new Color(0.9f, 0.4f, 0.4f);
                case WorkingConditionType.FreezeThaw:
                    return new Color(0.5f, 0.8f, 0.9f);
                default:
                    return Color.gray;
            }
        }

        private void ShowRecordDetail(int index)
        {
            if (historyManager == null) return;

            var record = historyManager.GetRecordAt(index);
            if (record == null) return;

            Debug.Log($"[TrendUI] 查看记录详情: {record.GetSummary()}");
            if (ReportUI.Instance != null)
            {
                ReportUI.Instance.ShowTrendComparison(record);
            }
        }

        private void GenerateChart()
        {
            if (chartGenerator == null || chartImage == null) return;

            Texture2D chart = chartGenerator.GenerateChart(currentDataType, analyzer);
            if (chart != null)
            {
                chartImage.texture = chart;
                chartImage.color = Color.white;
            }

            if (chartTitleText != null)
            {
                chartTitleText.text = GetChartTitle(currentDataType);
            }
        }

        private string GetChartTitle(TrendDataType type)
        {
            switch (type)
            {
                case TrendDataType.TotalDefects: return "总病害数量趋势";
                case TrendDataType.Score: return "巡检得分趋势";
                case TrendDataType.DefectByType: return "各类型病害趋势";
                case TrendDataType.SeverityDistribution: return "严重等级分布趋势";
                case TrendDataType.ConditionImpact: return "工况影响分析";
                default: return "趋势图";
            }
        }

        public void ExportTrendReport()
        {
            if (historyManager == null) return;

            string report = historyManager.GenerateTrendReport();
            Debug.Log(report);

            string filename = $"TrendReport_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt";
            string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
            System.IO.File.WriteAllText(path, report, System.Text.Encoding.UTF8);
            Debug.Log($"[TrendUI] 趋势报告已导出: {path}");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F10))
            {
                ToggleTrendPanel();
            }
        }
    }
}
