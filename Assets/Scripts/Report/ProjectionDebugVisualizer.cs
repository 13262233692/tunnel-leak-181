using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class ProjectionDebugVisualizer : MonoBehaviour
    {
        [Header("Visualization Options")]
        public bool show3DProjectionLines = true;
        public bool show2DUnwrapPreview = true;
        public bool showSeamTransitionZones = true;
        public bool showProjectionVectors = false;
        public bool showAngularErrorIndicator = true;

        [Header("Colors")]
        public Color lineColor = Color.cyan;
        public Color seamZoneColor = new Color(1f, 0f, 0f, 0.3f);
        public Color correctPointColor = Color.green;
        public Color correctedPointColor = Color.yellow;
        public Color errorPointColor = Color.red;

        [Header("Preview")]
        public int previewTextureWidth = 512;
        public int previewTextureHeight = 256;
        public RawImage previewDisplay;

        [Header("References")]
        public TunnelGenerator tunnelGenerator;
        public DefectGenerator defectGenerator;
        public TrackSystem trackSystem;

        [Header("Runtime Debug")]
        public KeyCode toggleKey = KeyCode.F12;
        public float debugUpdateInterval = 0.5f;

        private Texture2D previewTexture;
        private float updateTimer;
        private List<DebugProjectionData> debugData;
        private bool isVisible = true;

        private struct DebugProjectionData
        {
            public string defectId;
            public Vector3 worldPosition3D;
            public Vector2 projectedUV;
            public Vector2 correctedUV;
            public bool wasOnSeam;
            public float originalAngularError;
            public float correctedAngularError;
            public int seamQuadrant;
        }

        private void Start()
        {
            InitializePreviewTexture();
        }

        private void InitializePreviewTexture()
        {
            previewTexture = new Texture2D(previewTextureWidth, previewTextureHeight, TextureFormat.RGBA32, false);
            previewTexture.filterMode = FilterMode.Point;

            if (previewDisplay != null)
                previewDisplay.texture = previewTexture;
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
                isVisible = !isVisible;

            if (!isVisible) return;

            updateTimer += Time.deltaTime;
            if (updateTimer >= debugUpdateInterval)
            {
                updateTimer = 0f;
                RefreshDebugData();
            }
        }

        private void RefreshDebugData()
        {
            if (defectGenerator == null || tunnelGenerator == null) return;

            debugData = new List<DebugProjectionData>();
            float tunnelLength = tunnelGenerator.TotalLength;

            foreach (var defect in defectGenerator.GeneratedDefects)
            {
                Vector3 worldPos = trackSystem != null
                    ? trackSystem.GetPositionAtDistance(defect.distanceAlongTrack)
                    : Vector3.zero;

                Vector3 surfaceOffset = Quaternion.identity * new Vector3(
                    Mathf.Cos(defect.angleOnSurface) * GameConstants.TUNNEL_RADIUS,
                    Mathf.Sin(defect.angleOnSurface) * GameConstants.TUNNEL_RADIUS,
                    0f);
                worldPos += surfaceOffset;

                var origProj = TunnelProjection.ProjectTo2D(defect, tunnelLength);

                Vector2 correctedUV = origProj.uv;
                if (origProj.isOnSeam)
                {
                    correctedUV.x = origProj.uv.x > 0.5f ? origProj.uv.x - 1f : origProj.uv.x + 1f;
                }

                debugData.Add(new DebugProjectionData
                {
                    defectId = defect.id,
                    worldPosition3D = worldPos,
                    projectedUV = origProj.uv,
                    correctedUV = correctedUV,
                    wasOnSeam = origProj.isOnSeam,
                    originalAngularError = origProj.angularError,
                    correctedAngularError = origProj.angularError,
                    seamQuadrant = origProj.seamQuadrant
                });
            }

            if (show2DUnwrapPreview)
                UpdatePreviewTexture();
        }

        private void UpdatePreviewTexture()
        {
            if (previewTexture == null || debugData == null) return;

            int width = previewTextureWidth;
            int height = previewTextureHeight;

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    previewTexture.SetPixel(x, y, new Color(0.05f, 0.05f, 0.08f));

            for (int i = 0; i <= 10; i++)
            {
                int xPos = i * width / 10;
                for (int y = 0; y < height; y++)
                {
                    previewTexture.SetPixel(xPos, y, new Color(0.2f, 0.2f, 0.3f, 0.5f));
                    if (i == 0 || i == 10)
                        previewTexture.SetPixel(xPos, y, Color.red * 0.5f);
                }
            }

            for (int i = 0; i <= 10; i++)
            {
                int yPos = i * height / 10;
                for (int x = 0; x < width; x++)
                {
                    previewTexture.SetPixel(x, yPos, new Color(0.2f, 0.2f, 0.3f, 0.5f));
                }
            }

            if (showSeamTransitionZones)
            {
                float leftSeamU = 0.0f;
                float rightSeamU = 1.0f;
                float zoneWidth = 0.05f;

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < zoneWidth * width; x++)
                    {
                        float alpha = 1f - (x / (zoneWidth * width));
                        previewTexture.SetPixel(x, y, new Color(1f, 0f, 0f, alpha * 0.2f));
                    }
                    for (int x = (int)((1f - zoneWidth) * width); x < width; x++)
                    {
                        float alpha = 1f - ((width - x) / (zoneWidth * width));
                        previewTexture.SetPixel(x, y, new Color(1f, 0f, 0f, alpha * 0.2f));
                    }
                }
            }

            foreach (var data in debugData)
            {
                int px = Mathf.Clamp(Mathf.RoundToInt(data.projectedUV.x * width), 0, width - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt(data.projectedUV.y * height), 0, height - 1);

                Color pointColor = data.wasOnSeam
                    ? (data.correctedAngularError < 0.3f ? correctedPointColor : errorPointColor)
                    : correctPointColor;

                DrawPixelPoint(previewTexture, px, py, 5, pointColor);

                if (data.wasOnSeam && showAngularErrorIndicator)
                {
                    int errorBarWidth = Mathf.Clamp(Mathf.RoundToInt(data.originalAngularError * 20), 1, 20);
                    for (int i = 0; i < errorBarWidth; i++)
                    {
                        if (px + i < width)
                            previewTexture.SetPixel(px + i, py - 8, Color.red * 0.8f);
                    }
                }

                if (data.wasOnSeam)
                {
                    int cpx = Mathf.Clamp(Mathf.RoundToInt((data.correctedUV.x + 1f) * width), 0, width - 1);
                    if (Mathf.Abs(cpx - px) > 10)
                    {
                        DrawPixelPoint(previewTexture, cpx, py, 3, Color.yellow * 0.5f);

                        DrawDashedLine(previewTexture, px, py, cpx, py, Color.yellow * 0.3f);
                    }
                }
            }

            previewTexture.Apply();
        }

        private void DrawPixelPoint(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist <= radius && x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                    {
                        if (dist > radius - 1 || radius <= 2)
                            tex.SetPixel(x, y, color);
                        else
                            tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), color, 0.8f));
                    }
                }
            }
        }

        private void DrawDashedLine(Texture2D tex, int x1, int y1, int x2, int y2, Color color)
        {
            int steps = Mathf.Abs(x2 - x1) + Mathf.Abs(y2 - y1);
            int dashLength = 4;
            int gapLength = 3;

            for (int i = 0; i <= steps; i++)
            {
                if (i % (dashLength + gapLength) < dashLength)
                {
                    float t = i / (float)steps;
                    int x = Mathf.RoundToInt(Mathf.Lerp(x1, x2, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y1, y2, t));
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        tex.SetPixel(x, y, color);
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (!isVisible) return;
            if (!show3DProjectionLines || debugData == null) return;

            foreach (var data in debugData)
            {
                Vector3 worldPos = data.worldPosition3D;
                Vector3 origin = worldPos;

                Vector2 uv = data.projectedUV;
                float tunnelLength = tunnelGenerator != null ? tunnelGenerator.TotalLength : 200f;
                Vector2 world2D = new Vector2(
                    uv.x * TunnelProjection.TUNNEL_CIRCUMFERENCE,
                    uv.y * tunnelLength);

                Vector3 projectedPos = new Vector3(
                    world2D.x - TunnelProjection.TUNNEL_CIRCUMFERENCE * 0.5f,
                    0.5f,
                    world2D.y - tunnelLength * 0.5f);

                Gizmos.color = data.wasOnSeam ? correctedPointColor : correctPointColor;
                Gizmos.DrawSphere(worldPos, 0.1f);

                if (showProjectionVectors)
                {
                    Gizmos.color = lineColor;
                    Gizmos.DrawLine(origin, projectedPos);

                    Gizmos.color = data.wasOnSeam ? errorPointColor : Color.cyan;
                    Gizmos.DrawWireSphere(projectedPos, 0.15f);
                }
            }

            if (showSeamTransitionZones && tunnelGenerator != null && trackSystem != null)
            {
                Gizmos.color = seamZoneColor;
                float tunnelLength = tunnelGenerator.TotalLength;

                float leftSeamAngle = Mathf.PI * 0.1f;
                float rightSeamAngle = Mathf.PI * 1.9f;
                float seamZone = 0.15f * Mathf.PI;

                for (float dist = 0; dist <= tunnelLength; dist += 3f)
                {
                    for (float a = -seamZone; a <= seamZone; a += 0.05f)
                    {
                        Vector3 pos = trackSystem.GetPositionAtDistance(dist);

                        float angle = leftSeamAngle + a;
                        Vector3 seamPos = pos + new Vector3(
                            Mathf.Cos(angle) * GameConstants.TUNNEL_RADIUS,
                            Mathf.Sin(angle) * GameConstants.TUNNEL_RADIUS,
                            0f);
                        Gizmos.DrawSphere(seamPos, 0.03f);

                        angle = rightSeamAngle + a;
                        seamPos = pos + new Vector3(
                            Mathf.Cos(angle) * GameConstants.TUNNEL_RADIUS,
                            Mathf.Sin(angle) * GameConstants.TUNNEL_RADIUS,
                            0f);
                        Gizmos.DrawSphere(seamPos, 0.03f);
                    }
                }
            }
        }

        public void PrintProjectionAnalysis()
        {
            if (debugData == null)
            {
                RefreshDebugData();
                if (debugData == null) return;
            }

            int seamCount = 0;
            int highErrorCount = 0;
            float totalError = 0f;

            foreach (var data in debugData)
            {
                if (data.wasOnSeam) seamCount++;
                if (data.originalAngularError > 0.3f) highErrorCount++;
                totalError += data.originalAngularError;

                if (data.wasOnSeam)
                {
                    Debug.Log($"[ProjectionDebug] {data.defectId}: " +
                              $"原始UV=({data.projectedUV.x:F4}, {data.projectedUV.y:F4}), " +
                              $"修正UV=({data.correctedUV.x:F4}, {data.correctedUV.y:F4}), " +
                              $"角误差={data.originalAngularError:F3}, " +
                              $"象限={data.seamQuadrant}");
                }
            }

            float avgError = debugData.Count > 0 ? totalError / debugData.Count : 0f;
            Debug.Log($"[ProjectionDebug] 总览: 总数={debugData.Count}, " +
                     $"接缝处={seamCount}, 高误差={highErrorCount}, 平均误差={avgError:F4}");
        }

        public Texture2D GetDebugTexture()
        {
            if (previewTexture == null)
                InitializePreviewTexture();
            if (debugData == null)
                RefreshDebugData();
            return previewTexture;
        }

        private void OnDestroy()
        {
            if (previewTexture != null)
                Destroy(previewTexture);
        }
    }
}
