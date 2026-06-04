using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public static class TunnelProjection
    {
        public const float TUNNEL_CIRCUMFERENCE = 2f * Mathf.PI * GameConstants.TUNNEL_RADIUS;
        public const float TUNNEL_MIN_ANGLE = Mathf.PI * 0.1f;
        public const float TUNNEL_MAX_ANGLE = Mathf.PI * 1.9f;
        public const float TUNNEL_VISIBLE_ANGLE_SPAN = TUNNEL_MAX_ANGLE - TUNNEL_MIN_ANGLE;

        public struct ProjectionResult
        {
            public Vector2 uv;
            public Vector2 world2D;
            public float angularError;
            public bool isOnSeam;
            public int seamQuadrant;

            public override string ToString()
            {
                return $"UV: ({uv.x:F4}, {uv.y:F4}), 2D: ({world2D.x:F2}, {world2D.y:F2}), Seam: {isOnSeam}, Q: {seamQuadrant}";
            }
        }

        public struct DefectProjectedData
        {
            public string defectId;
            public DefectType defectType;
            public DefectSeverity severity;
            public ProjectionResult projection;
            public float distanceAlongTrack;
            public float angleOnSurface;
            public bool isMarked;
        }

        public static ProjectionResult ProjectTo2D(float distanceAlongTrack, float angleOnSurface,
                                                  float tunnelTotalLength, float zOffset = 0f)
        {
            float normalizedAngle = NormalizeAngle(angleOnSurface);
            float remappedAngle = RemapAngleToVisibleRange(normalizedAngle);

            float u = remappedAngle;
            float v = Mathf.Clamp01(distanceAlongTrack / tunnelTotalLength);

            float worldX = remappedAngle * TUNNEL_CIRCUMFERENCE;
            float worldY = distanceAlongTrack;

            float centerAngle = Mathf.PI;
            float angularDistance = Mathf.Abs(Mathf.DeltaAngle(normalizedAngle * Mathf.Rad2Deg, centerAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            float angularError = angularDistance / (TUNNEL_VISIBLE_ANGLE_SPAN * 0.5f);

            bool isOnSeam = CheckIfOnSeam(normalizedAngle);
            int seamQuadrant = GetSeamQuadrant(normalizedAngle);

            return new ProjectionResult
            {
                uv = new Vector2(u, v),
                world2D = new Vector2(worldX, worldY),
                angularError = angularError,
                isOnSeam = isOnSeam,
                seamQuadrant = seamQuadrant
            };
        }

        public static ProjectionResult ProjectTo2D(DefectRecord defect, float tunnelTotalLength)
        {
            return ProjectTo2D(defect.distanceAlongTrack, defect.angleOnSurface, tunnelTotalLength);
        }

        public static Vector2 ProjectToPixel(ProjectionResult projection, int textureWidth, int textureHeight,
                                             float margin = 10f)
        {
            float usableWidth = textureWidth - margin * 2f;
            float usableHeight = textureHeight - margin * 2f;

            float x = margin + projection.uv.x * usableWidth;
            float y = margin + projection.uv.y * usableHeight;

            return new Vector2(x, y);
        }

        public static Vector2 ProjectToPixel(DefectRecord defect, float tunnelTotalLength,
                                             int textureWidth, int textureHeight, float margin = 10f)
        {
            ProjectionResult proj = ProjectTo2D(defect, tunnelTotalLength);
            return ProjectToPixel(proj, textureWidth, textureHeight, margin);
        }

        public static List<DefectProjectedData> ProjectAllDefects(List<DefectRecord> defects, float tunnelTotalLength)
        {
            List<DefectProjectedData> results = new List<DefectProjectedData>();

            foreach (var defect in defects)
            {
                results.Add(new DefectProjectedData
                {
                    defectId = defect.id,
                    defectType = defect.defectType,
                    severity = defect.trueSeverity,
                    projection = ProjectTo2D(defect, tunnelTotalLength),
                    distanceAlongTrack = defect.distanceAlongTrack,
                    angleOnSurface = defect.angleOnSurface,
                    isMarked = defect.isMarked
                });
            }

            results.Sort((a, b) => a.distanceAlongTrack.CompareTo(b.distanceAlongTrack));

            return results;
        }

        public static List<DefectProjectedData> ProjectAllDefectsWithSeamCorrection(
            List<DefectRecord> defects, float tunnelTotalLength)
        {
            List<DefectProjectedData> results = ProjectAllDefects(defects, tunnelTotalLength);

            float seamThreshold = 0.98f;
            for (int i = 0; i < results.Count; i++)
            {
                var data = results[i];
                if (data.projection.uv.x > seamThreshold)
                {
                    var corrected = data;
                    corrected.projection.uv.x = data.projection.uv.x - 1f;
                    results.Add(corrected);
                }
            }

            return results;
        }

        private static float NormalizeAngle(float angle)
        {
            float normalized = angle % (Mathf.PI * 2f);
            if (normalized < 0f) normalized += Mathf.PI * 2f;
            return normalized;
        }

        private static float RemapAngleToVisibleRange(float normalizedAngle)
        {
            float angleInVisibleRange = normalizedAngle - TUNNEL_MIN_ANGLE;
            float remapped = angleInVisibleRange / TUNNEL_VISIBLE_ANGLE_SPAN;

            float correctedU = CorrectForCylindricalDistortion(remapped, normalizedAngle);

            return Mathf.Clamp01(correctedU);
        }

        private static float CorrectForCylindricalDistortion(float linearU, float actualAngle)
        {
            float centerAngle = Mathf.PI;
            float angleFromCenter = Mathf.Abs(actualAngle - centerAngle);
            float normalizedOffset = angleFromCenter / (TUNNEL_VISIBLE_ANGLE_SPAN * 0.5f);

            float tangentialCorrection = 1f + Mathf.Pow(normalizedOffset, 2f) * 0.15f;

            float centeredU = (linearU - 0.5f) * tangentialCorrection + 0.5f;

            return Mathf.Clamp01(centeredU);
        }

        private static bool CheckIfOnSeam(float normalizedAngle)
        {
            float seamThreshold = 0.05f * Mathf.PI;
            return normalizedAngle < TUNNEL_MIN_ANGLE + seamThreshold ||
                   normalizedAngle > TUNNEL_MAX_ANGLE - seamThreshold;
        }

        private static int GetSeamQuadrant(float normalizedAngle)
        {
            float centeredAngle = normalizedAngle - Mathf.PI;
            if (centeredAngle < -Mathf.PI * 0.5f) return 0;
            if (centeredAngle < 0f) return 1;
            if (centeredAngle < Mathf.PI * 0.5f) return 2;
            return 3;
        }

        public static Vector2 UnwrapCylindricalSurface(Vector3 surfacePoint, Vector3 tunnelCenter,
                                                         Quaternion tunnelRotation, float distanceAlongTrack)
        {
            Vector3 localPoint = Quaternion.Inverse(tunnelRotation) * (surfacePoint - tunnelCenter);

            float angle = Mathf.Atan2(localPoint.y, localPoint.x);
            float radius = new Vector2(localPoint.x, localPoint.y).magnitude;

            float u = (angle + Mathf.PI) / (Mathf.PI * 2f);
            float v = distanceAlongTrack;

            return new Vector2(u, v);
        }

        public static float CalculateProjectedSize(float actualSize, float angleOnSurface,
                                                    float cameraDistance = 5f)
        {
            float dotProduct = Mathf.Cos(angleOnSurface - Mathf.PI * 0.5f);
            float foreshortening = Mathf.Max(0.3f, Mathf.Abs(dotProduct));

            float distanceFactor = 1f / Mathf.Max(1f, cameraDistance / 3f);

            return actualSize * foreshortening * distanceFactor;
        }

        public static class SeamCorrection
        {
            public const float SEAM_ANGLE_LEFT = Mathf.PI * 0.1f;
            public const float SEAM_ANGLE_RIGHT = Mathf.PI * 1.9f;
            public const float SEAM_BLEND_WIDTH = 5f;

            public static bool IsNearLeftSeam(float angle)
            {
                return Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, SEAM_ANGLE_LEFT * Mathf.Rad2Deg)) * Mathf.Deg2Rad < 0.1f;
            }

            public static bool IsNearRightSeam(float angle)
            {
                return Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, SEAM_ANGLE_RIGHT * Mathf.Rad2Deg)) * Mathf.Deg2Rad < 0.1f;
            }

            public static float GetSeamBlendFactor(float angle)
            {
                float leftDist = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, SEAM_ANGLE_LEFT * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                float rightDist = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, SEAM_ANGLE_RIGHT * Mathf.Rad2Deg)) * Mathf.Deg2Rad;

                float minDist = Mathf.Min(leftDist, rightDist);
                return Mathf.Clamp01(1f - minDist / SEAM_BLEND_WIDTH);
            }

            public static Vector2 WrapAroundSeam(Vector2 uv, bool wrapLeft)
            {
                if (wrapLeft)
                    return new Vector2(uv.x + 1f, uv.y);
                else
                    return new Vector2(uv.x - 1f, uv.y);
            }

            public static List<Vector2> GenerateSeamLinePoints(float tunnelLength, int resolution = 50)
            {
                List<Vector2> points = new List<Vector2>();
                for (int i = 0; i <= resolution; i++)
                {
                    float v = i / (float)resolution;
                    points.Add(new Vector2(0f, v * tunnelLength));
                    points.Add(new Vector2(1f, v * tunnelLength));
                }
                return points;
            }
        }

        public static class Debug
        {
            public static string PrintProjectionInfo(DefectRecord defect, float tunnelTotalLength)
            {
                var proj = ProjectTo2D(defect, tunnelTotalLength);
                return $"病害 {defect.id}:\n" +
                       $"  原始角度: {defect.angleOnSurface * Mathf.Rad2Deg:F1}°\n" +
                       $"  距离: {defect.distanceAlongTrack:F1}m\n" +
                       $"  投影 UV: ({proj.uv.x:F3}, {proj.uv.y:F3})\n" +
                       $"  2D 坐标: ({proj.world2D.x:F2}, {proj.world2D.y:F2})\n" +
                       $"  是否在接缝: {proj.isOnSeam}\n" +
                       $"  角误差: {proj.angularError:F3}\n" +
                       $"  象限: {proj.seamQuadrant}";
            }
        }
    }
}
