using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    [System.Serializable]
    public class TrendPoint
    {
        public float xValue;
        public float yValue;
        public string xLabel;
        public string yLabel;
        public System.DateTime date;
        public HistoricalRecord record;
        public Color color;

        public TrendPoint(float x, float y, string label = "")
        {
            xValue = x;
            yValue = y;
            xLabel = label;
            color = Color.white;
        }

        public TrendPoint(float x, float y, System.DateTime date, string label = "")
        {
            xValue = x;
            yValue = y;
            this.date = date;
            xLabel = label;
            color = Color.white;
        }
    }

    [System.Serializable]
    public class TrendDataSet
    {
        public string name;
        public Color lineColor;
        public Color fillColor;
        public List<TrendPoint> points;
        public float lineWidth = 2f;
        public bool showPoints = true;
        public bool showLine = true;

        public TrendDataSet()
        {
            points = new List<TrendPoint>();
            lineColor = Color.white;
            fillColor = new Color(1, 1, 1, 0.2f);
        }
    }

    [System.Serializable]
    public enum TrendDirection
    {
        Improving,
        Stable,
        Deteriorating,
        Unknown
    }

    public class TrendAnalyzer : MonoBehaviour
    {
        public static TrendAnalyzer Instance { get; private set; }

        [Header("References")]
        public HistoricalDataManager historicalDataManager;

        [Header("Analysis Settings")]
        public int minimumRecordsForTrend = 3;
        public float stableThreshold = 0.1f;
        public float deteriorationAlertThreshold = 0.3f;

        public System.Action OnTrendUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public List<TrendDataSet> GenerateTrendData(TrendDataType dataType)
        {
            if (historicalDataManager == null || historicalDataManager.records.Count < 2)
                return new List<TrendDataSet>();

            var records = new List<HistoricalRecord>(historicalDataManager.records);
            records.Reverse();

            List<TrendDataSet> datasets = new List<TrendDataSet>();

            switch (dataType)
            {
                case TrendDataType.TotalDefects:
                    datasets.Add(CreateTotalDefectsTrend(records));
                    break;
                case TrendDataType.Score:
                    datasets.Add(CreateScoreTrend(records));
                    break;
                case TrendDataType.DefectByType:
                    datasets.AddRange(CreateDefectTypeTrends(records));
                    break;
                case TrendDataType.SeverityDistribution:
                    datasets.AddRange(CreateSeverityTrends(records));
                    break;
                case TrendDataType.ConditionImpact:
                    datasets.AddRange(CreateConditionImpactTrend(records));
                    break;
                case TrendDataType.AllMetrics:
                    datasets.Add(CreateTotalDefectsTrend(records));
                    datasets.Add(CreateScoreTrend(records));
                    datasets.AddRange(CreateDefectTypeTrends(records));
                    break;
            }

            OnTrendUpdated?.Invoke();
            return datasets;
        }

        private TrendDataSet CreateTotalDefectsTrend(List<HistoricalRecord> records)
        {
            TrendDataSet dataset = new TrendDataSet
            {
                name = "总病害数",
                lineColor = new Color(1f, 0.3f, 0.3f),
                fillColor = new Color(1f, 0.3f, 0.3f, 0.2f)
            };

            for (int i = 0; i < records.Count; i++)
            {
                float x = i;
                float y = records[i].totalDefects;
                string label = records[i].inspectionDate.ToString("yyyy-MM");
                dataset.points.Add(new TrendPoint(x, y, records[i].inspectionDate, label));
            }

            return dataset;
        }

        private TrendDataSet CreateScoreTrend(List<HistoricalRecord> records)
        {
            TrendDataSet dataset = new TrendDataSet
            {
                name = "巡检得分",
                lineColor = new Color(0.3f, 0.8f, 0.4f),
                fillColor = new Color(0.3f, 0.8f, 0.4f, 0.2f)
            };

            for (int i = 0; i < records.Count; i++)
            {
                float x = i;
                float y = records[i].totalScore;
                string label = records[i].inspectionDate.ToString("yyyy-MM");
                dataset.points.Add(new TrendPoint(x, y, records[i].inspectionDate, label));
            }

            return dataset;
        }

        private List<TrendDataSet> CreateDefectTypeTrends(List<HistoricalRecord> records)
        {
            List<TrendDataSet> datasets = new List<TrendDataSet>();

            Color[] colors = new Color[]
            {
                new Color(1f, 0.3f, 0.3f),
                new Color(0.3f, 0.6f, 1f),
                new Color(1f, 0.8f, 0.3f),
                new Color(0.8f, 0.3f, 0.8f),
                new Color(0.3f, 0.8f, 0.8f),
                new Color(0.8f, 0.5f, 0.3f)
            };

            DefectType[] types = (DefectType[])System.Enum.GetValues(typeof(DefectType));

            for (int t = 0; t < types.Length; t++)
            {
                DefectType type = types[t];
                TrendDataSet dataset = new TrendDataSet
                {
                    name = GetDefectTypeName(type),
                    lineColor = colors[t % colors.Length],
                    fillColor = new Color(colors[t % colors.Length].r, colors[t % colors.Length].g, colors[t % colors.Length].b, 0.15f)
                };

                for (int i = 0; i < records.Count; i++)
                {
                    float x = i;
                    float y = records[i].defectTypeCounts.ContainsKey(type) ? records[i].defectTypeCounts[type] : 0;
                    string label = records[i].inspectionDate.ToString("MM-dd");
                    dataset.points.Add(new TrendPoint(x, y, records[i].inspectionDate, label));
                }

                datasets.Add(dataset);
            }

            return datasets;
        }

        private List<TrendDataSet> CreateSeverityTrends(List<HistoricalRecord> records)
        {
            List<TrendDataSet> datasets = new List<TrendDataSet>();

            TrendDataSet critical = new TrendDataSet
            {
                name = "紧急",
                lineColor = new Color(1f, 0.2f, 0.2f),
                fillColor = new Color(1f, 0.2f, 0.2f, 0.2f)
            };

            TrendDataSet severe = new TrendDataSet
            {
                name = "严重",
                lineColor = new Color(1f, 0.5f, 0.2f),
                fillColor = new Color(1f, 0.5f, 0.2f, 0.2f)
            };

            TrendDataSet moderate = new TrendDataSet
            {
                name = "中等",
                lineColor = new Color(1f, 0.9f, 0.2f),
                fillColor = new Color(1f, 0.9f, 0.2f, 0.2f)
            };

            TrendDataSet minor = new TrendDataSet
            {
                name = "轻微",
                lineColor = new Color(0.3f, 0.8f, 0.3f),
                fillColor = new Color(0.3f, 0.8f, 0.3f, 0.2f)
            };

            for (int i = 0; i < records.Count; i++)
            {
                float x = i;
                var record = records[i];

                critical.points.Add(new TrendPoint(x, record.criticalDefects, record.inspectionDate));
                severe.points.Add(new TrendPoint(x, record.severeDefects, record.inspectionDate));
                moderate.points.Add(new TrendPoint(x, record.moderateDefects, record.inspectionDate));
                minor.points.Add(new TrendPoint(x, record.minorDefects, record.inspectionDate));
            }

            datasets.Add(critical);
            datasets.Add(severe);
            datasets.Add(moderate);
            datasets.Add(minor);

            return datasets;
        }

        private List<TrendDataSet> CreateConditionImpactTrend(List<HistoricalRecord> records)
        {
            List<TrendDataSet> datasets = new List<TrendDataSet>();

            TrendDataSet normalImpact = new TrendDataSet
            {
                name = "正常工况",
                lineColor = new Color(0.3f, 0.8f, 0.3f),
                fillColor = new Color(0.3f, 0.8f, 0.3f, 0.2f)
            };

            TrendDataSet rainyImpact = new TrendDataSet
            {
                name = "雨季影响",
                lineColor = new Color(0.3f, 0.6f, 1f),
                fillColor = new Color(0.3f, 0.6f, 1f, 0.2f)
            };

            TrendDataSet vibrationImpact = new TrendDataSet
            {
                name = "振动影响",
                lineColor = new Color(1f, 0.5f, 0.3f),
                fillColor = new Color(1f, 0.5f, 0.3f, 0.2f)
            };

            for (int i = 0; i < records.Count; i++)
            {
                float x = i;
                var record = records[i];
                float baseDefects = record.totalDefects;

                if (record.condition != null)
                {
                    switch (record.condition.type)
                    {
                        case WorkingConditionType.Normal:
                            normalImpact.points.Add(new TrendPoint(x, baseDefects, record.inspectionDate));
                            rainyImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            vibrationImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            break;
                        case WorkingConditionType.RainySeason:
                            normalImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            rainyImpact.points.Add(new TrendPoint(x, baseDefects, record.inspectionDate));
                            vibrationImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            break;
                        case WorkingConditionType.TrainVibration:
                        case WorkingConditionType.CombinedStress:
                            normalImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            rainyImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            vibrationImpact.points.Add(new TrendPoint(x, baseDefects, record.inspectionDate));
                            break;
                        default:
                            normalImpact.points.Add(new TrendPoint(x, baseDefects, record.inspectionDate));
                            rainyImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            vibrationImpact.points.Add(new TrendPoint(x, 0, record.inspectionDate));
                            break;
                    }
                }
            }

            datasets.Add(normalImpact);
            datasets.Add(rainyImpact);
            datasets.Add(vibrationImpact);

            return datasets;
        }

        public TrendDirection GetOverallTrend()
        {
            if (historicalDataManager == null || historicalDataManager.records.Count < minimumRecordsForTrend)
                return TrendDirection.Unknown;

            var records = historicalDataManager.records;
            int recentCount = Mathf.Min(3, records.Count);

            float recentAvg = 0f;
            float oldAvg = 0f;

            for (int i = 0; i < recentCount; i++)
            {
                recentAvg += records[i].totalDefects;
            }
            recentAvg /= recentCount;

            for (int i = records.Count - recentCount; i < records.Count; i++)
            {
                oldAvg += records[i].totalDefects;
            }
            oldAvg /= recentCount;

            float change = (recentAvg - oldAvg) / oldAvg;

            if (Mathf.Abs(change) < stableThreshold)
                return TrendDirection.Stable;
            if (change > 0)
                return TrendDirection.Deteriorating;
            return TrendDirection.Improving;
        }

        public List<string> GetTrendWarnings()
        {
            List<string> warnings = new List<string>();

            if (historicalDataManager == null || historicalDataManager.records.Count < minimumRecordsForTrend)
                return warnings;

            var records = historicalDataManager.records;
            var latest = records[0];

            if (latest.criticalDefects >= 3)
            {
                warnings.Add($"⚠️ 紧急病害数量较多 ({latest.criticalDefects}处)，建议立即处理。");
            }

            if (latest.condition != null && latest.condition.type != WorkingConditionType.Normal)
            {
                if (latest.totalDefects > 30)
                {
                    warnings.Add($"⚠️ 当前处于{latest.condition.name}，病害数量显著增加。");
                }
            }

            if (GetOverallTrend() == TrendDirection.Deteriorating)
            {
                warnings.Add("⚠️ 病害发展趋势呈恶化状态，建议加强监测频率。");
            }

            if (latest.defectTypeCounts.ContainsKey(DefectType.WaterLeakage) &&
                latest.defectTypeCounts[DefectType.WaterLeakage] > 8)
            {
                warnings.Add("⚠️ 渗水病害较多，建议检查防水系统。");
            }

            if (latest.defectTypeCounts.ContainsKey(DefectType.Crack) &&
                latest.defectTypeCounts[DefectType.Crack] > 10)
            {
                warnings.Add("⚠️ 裂缝病害较多，建议评估结构安全性。");
            }

            if (latest.severeDefects + latest.criticalDefects > latest.totalDefects * 0.4f)
            {
                warnings.Add("⚠️ 严重及以上等级病害占比较高 (>40%)。");
            }

            return warnings;
        }

        public float GetTrendRatePerMonth(TrendDataType dataType)
        {
            if (historicalDataManager == null || historicalDataManager.records.Count < minimumRecordsForTrend)
                return 0f;

            var datasets = GenerateTrendData(dataType);
            if (datasets.Count == 0 || datasets[0].points.Count < 2)
                return 0f;

            var points = datasets[0].points;
            int count = points.Count;

            float firstValue = 0f;
            float lastValue = 0f;
            float months = 0f;

            int take = Mathf.Min(6, count);

            for (int i = 0; i < take; i++)
            {
                lastValue += points[count - 1 - i].yValue;
            }
            lastValue /= take;

            for (int i = 0; i < take; i++)
            {
                firstValue += points[i].yValue;
            }
            firstValue /= take;

            months = (float)(points[count - 1].date - points[0].date).TotalDays / 30f;

            if (months <= 0) return 0;
            return (lastValue - firstValue) / months;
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
                case DefectType.JointDamage: return "接缝";
                default: return "未知";
            }
        }
    }

    public enum TrendDataType
    {
        TotalDefects,
        Score,
        DefectByType,
        SeverityDistribution,
        ConditionImpact,
        AllMetrics
    }
}
