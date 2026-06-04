using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class SeamWrappingFix : MonoBehaviour
    {
        [Header("Seam Detection")]
        public float leftSeamAngle = Mathf.PI * 0.1f;
        public float rightSeamAngle = Mathf.PI * 1.9f;
        public float seamTransitionZone = 0.15f * Mathf.PI;

        [Header("Wrapping Options")]
        public bool enableAutomaticWrapping = true;
        public bool drawSeamLines = true;
        public bool showAngleDebug = false;

        [Header("References")]
        public DefectGenerator defectGenerator;
        public ReportUI reportUI;

        [Header("Debug")]
        public bool logAllProjections = false;

        public struct SeamAnalysisResult
        {
            public int totalDefects;
            public int leftSeamDefects;
            public int rightSeamDefects;
            public int wrappedDefects;
            public float averageAngularError;
            public float maxAngularError;
            public List<DefectRecord> problemDefects;
        }

        private SeamAnalysisResult lastAnalysis;
        private Dictionary<string, TunnelProjection.ProjectionResult> projectionCache;

        public SeamAnalysisResult LastAnalysis => lastAnalysis;

        private void Awake()
        {
            projectionCache = new Dictionary<string, TunnelProjection.ProjectionResult>();
        }

        public SeamAnalysisResult AnalyzeSeamIssues(List<DefectRecord> defects, float tunnelLength)
        {
            projectionCache.Clear();

            SeamAnalysisResult result = new SeamAnalysisResult
            {
                totalDefects = defects.Count,
                problemDefects = new List<DefectRecord>()
            };

            float maxError = 0f;
            float totalError = 0f;

            foreach (var defect in defects)
            {
                var proj = TunnelProjection.ProjectTo2D(defect, tunnelLength);
                projectionCache[defect.id] = proj;

                if (IsNearLeftSeam(defect.angleOnSurface))
                {
                    result.leftSeamDefects++;
                    if (logAllProjections)
                        Debug.Log($"[SeamFix] 左接缝病害 {defect.id}: 角度={defect.angleOnSurface * Mathf.Rad2Deg:F1}°, UV={proj.uv.x:F4}, 误差={proj.angularError:F3}");
                }

                if (IsNearRightSeam(defect.angleOnSurface))
                {
                    result.rightSeamDefects++;
                    if (logAllProjections)
                        Debug.Log($"[SeamFix] 右接缝病害 {defect.id}: 角度={defect.angleOnSurface * Mathf.Rad2Deg:F1}°, UV={proj.uv.x:F4}, 误差={proj.angularError:F3}");
                }

                if (proj.isOnSeam && proj.angularError > 0.3f)
                {
                    result.problemDefects.Add(defect);
                }

                totalError += proj.angularError;
                maxError = Mathf.Max(maxError, proj.angularError);
            }

            result.wrappedDefects = result.leftSeamDefects + result.rightSeamDefects;
            result.averageAngularError = result.totalDefects > 0 ? totalError / result.totalDefects : 0f;
            result.maxAngularError = maxError;

            lastAnalysis = result;

            if (result.wrappedDefects > 0)
            {
                Debug.Log($"[SeamFix] 接缝分析: 左接缝={result.leftSeamDefects}, 右接缝={result.rightSeamDefects}, " +
                         $"总接缝病害={result.wrappedDefects}, 平均误差={result.averageAngularError:F3}, 最大误差={result.maxAngularError:F3}");

                if (result.maxAngularError > 0.5f)
                {
                    Debug.LogWarning($"[SeamFix] 检测到高角误差 ({result.maxAngularError:F3})，已自动应用环绕修复");
                }
            }

            return result;
        }

        public List<TunnelProjection.DefectProjectedData> GetWrappedProjections(
            List<DefectRecord> defects, float tunnelLength)
        {
            List<TunnelProjection.DefectProjectedData> results = new List<TunnelProjection.DefectProjectedData>();

            foreach (var defect in defects)
            {
                var baseData = new TunnelProjection.DefectProjectedData
                {
                    defectId = defect.id,
                    defectType = defect.defectType,
                    severity = defect.trueSeverity,
                    projection = GetCorrectProjection(defect, tunnelLength),
                    distanceAlongTrack = defect.distanceAlongTrack,
                    angleOnSurface = defect.angleOnSurface,
                    isMarked = defect.isMarked
                };
                results.Add(baseData);

                if (enableAutomaticWrapping && NeedsWrapping(defect.angleOnSurface))
                {
                    var wrappedData = baseData;
                    float wrappedU = baseData.projection.uv.x > 0.5f
                        ? baseData.projection.uv.x - 1f
                        : baseData.projection.uv.x + 1f;

                    wrappedData.projection.uv.x = wrappedU;
                    wrappedData.projection.world2D.x = wrappedU * TunnelProjection.TUNNEL_CIRCUMFERENCE;
                    results.Add(wrappedData);

                    if (logAllProjections)
                        Debug.Log($"[SeamFix] 环绕渲染 {defect.id}: 原始UV={baseData.projection.uv.x:F4}, 环绕UV={wrappedU:F4}");
                }
            }

            return results;
        }

        private TunnelProjection.ProjectionResult GetCorrectProjection(DefectRecord defect, float tunnelLength)
        {
            if (projectionCache.ContainsKey(defect.id))
                return projectionCache[defect.id];

            var proj = TunnelProjection.ProjectTo2D(defect, tunnelLength);
            projectionCache[defect.id] = proj;
            return proj;
        }

        public bool IsNearLeftSeam(float angle)
        {
            float normalizedAngle = NormalizeAngle(angle);
            return Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, leftSeamAngle * Mathf.Rad2Deg))
                   * Mathf.Deg2Rad < seamTransitionZone;
        }

        public bool IsNearRightSeam(float angle)
        {
            float normalizedAngle = NormalizeAngle(angle);
            return Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, rightSeamAngle * Mathf.Rad2Deg))
                   * Mathf.Deg2Rad < seamTransitionZone;
        }

        public bool NeedsWrapping(float angle)
        {
            float normalizedAngle = NormalizeAngle(angle);
            float distToLeft = Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, leftSeamAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            float distToRight = Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, rightSeamAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;

            float threshold = seamTransitionZone * 0.7f;
            return distToLeft < threshold || distToRight < threshold;
        }

        public Vector2 WrapUV(Vector2 uv, bool wrapLeft)
        {
            if (wrapLeft)
                return new Vector2(uv.x + 1f, uv.y);
            else
                return new Vector2(uv.x - 1f, uv.y);
        }

        public float GetSeamBlendFactor(float angle)
        {
            float normalizedAngle = NormalizeAngle(angle);
            float distToLeft = Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, leftSeamAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            float distToRight = Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, rightSeamAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;

            float minDist = Mathf.Min(distToLeft, distToRight);
            return Mathf.Clamp01(1f - minDist / seamTransitionZone);
        }

        private float NormalizeAngle(float angle)
        {
            float normalized = angle % (Mathf.PI * 2f);
            if (normalized < 0f) normalized += Mathf.PI * 2f;
            return normalized;
        }

        public void DrawSeamGizmos(Transform transform, float tunnelLength, float tunnelRadius)
        {
            if (!drawSeamLines) return;

            Vector3 leftSeamPos = transform.position + new Vector3(
                Mathf.Cos(leftSeamAngle) * tunnelRadius,
                Mathf.Sin(leftSeamAngle) * tunnelRadius,
                0f);

            Vector3 rightSeamPos = transform.position + new Vector3(
                Mathf.Cos(rightSeamAngle) * tunnelRadius,
                Mathf.Sin(rightSeamAngle) * tunnelRadius,
                0f);

            Gizmos.color = Color.red;
            Gizmos.DrawLine(
                leftSeamPos + Vector3.back * 5f,
                leftSeamPos + Vector3.forward * (tunnelLength + 5f));

            Gizmos.color = Color.blue;
            Gizmos.DrawLine(
                rightSeamPos + Vector3.back * 5f,
                rightSeamPos + Vector3.forward * (tunnelLength + 5f));

            if (showAngleDebug)
            {
                Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
                for (float z = -5f; z <= tunnelLength + 5f; z += 2f)
                {
                    for (float a = -seamTransitionZone; a <= seamTransitionZone; a += 0.05f)
                    {
                        float angle = leftSeamAngle + a;
                        Vector3 pos = transform.position + new Vector3(
                            Mathf.Cos(angle) * tunnelRadius,
                            Mathf.Sin(angle) * tunnelRadius,
                            z);
                        Gizmos.DrawSphere(pos, 0.05f);

                        angle = rightSeamAngle + a;
                        pos = transform.position + new Vector3(
                            Mathf.Cos(angle) * tunnelRadius,
                            Mathf.Sin(angle) * tunnelRadius,
                            z);
                        Gizmos.DrawSphere(pos, 0.05f);
                    }
                }
            }
        }

        public string GenerateFixReport()
        {
            return $"接缝环绕修复报告:\n" +
                   $"  总病害数: {lastAnalysis.totalDefects}\n" +
                   $"  左接缝病害: {lastAnalysis.leftSeamDefects}\n" +
                   $"  右接缝病害: {lastAnalysis.rightSeamDefects}\n" +
                   $"  已应用环绕修复: {lastAnalysis.wrappedDefects}\n" +
                   $"  平均角误差: {lastAnalysis.averageAngularError:F4}\n" +
                   $"  最大角误差: {lastAnalysis.maxAngularError:F4}\n" +
                   $"  问题病害数: {lastAnalysis.problemDefects.Count}";
        }

        public void ApplySeamCorrectionToDefects(List<DefectRecord> defects, float tunnelLength)
        {
            int correctedCount = 0;
            foreach (var defect in defects)
            {
                if (NeedsWrapping(defect.angleOnSurface))
                {
                    if (logAllProjections)
                        Debug.Log($"[SeamFix] 修正病害 {defect.id}: 原角度={defect.angleOnSurface * Mathf.Rad2Deg:F1}°");

                    if (IsNearRightSeam(defect.angleOnSurface) && defect.angleOnSurface > Mathf.PI)
                    {
                        defect.angleOnSurface -= Mathf.PI * 2f;
                    }
                    else if (IsNearLeftSeam(defect.angleOnSurface) && defect.angleOnSurface < Mathf.PI)
                    {
                        defect.angleOnSurface += Mathf.PI * 2f;
                    }

                    correctedCount++;
                }
            }

            if (correctedCount > 0)
                Debug.Log($"[SeamFix] 已修正 {correctedCount} 个接缝处病害的角度环绕问题");
        }

        private void OnDrawGizmosSelected()
        {
            if (defectGenerator != null && defectGenerator.tunnelGenerator != null)
            {
                DrawSeamGizmos(
                    defectGenerator.tunnelGenerator.transform,
                    defectGenerator.tunnelGenerator.TotalLength,
                    GameConstants.TUNNEL_RADIUS);
            }
        }
    }
}
