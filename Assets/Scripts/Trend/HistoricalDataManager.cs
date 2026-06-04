using UnityEngine;
using System.Collections.Generic;
using System.Text;

namespace TunnelInspection
{
    [System.Serializable]
    public class HistoricalRecord
    {
        public string recordId;
        public System.DateTime inspectionDate;
        public WorkingCondition condition;
        public string tunnelName;
        public float tunnelLength;

        public List<DefectRecord> defects;
        public int totalDefects;
        public int criticalDefects;
        public int severeDefects;
        public int moderateDefects;
        public int minorDefects;

        public float totalScore;
        public float completenessScore;
        public float accuracyScore;
        public float timeScore;

        public Dictionary<DefectType, int> defectTypeCounts;
        public Dictionary<DefectSeverity, int> severityCounts;

        public HistoricalRecord()
        {
            recordId = System.Guid.NewGuid().ToString();
            inspectionDate = System.DateTime.Now;
            defects = new List<DefectRecord>();
            defectTypeCounts = new Dictionary<DefectType, int>();
            severityCounts = new Dictionary<DefectSeverity, int>();
        }

        public static HistoricalRecord FromSession(InspectionSession session, WorkingCondition condition, string tunnelName = "主隧道")
        {
            HistoricalRecord record = new HistoricalRecord
            {
                inspectionDate = System.DateTime.Now,
                condition = condition,
                tunnelName = tunnelName,
                tunnelLength = session.totalDistance,
                totalDefects = session.totalDefectsCount,
                totalScore = session.totalScore,
                completenessScore = session.completenessScore,
                accuracyScore = session.accuracyScore,
                timeScore = session.timeScore,
                defects = new List<DefectRecord>(session.allDefects)
            };

            foreach (var defect in session.allDefects)
            {
                if (!record.defectTypeCounts.ContainsKey(defect.defectType))
                    record.defectTypeCounts[defect.defectType] = 0;
                record.defectTypeCounts[defect.defectType]++;

                if (!record.severityCounts.ContainsKey(defect.trueSeverity))
                    record.severityCounts[defect.trueSeverity] = 0;
                record.severityCounts[defect.trueSeverity]++;

                switch (defect.trueSeverity)
                {
                    case DefectSeverity.Minor: record.minorDefects++; break;
                    case DefectSeverity.Moderate: record.moderateDefects++; break;
                    case DefectSeverity.Severe: record.severeDefects++; break;
                    case DefectSeverity.Critical: record.criticalDefects++; break;
                }
            }

            return record;
        }

        public string GetSummary()
        {
            return $"[{inspectionDate:yyyy-MM-dd}] {condition?.name ?? "未知"} - {totalDefects}处病害, 得分:{totalScore:F0}";
        }
    }

    public class HistoricalDataManager : MonoBehaviour
    {
        public static HistoricalDataManager Instance { get; private set; }

        [Header("Data")]
        public List<HistoricalRecord> records = new List<HistoricalRecord>();
        public string tunnelName = "地铁1号线南段";

        [Header("Auto Generation")]
        public bool autoGenerateHistoricalData = true;
        public int historicalRecordCount = 12;
        public int monthsBack = 12;

        [Header("Storage")]
        public string saveFileName = "tunnel_history.json";
        public bool autoSave = true;

        public System.Action<HistoricalRecord> OnRecordAdded;
        public System.Action OnRecordsUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadRecords();
        }

        private void Start()
        {
            if (autoGenerateHistoricalData && records.Count == 0)
            {
                GenerateSyntheticHistoricalData();
            }
        }

        public void AddRecord(HistoricalRecord record)
        {
            records.Add(record);
            records.Sort((a, b) => b.inspectionDate.CompareTo(a.inspectionDate));

            OnRecordAdded?.Invoke(record);
            OnRecordsUpdated?.Invoke();

            if (autoSave)
                SaveRecords();

            Debug.Log($"[HistoricalDataManager] 已添加巡检记录: {record.GetSummary()}");
        }

        public void AddRecordFromSession(InspectionSession session, WorkingCondition condition)
        {
            var record = HistoricalRecord.FromSession(session, condition, tunnelName);
            AddRecord(record);
        }

        public List<HistoricalRecord> GetRecordsByDateRange(System.DateTime start, System.DateTime end)
        {
            List<HistoricalRecord> result = new List<HistoricalRecord>();
            foreach (var record in records)
            {
                if (record.inspectionDate >= start && record.inspectionDate <= end)
                    result.Add(record);
            }
            return result;
        }

        public List<HistoricalRecord> GetRecordsByCondition(WorkingConditionType type)
        {
            List<HistoricalRecord> result = new List<HistoricalRecord>();
            foreach (var record in records)
            {
                if (record.condition != null && record.condition.type == type)
                    result.Add(record);
            }
            return result;
        }

        public HistoricalRecord GetLatestRecord()
        {
            if (records.Count == 0) return null;
            return records[0];
        }

        public HistoricalRecord GetRecordAt(int index)
        {
            if (index < 0 || index >= records.Count) return null;
            return records[index];
        }

        public HistoricalRecord GetOldestRecord()
        {
            if (records.Count == 0) return null;
            return records[records.Count - 1];
        }

        public void GenerateSyntheticHistoricalData()
        {
            records.Clear();

            var conditions = new WorkingCondition[]
            {
                WorkingCondition.Normal(),
                WorkingCondition.RainySeason(10),
                WorkingCondition.Normal(),
                WorkingCondition.TrainVibration(0.8f),
                WorkingCondition.Normal(),
                WorkingCondition.RainySeason(20),
                WorkingCondition.RainySeason(30),
                WorkingCondition.Normal(),
                WorkingCondition.TrainVibration(1.0f),
                WorkingCondition.CombinedStress(0.8f),
                WorkingCondition.Normal(),
                WorkingCondition.TrainVibration(1.5f)
            };

            for (int i = 0; i < historicalRecordCount; i++)
            {
                var record = GenerateSyntheticRecord(conditions[i % conditions.Length], i);
                records.Add(record);
            }

            records.Sort((a, b) => b.inspectionDate.CompareTo(a.inspectionDate));
            OnRecordsUpdated?.Invoke();

            Debug.Log($"[HistoricalDataManager] 已生成 {records.Count} 条合成历史数据");
        }

        private HistoricalRecord GenerateSyntheticRecord(WorkingCondition condition, int monthsAgo)
        {
            HistoricalRecord record = new HistoricalRecord
            {
                inspectionDate = System.DateTime.Now.AddMonths(-monthsAgo),
                condition = condition,
                tunnelName = tunnelName,
                tunnelLength = 200f,
                defectTypeCounts = new Dictionary<DefectType, int>(),
                severityCounts = new Dictionary<DefectSeverity, int>()
            };

            float baseDefects = 20f;
            float severityMultiplier = monthsAgo / (float)historicalRecordCount;
            float trendMultiplier = 1f - severityMultiplier * 0.6f;

            record.totalDefects = Mathf.RoundToInt(baseDefects * trendMultiplier *
                (0.8f + Random.Range(-0.2f, 0.4f)));

            for (int i = 0; i < record.totalDefects; i++)
            {
                DefectType type = (DefectType)Random.Range(0, 6);
                DefectSeverity severity = GenerateSeverity(trendMultiplier, condition);

                if (!record.defectTypeCounts.ContainsKey(type))
                    record.defectTypeCounts[type] = 0;
                record.defectTypeCounts[type]++;

                if (!record.severityCounts.ContainsKey(severity))
                    record.severityCounts[severity] = 0;
                record.severityCounts[severity]++;

                switch (severity)
                {
                    case DefectSeverity.Minor: record.minorDefects++; break;
                    case DefectSeverity.Moderate: record.moderateDefects++; break;
                    case DefectSeverity.Severe: record.severeDefects++; break;
                    case DefectSeverity.Critical: record.criticalDefects++; break;
                }
            }

            record.totalScore = Mathf.Clamp(
                60f + trendMultiplier * 30f + Random.Range(-10f, 10f),
                40f, 100f);

            record.completenessScore = Mathf.Clamp(record.totalScore + Random.Range(-5f, 5f), 50f, 100f);
            record.accuracyScore = Mathf.Clamp(record.totalScore + Random.Range(-5f, 5f), 50f, 100f);
            record.timeScore = Mathf.Clamp(70f + Random.Range(-15f, 30f), 50f, 100f);

            return record;
        }

        private DefectSeverity GenerateSeverity(float trend, WorkingCondition condition)
        {
            float severityBonus = (1f - trend) * 0.3f;
            float conditionBonus = condition.crackSeverityMultiplier > 1f ? 0.2f : 0f;

            float roll = Random.Range(0f, 1f) + severityBonus + conditionBonus;

            if (roll > 0.95f) return DefectSeverity.Critical;
            if (roll > 0.75f) return DefectSeverity.Severe;
            if (roll > 0.45f) return DefectSeverity.Moderate;
            return DefectSeverity.Minor;
        }

        public void SaveRecords()
        {
            string json = JsonUtility.ToJson(this, true);
            string path = System.IO.Path.Combine(Application.persistentDataPath, saveFileName);
            System.IO.File.WriteAllText(path, json, Encoding.UTF8);
            Debug.Log($"[HistoricalDataManager] 历史数据已保存: {path}");
        }

        public void LoadRecords()
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, saveFileName);
            if (System.IO.File.Exists(path))
            {
                try
                {
                    string json = System.IO.File.ReadAllText(path, Encoding.UTF8);
                    JsonUtility.FromJsonOverwrite(json, this);
                    Debug.Log($"[HistoricalDataManager] 已加载 {records.Count} 条历史记录");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[HistoricalDataManager] 加载历史数据失败: {e.Message}");
                }
            }
        }

        public void ClearAllRecords()
        {
            records.Clear();
            OnRecordsUpdated?.Invoke();

            string path = System.IO.Path.Combine(Application.persistentDataPath, saveFileName);
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);

            Debug.Log("[HistoricalDataManager] 所有历史记录已清除");
        }

        public int GetTotalRecordsCount()
        {
            return records.Count;
        }

        public string GenerateTrendReport()
        {
            if (records.Count < 2) return "历史数据不足，无法生成趋势报告";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("═══════════════════════════════════════");
            sb.AppendLine("         病害发展趋势报告");
            sb.AppendLine("═══════════════════════════════════════");
            sb.AppendLine();
            sb.AppendLine($"隧道: {tunnelName}");
            sb.AppendLine($"记录总数: {records.Count}");
            sb.AppendLine($"记录跨度: {records[records.Count - 1].inspectionDate:yyyy-MM-dd} 至 {records[0].inspectionDate:yyyy-MM-dd}");
            sb.AppendLine();

            var oldest = GetOldestRecord();
            var latest = GetLatestRecord();

            sb.AppendLine("───────────── 总体趋势 ─────────────");
            sb.AppendLine($"  最早: {oldest.totalDefects} 处病害, 得分 {oldest.totalScore:F0}");
            sb.AppendLine($"  最新: {latest.totalDefects} 处病害, 得分 {latest.totalScore:F0}");

            int defectChange = latest.totalDefects - oldest.totalDefects;
            float scoreChange = latest.totalScore - oldest.totalScore;

            sb.AppendLine($"  病害变化: {(defectChange >= 0 ? "+" : "")}{defectChange} 处 ({(defectChange >= 0 ? "恶化" : "改善")})");
            sb.AppendLine($"  得分变化: {(scoreChange >= 0 ? "+" : "")}{scoreChange:F1} 分 ({(scoreChange >= 0 ? "提升" : "下降")})");
            sb.AppendLine();

            sb.AppendLine("───────────── 严重等级趋势 ─────────────");
            sb.AppendLine($"  紧急: {oldest.criticalDefects} → {latest.criticalDefects}");
            sb.AppendLine($"  严重: {oldest.severeDefects} → {latest.severeDefects}");
            sb.AppendLine($"  中等: {oldest.moderateDefects} → {latest.moderateDefects}");
            sb.AppendLine($"  轻微: {oldest.minorDefects} → {latest.minorDefects}");
            sb.AppendLine();

            sb.AppendLine("───────────── 病害类型趋势 ─────────────");
            foreach (DefectType type in System.Enum.GetValues(typeof(DefectType)))
            {
                int oldCount = oldest.defectTypeCounts.ContainsKey(type) ? oldest.defectTypeCounts[type] : 0;
                int newCount = latest.defectTypeCounts.ContainsKey(type) ? latest.defectTypeCounts[type] : 0;
                int change = newCount - oldCount;
                sb.AppendLine($"  {GetDefectTypeName(type)}: {oldCount} → {newCount} ({(change >= 0 ? "+" : "")}{change})");
            }

            sb.AppendLine();
            sb.AppendLine("═══════════════════════════════════════");

            return sb.ToString();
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

        private void OnApplicationQuit()
        {
            if (autoSave)
                SaveRecords();
        }
    }
}
