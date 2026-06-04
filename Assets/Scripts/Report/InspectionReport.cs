using UnityEngine;
using System.Collections.Generic;
using System.Text;

namespace TunnelInspection
{
    public class InspectionReport : MonoBehaviour
    {
        [Header("References")]
        public MarkingTool markingTool;
        public DefectGenerator defectGenerator;
        public InspectionVehicle vehicle;
        public ScoringSystem scoringSystem;
        public SeamWrappingFix seamWrappingFix;
        public TunnelGenerator tunnelGenerator;
        public ConditionManager conditionManager;
        public HistoricalDataManager historicalDataManager;

        [Header("History")]
        public bool autoSaveToHistory = true;

        [Header("Seam Correction")]
        public bool autoApplySeamCorrection = true;
        public bool logProjectionIssues = true;

        private InspectionSession session;

        public InspectionSession CurrentSession => session;

        public System.Action<InspectionSession> OnReportGenerated;

        private void Start()
        {
            session = new InspectionSession();
        }

        public void StartInspection()
        {
            session = new InspectionSession();
            session.startTime = System.DateTime.Now;
        }

        public InspectionSession GenerateReport()
        {
            if (session == null) session = new InspectionSession();

            session.endTime = System.DateTime.Now;
            session.elapsedSeconds = (float)(session.endTime - session.startTime).TotalSeconds;

            if (vehicle != null)
                session.totalDistance = vehicle.CurrentDistance;

            if (defectGenerator != null)
            {
                session.allDefects = new List<DefectRecord>(defectGenerator.GeneratedDefects);

                if (autoApplySeamCorrection && tunnelGenerator != null)
                {
                    EnsureSeamWrappingFix();
                    if (seamWrappingFix != null)
                    {
                        float tunnelLength = tunnelGenerator.TotalLength;
                        var analysis = seamWrappingFix.AnalyzeSeamIssues(session.allDefects, tunnelLength);

                        if (analysis.wrappedDefects > 0 && logProjectionIssues)
                        {
                            Debug.Log("[InspectionReport] 检测到接缝处病害，正在应用圆柱投影环绕修复...");
                            seamWrappingFix.ApplySeamCorrectionToDefects(session.allDefects, tunnelLength);
                            Debug.Log($"[InspectionReport] {seamWrappingFix.GenerateFixReport()}");
                        }
                    }
                }
            }

            if (markingTool != null)
                session.markedDefects = new List<DefectRecord>(markingTool.MarkedDefects);

            CalculateStatistics();
            OnReportGenerated?.Invoke(session);

            if (autoSaveToHistory)
            {
                SaveSessionToHistory();
            }

            return session;
        }

        private void EnsureSeamWrappingFix()
        {
            if (seamWrappingFix == null && defectGenerator != null)
            {
                GameObject fixObj = new GameObject("SeamWrappingFix");
                fixObj.transform.SetParent(transform);
                seamWrappingFix = fixObj.AddComponent<SeamWrappingFix>();
                seamWrappingFix.defectGenerator = defectGenerator;
            }
        }

        private void SaveSessionToHistory()
        {
            if (historicalDataManager == null || session == null) return;

            WorkingCondition condition = conditionManager != null ?
                conditionManager.currentCondition : WorkingCondition.Normal();

            if (condition == null)
                condition = WorkingCondition.Normal();

            historicalDataManager.AddRecordFromSession(session, condition);
            Debug.Log("[InspectionReport] 会话已自动保存到历史记录");
        }

        public void SaveCurrentSessionToHistory()
        {
            if (session != null)
            {
                SaveSessionToHistory();
            }
        }

        private void CalculateStatistics()
        {
            session.totalDefectsCount = session.allDefects.Count;
            session.correctlyMarkedCount = 0;
            session.falsePositiveCount = 0;
            session.missedCount = 0;

            foreach (var marked in session.markedDefects)
            {
                bool foundMatch = false;
                foreach (var actual in session.allDefects)
                {
                    if (marked.id == actual.id)
                    {
                        foundMatch = true;
                        int severityDiff = Mathf.Abs((int)marked.markedSeverity - (int)actual.trueSeverity);
                        if (severityDiff <= 1)
                            session.correctlyMarkedCount++;
                        break;
                    }
                }
                if (!foundMatch)
                    session.falsePositiveCount++;
            }

            foreach (var actual in session.allDefects)
            {
                bool wasMarked = false;
                foreach (var marked in session.markedDefects)
                {
                    if (marked.id == actual.id)
                    {
                        wasMarked = true;
                        break;
                    }
                }
                if (!wasMarked)
                    session.missedCount++;
            }

            if (scoringSystem != null)
            {
                scoringSystem.CalculateScore(session);
            }
            else
            {
                CalculateBasicScore(session);
            }
        }

        private void CalculateBasicScore(InspectionSession s)
        {
            float completeness = s.totalDefectsCount > 0
                ? (float)(s.totalDefectsCount - s.missedCount) / s.totalDefectsCount
                : 0f;

            float accuracy = s.markedDefects.Count > 0
                ? (float)s.correctlyMarkedCount / s.markedDefects.Count
                : 0f;

            float timeBonus = 1f;
            if (s.elapsedSeconds < GameConstants.INSPECTION_TIME_LIMIT)
                timeBonus = 1f + (GameConstants.INSPECTION_TIME_LIMIT - s.elapsedSeconds) / GameConstants.INSPECTION_TIME_LIMIT * 0.2f;
            else
                timeBonus = Mathf.Max(0.5f, 1f - (s.elapsedSeconds - GameConstants.INSPECTION_TIME_LIMIT) / 300f);

            s.completenessScore = completeness * 100f;
            s.accuracyScore = accuracy * 100f;
            s.timeScore = timeBonus * 100f;
            s.totalScore = (completeness * 50f + accuracy * 35f + timeBonus * 15f);
        }

        public string GenerateTextReport()
        {
            if (session == null) return "无巡检数据";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("═══════════════════════════════════════");
            sb.AppendLine("        地铁隧道巡检报告");
            sb.AppendLine("═══════════════════════════════════════");
            sb.AppendLine();
            sb.AppendLine($"巡检编号: {session.sessionId}");
            sb.AppendLine($"开始时间: {session.startTime:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"结束时间: {session.endTime:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"巡检时长: {session.elapsedSeconds:F1} 秒");
            sb.AppendLine($"巡检距离: {session.totalDistance:F1} 米");
            sb.AppendLine();
            sb.AppendLine("───────────── 巡检结果 ─────────────");
            sb.AppendLine($"总病害数: {session.totalDefectsCount}");
            sb.AppendLine($"正确标记: {session.correctlyMarkedCount}");
            sb.AppendLine($"漏检数量: {session.missedCount}");
            sb.AppendLine($"误报数量: {session.falsePositiveCount}");
            sb.AppendLine();
            sb.AppendLine("───────────── 评分详情 ─────────────");
            sb.AppendLine($"完整度得分: {session.completenessScore:F1}/100");
            sb.AppendLine($"准确度得分: {session.accuracyScore:F1}/100");
            sb.AppendLine($"时间得分:   {session.timeScore:F1}/100");
            sb.AppendLine($"综合得分:   {session.totalScore:F1}/100");
            sb.AppendLine();

            if (session.allDefects.Count > 0)
            {
                sb.AppendLine("───────────── 病害明细 ─────────────");
                sb.AppendLine();

                for (int i = 0; i < session.allDefects.Count; i++)
                {
                    DefectRecord d = session.allDefects[i];
                    string status = d.isMarked ? (d.isCorrectlyIdentified ? "✓ 正确" : "△ 偏差") : "✗ 漏检";

                    sb.AppendLine($"[{d.id}] {GetDefectTypeName(d.defectType)}");
                    sb.AppendLine($"  位置: {d.distanceAlongTrack:F1}m | 实际等级: {GetSeverityName(d.trueSeverity)}");

                    if (d.isMarked)
                        sb.AppendLine($"  标记等级: {GetSeverityName(d.markedSeverity)} | {status}");
                    else
                        sb.AppendLine($"  状态: {status}");

                    sb.AppendLine($"  描述: {d.description}");
                    sb.AppendLine();
                }
            }

            sb.AppendLine("───────────── 病害统计 ─────────────");
            Dictionary<DefectType, int> typeCounts = new Dictionary<DefectType, int>();
            Dictionary<DefectSeverity, int> severityCounts = new Dictionary<DefectSeverity, int>();

            foreach (var d in session.allDefects)
            {
                if (!typeCounts.ContainsKey(d.defectType)) typeCounts[d.defectType] = 0;
                typeCounts[d.defectType]++;

                if (!severityCounts.ContainsKey(d.trueSeverity)) severityCounts[d.trueSeverity] = 0;
                severityCounts[d.trueSeverity]++;
            }

            sb.AppendLine("按类型:");
            foreach (var kv in typeCounts)
                sb.AppendLine($"  {GetDefectTypeName(kv.Key)}: {kv.Value}处");

            sb.AppendLine("按严重程度:");
            foreach (var kv in severityCounts)
                sb.AppendLine($"  {GetSeverityName(kv.Key)}: {kv.Value}处");

            sb.AppendLine();
            sb.AppendLine("═══════════════════════════════════════");
            sb.AppendLine("          报告生成完毕");
            sb.AppendLine("═══════════════════════════════════════");

            return sb.ToString();
        }

        public string GenerateCSVReport()
        {
            if (session == null) return "";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("编号,类型,实际等级,标记等级,位置(m),大小,是否正确,描述");

            foreach (var d in session.allDefects)
            {
                string markSev = d.isMarked ? GetSeverityName(d.markedSeverity) : "未标记";
                string correct = d.isMarked ? (d.isCorrectlyIdentified ? "是" : "否") : "漏检";
                sb.AppendLine($"{d.id},{GetDefectTypeName(d.defectType)},{GetSeverityName(d.trueSeverity)},{markSev},{d.distanceAlongTrack:F1},{d.size:F2},{correct},{d.description}");
            }

            return sb.ToString();
        }

        public void SaveReportToFile(string path)
        {
            string report = GenerateTextReport();
            System.IO.File.WriteAllText(path, report, Encoding.UTF8);
        }

        public void SaveCSVToFile(string path)
        {
            string csv = GenerateCSVReport();
            System.IO.File.WriteAllText(path, csv, Encoding.UTF8);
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
    }
}
