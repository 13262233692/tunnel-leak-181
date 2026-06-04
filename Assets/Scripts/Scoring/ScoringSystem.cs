using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class ScoringSystem : MonoBehaviour
    {
        [Header("Score Weights")]
        [Range(0f, 1f)] public float completenessWeight = 0.5f;
        [Range(0f, 1f)] public float accuracyWeight = 0.35f;
        [Range(0f, 1f)] public float timeWeight = 0.15f;

        [Header("Severity Scoring")]
        public int minorScore = 5;
        public int moderateScore = 10;
        public int severeScore = 20;
        public int criticalScore = 30;

        [Header("Penalties")]
        public float falsePositivePenalty = 0.15f;
        public float severityMismatchPenalty = 0.2f;
        public float missPenalty = 0.1f;

        [Header("Time Scoring")]
        public float optimalTime = 300f;
        public float timeLimit = GameConstants.INSPECTION_TIME_LIMIT;
        public float timeBonusFactor = 0.1f;
        public float timePenaltyFactor = 0.2f;

        [Header("Grade Thresholds")]
        public float gradeAT = 90f;
        public float gradeBT = 75f;
        public float gradeCT = 60f;
        public float gradeDT = 40f;

        [Header("Combo System")]
        public bool enableComboSystem = true;
        public float comboMultiplier = 0.1f;
        public float comboDecayTime = 10f;

        private int currentCombo;
        private float lastMarkTime;
        private float comboScore;

        public float CurrentScore { get; private set; }
        public int CurrentCombo => currentCombo;
        public GradeLevel CurrentGrade { get; private set; }

        public System.Action<float> OnScoreChanged;
        public System.Action<GradeLevel> OnGradeChanged;
        public System.Action<int> OnComboChanged;

        private void Update()
        {
            if (enableComboSystem && currentCombo > 0)
            {
                if (Time.time - lastMarkTime > comboDecayTime)
                {
                    currentCombo = 0;
                    OnComboChanged?.Invoke(currentCombo);
                }
            }
        }

        public void CalculateScore(InspectionSession session)
        {
            float completenessScore = CalculateCompleteness(session);
            float accuracyScore = CalculateAccuracy(session);
            float timeScore = CalculateTimeScore(session);

            completenessScore *= 100f;
            accuracyScore *= 100f;
            timeScore *= 100f;

            session.completenessScore = completenessScore;
            session.accuracyScore = accuracyScore;
            session.timeScore = timeScore;

            float totalWeight = completenessWeight + accuracyWeight + timeWeight;
            session.totalScore = (completenessScore * completenessWeight +
                                  accuracyScore * accuracyWeight +
                                  timeScore * timeWeight) / totalWeight;

            CurrentScore = session.totalScore;
            CurrentGrade = DetermineGrade(session.totalScore);

            OnScoreChanged?.Invoke(CurrentScore);
            OnGradeChanged?.Invoke(CurrentGrade);
        }

        private float CalculateCompleteness(InspectionSession session)
        {
            if (session.totalDefectsCount == 0) return 1f;

            float found = session.totalDefectsCount - session.missedCount;
            float ratio = found / session.totalDefectsCount;

            float severityBonus = 0f;
            foreach (var defect in session.allDefects)
            {
                if (defect.isMarked)
                {
                    severityBonus += GetSeverityScore(defect.trueSeverity) / (session.totalDefectsCount * criticalScore);
                }
            }

            return Mathf.Clamp01(ratio + severityBonus * 0.1f);
        }

        private float CalculateAccuracy(InspectionSession session)
        {
            if (session.markedDefects.Count == 0) return 0f;

            float correctRatio = (float)session.correctlyMarkedCount / session.markedDefects.Count;

            float penalty = session.falsePositiveCount * falsePositivePenalty;

            float severityMismatchCount = 0;
            foreach (var marked in session.markedDefects)
            {
                foreach (var actual in session.allDefects)
                {
                    if (marked.id == actual.id && marked.isMarked && !marked.isCorrectlyIdentified)
                    {
                        severityMismatchCount++;
                        break;
                    }
                }
            }
            penalty += severityMismatchCount * severityMismatchPenalty;

            return Mathf.Clamp01(correctRatio - penalty);
        }

        private float CalculateTimeScore(InspectionSession session)
        {
            if (session.elapsedSeconds <= 0) return 0f;

            if (session.elapsedSeconds <= optimalTime)
            {
                float bonus = 1f + (optimalTime - session.elapsedSeconds) / optimalTime * timeBonusFactor;
                return Mathf.Min(bonus, 1.5f);
            }

            if (session.elapsedSeconds <= timeLimit)
            {
                float ratio = (timeLimit - session.elapsedSeconds) / (timeLimit - optimalTime);
                return Mathf.Lerp(0.5f, 1f, ratio);
            }

            float overTime = session.elapsedSeconds - timeLimit;
            return Mathf.Max(0.2f, 0.5f - overTime * timePenaltyFactor / 100f);
        }

        public float OnDefectMarked(DefectRecord record)
        {
            float score = GetSeverityScore(record.trueSeverity);

            if (enableComboSystem)
            {
                if (Time.time - lastMarkTime < comboDecayTime)
                    currentCombo++;
                else
                    currentCombo = 1;

                lastMarkTime = Time.time;
                comboScore = score * (1f + currentCombo * comboMultiplier);

                OnComboChanged?.Invoke(currentCombo);
            }
            else
            {
                comboScore = score;
            }

            if (!record.isCorrectlyIdentified)
                comboScore *= (1f - severityMismatchPenalty);

            return comboScore;
        }

        public void OnDefectMissed(DefectRecord record)
        {
            if (enableComboSystem)
            {
                currentCombo = 0;
                OnComboChanged?.Invoke(currentCombo);
            }
        }

        private int GetSeverityScore(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return minorScore;
                case DefectSeverity.Moderate: return moderateScore;
                case DefectSeverity.Severe: return severeScore;
                case DefectSeverity.Critical: return criticalScore;
                default: return 0;
            }
        }

        private GradeLevel DetermineGrade(float score)
        {
            if (score >= gradeAT) return GradeLevel.A;
            if (score >= gradeBT) return GradeLevel.B;
            if (score >= gradeCT) return GradeLevel.C;
            if (score >= gradeDT) return GradeLevel.D;
            return GradeLevel.F;
        }

        public string GetGradeDescription(GradeLevel grade)
        {
            switch (grade)
            {
                case GradeLevel.A: return "优秀 - 巡检技能娴熟";
                case GradeLevel.B: return "良好 - 具备基本巡检能力";
                case GradeLevel.C: return "合格 - 需要更多训练";
                case GradeLevel.D: return "不合格 - 需要加强培训";
                case GradeLevel.F: return "失败 - 建议重新学习";
                default: return "未知";
            }
        }

        public string GetGradeColor(GradeLevel grade)
        {
            switch (grade)
            {
                case GradeLevel.A: return "#4CAF50";
                case GradeLevel.B: return "#8BC34A";
                case GradeLevel.C: return "#FFC107";
                case GradeLevel.D: return "#FF9800";
                case GradeLevel.F: return "#F44336";
                default: return "#FFFFFF";
            }
        }

        public Dictionary<string, float> GetScoreBreakdown(InspectionSession session)
        {
            return new Dictionary<string, float>
            {
                { "完整度", session.completenessScore },
                { "准确度", session.accuracyScore },
                { "时间", session.timeScore },
                { "综合", session.totalScore }
            };
        }

        public void Reset()
        {
            CurrentScore = 0f;
            currentCombo = 0;
            comboScore = 0f;
            lastMarkTime = 0f;
            CurrentGrade = GradeLevel.F;
        }
    }

    public enum GradeLevel
    {
        A,
        B,
        C,
        D,
        F
    }
}
