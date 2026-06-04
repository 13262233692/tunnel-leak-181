using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class TunnelMapGenerator : MonoBehaviour
    {
        [Header("Map Dimensions")]
        public int textureWidth = 1024;
        public int textureHeight = 512;
        public int margin = 30;

        [Header("Colors")]
        public Color backgroundColor = new Color(0.05f, 0.05f, 0.08f);
        public Color wallColor = new Color(0.15f, 0.15f, 0.18f);
        public Color gridColor = new Color(0.2f, 0.2f, 0.25f, 0.5f);
        public Color seamLineColor = new Color(0.3f, 0.3f, 0.4f, 0.8f);
        public Color vehiclePositionColor = Color.white;

        [Header("Defect Colors")]
        public Color minorColor = new Color(0.3f, 0.8f, 0.3f);
        public Color moderateColor = new Color(0.9f, 0.8f, 0.2f);
        public Color severeColor = new Color(0.9f, 0.4f, 0.1f);
        public Color criticalColor = new Color(0.9f, 0.2f, 0.2f);
        public Color missedColor = new Color(0.6f, 0.2f, 0.2f);
        public Color unmarkedOutline = new Color(1f, 1f, 1f, 0.8f);

        [Header("Defect Sizes")]
        public float defectBaseSize = 8f;
        public float severityMultiplier = 1.5f;
        public float outlineWidth = 2f;

        [Header("References")]
        public TunnelGenerator tunnelGenerator;
        public DefectGenerator defectGenerator;
        public InspectionVehicle vehicle;

        [Header("Seam Correction")]
        public bool enableSeamWrapping = true;
        public float seamWrapThreshold = 0.98f;
        public float seamBlendWidth = 0.02f;

        private Texture2D mapTexture;
        private List<TunnelProjection.DefectProjectedData> projectedDefects;
        private bool isTextureDirty;

        public Texture2D MapTexture => mapTexture;
        public List<TunnelProjection.DefectProjectedData> ProjectedDefects => projectedDefects;

        private void Awake()
        {
            InitializeTexture();
        }

        private void InitializeTexture()
        {
            mapTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
            mapTexture.filterMode = FilterMode.Bilinear;
            mapTexture.wrapMode = TextureWrapMode.Clamp;
            isTextureDirty = true;
        }

        public Texture2D GenerateMap(InspectionSession session, float tunnelTotalLength)
        {
            if (mapTexture == null || mapTexture.width != textureWidth || mapTexture.height != textureHeight)
                InitializeTexture();

            projectedDefects = TunnelProjection.ProjectAllDefects(session.allDefects, tunnelTotalLength);

            ClearTexture();
            DrawBackground();
            DrawGrid(tunnelTotalLength);
            DrawSeamLines();
            DrawTunnelOutline();
            DrawDistanceMarkers(tunnelTotalLength);
            DrawAllDefects(projectedDefects, tunnelTotalLength);

            if (vehicle != null)
                DrawVehiclePosition(tunnelTotalLength);

            if (enableSeamWrapping)
                DrawSeamWrappedDefects(projectedDefects, tunnelTotalLength);

            DrawLegend();

            mapTexture.Apply();
            isTextureDirty = false;

            return mapTexture;
        }

        private void ClearTexture()
        {
            Color[] clearColors = new Color[textureWidth * textureHeight];
            for (int i = 0; i < clearColors.Length; i++)
                clearColors[i] = backgroundColor;
            mapTexture.SetPixels(clearColors);
        }

        private void DrawBackground()
        {
            int usableWidth = textureWidth - margin * 2;
            int usableHeight = textureHeight - margin * 2;

            for (int y = 0; y < usableHeight; y++)
            {
                for (int x = 0; x < usableWidth; x++)
                {
                    float u = x / (float)usableWidth;
                    float v = y / (float)usableHeight;

                    float verticalGradient = 1f - Mathf.Abs(v - 0.5f) * 1.5f;
                    float edgeFade = 1f;
                    if (u < 0.05f) edgeFade = u / 0.05f;
                    if (u > 0.95f) edgeFade = (1f - u) / 0.05f;

                    Color pixelColor = Color.Lerp(backgroundColor, wallColor, verticalGradient * edgeFade * 0.8f);
                    mapTexture.SetPixel(margin + x, margin + y, pixelColor);
                }
            }
        }

        private void DrawGrid(float tunnelTotalLength)
        {
            int usableWidth = textureWidth - margin * 2;
            int usableHeight = textureHeight - margin * 2;

            int verticalLines = 10;
            for (int i = 0; i <= verticalLines; i++)
            {
                float u = i / (float)verticalLines;
                int x = margin + Mathf.RoundToInt(u * usableWidth);

                bool isSeam = i == 0 || i == verticalLines;
                Color lineColor = isSeam ? seamLineColor : gridColor;

                for (int y = 0; y < usableHeight; y++)
                {
                    if (i % 2 == 0 && y % 4 == 0)
                        mapTexture.SetPixel(x, margin + y, lineColor);
                    else if (i % 2 != 0 && y % 6 < 2)
                        mapTexture.SetPixel(x, margin + y, lineColor);
                }
            }

            int horizontalLines = 10;
            for (int i = 0; i <= horizontalLines; i++)
            {
                float v = i / (float)horizontalLines;
                int y = margin + Mathf.RoundToInt(v * usableHeight);

                for (int x = 0; x < usableWidth; x++)
                {
                    if (i % 2 == 0 && x % 4 == 0)
                        mapTexture.SetPixel(margin + x, y, gridColor);
                    else if (i % 2 != 0 && x % 6 < 2)
                        mapTexture.SetPixel(margin + x, y, gridColor);
                }
            }
        }

        private void DrawSeamLines()
        {
            int usableHeight = textureHeight - margin * 2;
            float blendRange = Mathf.Max(1, seamBlendWidth * (textureWidth - margin * 2));

            for (int y = 0; y < usableHeight; y++)
            {
                for (int dx = 0; dx < blendRange * 2; dx++)
                {
                    float alpha = 1f - Mathf.Abs(dx - blendRange) / blendRange;
                    Color color = seamLineColor;
                    color.a *= alpha * 0.8f;

                    int leftX = margin - (int)blendRange + dx;
                    int rightX = textureWidth - margin - (int)blendRange + dx;

                    if (leftX >= 0 && leftX < textureWidth)
                        BlendPixel(leftX, margin + y, color);
                    if (rightX >= 0 && rightX < textureWidth)
                        BlendPixel(rightX, margin + y, color);
                }
            }
        }

        private void DrawTunnelOutline()
        {
            int usableWidth = textureWidth - margin * 2;
            int usableHeight = textureHeight - margin * 2;
            int lineThickness = 2;

            for (int i = 0; i < usableWidth; i++)
            {
                float u = i / (float)usableWidth;
                float arcHeight = Mathf.Sin(u * Mathf.PI) * 0.1f;

                for (int t = 0; t < lineThickness; t++)
                {
                    int topY = margin + (int)(arcHeight * usableHeight) + t;
                    int bottomY = margin + usableHeight - 1 - (int)(arcHeight * usableHeight) - t;

                    mapTexture.SetPixel(margin + i, topY, new Color(0.4f, 0.4f, 0.5f));
                    mapTexture.SetPixel(margin + i, bottomY, new Color(0.4f, 0.4f, 0.5f));
                }
            }
        }

        private void DrawDistanceMarkers(float tunnelTotalLength)
        {
            int usableWidth = textureWidth - margin * 2;
            int markerInterval = 10;

            for (float d = 0; d <= tunnelTotalLength; d += markerInterval)
            {
                float v = d / tunnelTotalLength;
                int y = margin + Mathf.RoundToInt(v * (textureHeight - margin * 2));

                for (int x = margin - 25; x < margin + 5; x++)
                {
                    if (x >= 0 && x < textureWidth)
                        mapTexture.SetPixel(x, y, gridColor);
                }

                DrawText(d.ToString("F0") + "m", margin - 25, y - 6, 8, Color.white);
            }
        }

        private void DrawAllDefects(List<TunnelProjection.DefectProjectedData> defects, float tunnelTotalLength)
        {
            foreach (var defect in defects)
            {
                Vector2 pixelPos = TunnelProjection.ProjectToPixel(
                    defect.projection, textureWidth, textureHeight, margin);

                DrawDefectMarker(pixelPos, defect, isWrapped: false);
            }
        }

        private void DrawSeamWrappedDefects(List<TunnelProjection.DefectProjectedData> defects, float tunnelTotalLength)
        {
            if (!enableSeamWrapping) return;

            foreach (var defect in defects)
            {
                float u = defect.projection.uv.x;

                if (u > seamWrapThreshold)
                {
                    Vector2 pixelPos = TunnelProjection.ProjectToPixel(
                        defect.projection, textureWidth, textureHeight, margin);
                    pixelPos.x -= (textureWidth - margin * 2);

                    DrawDefectMarker(pixelPos, defect, isWrapped: true);
                }
                else if (u < 1f - seamWrapThreshold && u > seamWrapThreshold * 0.5f)
                {
                    Vector2 pixelPos = TunnelProjection.ProjectToPixel(
                        defect.projection, textureWidth, textureHeight, margin);
                    pixelPos.x += (textureWidth - margin * 2);

                    DrawDefectMarker(pixelPos, defect, isWrapped: true);
                }
            }
        }

        private void DrawDefectMarker(Vector2 pos, TunnelProjection.DefectProjectedData defect, bool isWrapped)
        {
            if (pos.x < -20 || pos.x > textureWidth + 20 || pos.y < -20 || pos.y > textureHeight + 20)
                return;

            Color fillColor = GetSeverityColor(defect.severity);
            if (!defect.isMarked)
                fillColor = missedColor;

            float size = GetDefectSize(defect.severity);

            if (!defect.isMarked)
            {
                DrawOutlineCircle(pos, size + outlineWidth, unmarkedOutline, 1f);
            }

            if (isWrapped)
            {
                float blendFactor = 0.5f;
                fillColor.a *= blendFactor;
            }

            DrawFilledCircle(pos, size, fillColor);
            DrawDefectIcon(pos, size * 0.5f, defect.defectType, Color.white);

            if (defect.isMarked)
            {
                DrawCheckMark(pos, size * 0.3f, Color.white);
            }

            if (defect.projection.isOnSeam)
            {
                DrawSeamIndicator(pos, size * 1.5f, seamLineColor);
            }
        }

        private void DrawVehiclePosition(float tunnelTotalLength)
        {
            if (vehicle == null) return;

            float v = vehicle.CurrentDistance / tunnelTotalLength;
            int y = margin + Mathf.RoundToInt(v * (textureHeight - margin * 2));

            int centerX = textureWidth / 2;

            Vector2 pos = new Vector2(centerX, y);
            DrawTriangle(pos, 10f, vehiclePositionColor);
        }

        private void DrawFilledCircle(Vector2 center, float radius, Color color)
        {
            int minX = Mathf.Max(0, (int)(center.x - radius - 1));
            int maxX = Mathf.Min(textureWidth - 1, (int)(center.x + radius + 1));
            int minY = Mathf.Max(0, (int)(center.y - radius - 1));
            int maxY = Mathf.Min(textureHeight - 1, (int)(center.y + radius + 1));

            float radiusSq = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float distSq = dx * dx + dy * dy;

                    if (distSq < radiusSq)
                    {
                        float edge = Mathf.Sqrt(radiusSq) - Mathf.Sqrt(distSq);
                        float alpha = Mathf.Clamp01(edge);
                        Color pixelColor = color;
                        pixelColor.a *= alpha;
                        BlendPixel(x, y, pixelColor);
                    }
                }
            }
        }

        private void DrawOutlineCircle(Vector2 center, float radius, Color color, float thickness)
        {
            int minX = Mathf.Max(0, (int)(center.x - radius - 2));
            int maxX = Mathf.Min(textureWidth - 1, (int)(center.x + radius + 2));
            int minY = Mathf.Max(0, (int)(center.y - radius - 2));
            int maxY = Mathf.Min(textureHeight - 1, (int)(center.y + radius + 2));

            float innerRadius = radius - thickness * 0.5f;
            float outerRadius = radius + thickness * 0.5f;
            float innerSq = innerRadius * innerRadius;
            float outerSq = outerRadius * outerRadius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float distSq = dx * dx + dy * dy;

                    if (distSq >= innerSq && distSq <= outerSq)
                    {
                        BlendPixel(x, y, color);
                    }
                }
            }
        }

        private void DrawTriangle(Vector2 center, float size, Color color)
        {
            Vector2 p1 = center + new Vector2(0, size);
            Vector2 p2 = center + new Vector2(-size * 0.6f, -size * 0.5f);
            Vector2 p3 = center + new Vector2(size * 0.6f, -size * 0.5f);

            DrawFilledTriangle(p1, p2, p3, color);
        }

        private void DrawFilledTriangle(Vector2 p1, Vector2 p2, Vector2 p3, Color color)
        {
            int minX = Mathf.Max(0, (int)Mathf.Min(p1.x, Mathf.Min(p2.x, p3.x)) - 1);
            int maxX = Mathf.Min(textureWidth - 1, (int)Mathf.Max(p1.x, Mathf.Max(p2.x, p3.x)) + 1);
            int minY = Mathf.Max(0, (int)Mathf.Min(p1.y, Mathf.Min(p2.y, p3.y)) - 1);
            int maxY = Mathf.Min(textureHeight - 1, (int)Mathf.Max(p1.y, Mathf.Max(p2.y, p3.y)) + 1);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    if (IsPointInTriangle(p, p1, p2, p3))
                    {
                        BlendPixel(x, y, color);
                    }
                }
            }
        }

        private bool IsPointInTriangle(Vector2 p, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            float d1 = Sign(p, p1, p2);
            float d2 = Sign(p, p2, p3);
            float d3 = Sign(p, p3, p1);

            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);

            return !(hasNeg && hasPos);
        }

        private float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private void DrawDefectIcon(Vector2 center, float size, DefectType type, Color color)
        {
            int lineWidth = Mathf.Max(1, (int)(size * 0.2f));

            switch (type)
            {
                case DefectType.Crack:
                    DrawLine(center + Vector2.up * size * 0.5f, center + Vector2.down * size * 0.5f, color, lineWidth);
                    DrawLine(center + Vector2.left * size * 0.3f, center + Vector2.down * size * 0.2f, color, lineWidth);
                    DrawLine(center + Vector2.right * size * 0.2f, center + Vector2.down * size * 0.1f, color, lineWidth);
                    break;

                case DefectType.WaterLeakage:
                    DrawFilledCircle(center, size * 0.6f, color);
                    DrawFilledCircle(center + Vector2.down * size * 0.4f, size * 0.3f, color);
                    break;

                case DefectType.Spalling:
                    DrawFilledTriangle(
                        center + Vector2.up * size * 0.5f,
                        center + Vector2.left * size * 0.4f,
                        center + Vector2.right * size * 0.4f,
                        color);
                    break;

                case DefectType.Corrosion:
                    DrawFilledCircle(center, size * 0.5f, color);
                    DrawFilledCircle(center + Vector2.right * size * 0.3f, size * 0.3f, color);
                    DrawFilledCircle(center + Vector2.down * size * 0.3f, size * 0.25f, color);
                    break;

                case DefectType.Deformation:
                    DrawLine(center + Vector2.left * size, center + Vector2.right * size, color, lineWidth);
                    DrawLine(center, center + Vector2.up * size * 0.6f, color, lineWidth);
                    break;

                case DefectType.JointDamage:
                    DrawLine(center + Vector2.up * size, center + Vector2.down * size, color, lineWidth + 1);
                    DrawFilledCircle(center, size * 0.3f, color);
                    break;
            }
        }

        private void DrawCheckMark(Vector2 center, float size, Color color)
        {
            int lineWidth = Mathf.Max(2, (int)size);
            DrawLine(center + new Vector2(-size, -size * 0.3f), center + new Vector2(-size * 0.2f, size * 0.5f), color, lineWidth);
            DrawLine(center + new Vector2(-size * 0.2f, size * 0.5f), center + new Vector2(size, -size * 0.5f), color, lineWidth);
        }

        private void DrawSeamIndicator(Vector2 center, float size, Color color)
        {
            int lineWidth = 1;
            DrawLine(center + new Vector2(-size, -size), center + new Vector2(size, size), color, lineWidth);
            DrawLine(center + new Vector2(size, -size), center + new Vector2(-size, size), color, lineWidth);
        }

        private void DrawLine(Vector2 start, Vector2 end, Color color, int lineWidth)
        {
            int steps = (int)Vector2.Distance(start, end) * 2;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 pos = Vector2.Lerp(start, end, t);

                for (int wx = -lineWidth / 2; wx <= lineWidth / 2; wx++)
                {
                    for (int wy = -lineWidth / 2; wy <= lineWidth / 2; wy++)
                    {
                        int x = (int)pos.x + wx;
                        int y = (int)pos.y + wy;
                        if (x >= 0 && x < textureWidth && y >= 0 && y < textureHeight)
                        {
                            BlendPixel(x, y, color);
                        }
                    }
                }
            }
        }

        private void DrawText(string text, int x, int y, int fontSize, Color color)
        {
            DrawSimpleText(text, x, y, color);
        }

        private void DrawSimpleText(string text, int x, int y, Color color)
        {
            foreach (char c in text)
            {
                if (c >= '0' && c <= '9')
                {
                    DrawDigit(c - '0', x, y, color);
                    x += 6;
                }
                else if (c == 'm')
                {
                    DrawLetterM(x, y, color);
                    x += 6;
                }
                else if (c == '.')
                {
                    DrawFilledCircle(new Vector2(x + 2, y + 2), 2, color);
                    x += 3;
                }
                else
                {
                    x += 5;
                }
            }
        }

        private void DrawDigit(int digit, int x, int y, Color color)
        {
            int[,] patterns = {
                {1,1,1,1,0,1,1,0,1,1,0,1,1,1,1},
                {0,1,0,1,1,0,0,1,0,0,1,0,1,1,1},
                {1,1,1,0,0,1,1,1,1,1,0,0,1,1,1},
                {1,1,1,0,0,1,1,1,1,0,0,1,1,1,1},
                {1,0,1,1,0,1,1,1,1,0,0,1,0,0,1},
                {1,1,1,1,0,0,1,1,1,0,0,1,1,1,1},
                {1,1,1,1,0,0,1,1,1,1,0,1,1,1,1},
                {1,1,1,0,0,1,0,1,0,0,1,0,0,1,0},
                {1,1,1,1,0,1,1,1,1,1,0,1,1,1,1},
                {1,1,1,1,0,1,1,1,1,0,0,1,1,1,1}
            };

            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (patterns[digit, row * 3 + col] == 1)
                    {
                        BlendPixel(x + col, y + 4 - row, color);
                    }
                }
            }
        }

        private void DrawLetterM(int x, int y, Color color)
        {
            for (int i = 0; i < 5; i++)
            {
                BlendPixel(x, y + i, color);
                BlendPixel(x + 3, y + i, color);
            }
            BlendPixel(x + 1, y + 3, color);
            BlendPixel(x + 2, y + 2, color);
        }

        private void DrawLegend()
        {
            int legendX = margin + 10;
            int legendY = textureHeight - margin - 120;

            DrawSimpleText("图例:", legendX, legendY, Color.white);
            legendY += 20;

            DefectType[] types = { DefectType.Crack, DefectType.WaterLeakage, DefectType.Spalling,
                                   DefectType.Corrosion, DefectType.Deformation, DefectType.JointDamage };
            string[] names = { "裂缝", "渗水", "剥落", "腐蚀", "变形", "接缝" };

            for (int i = 0; i < types.Length; i++)
            {
                DrawDefectIcon(new Vector2(legendX + 8, legendY + 8), 6f, types[i], Color.white);
                DrawSimpleText(names[i], legendX + 20, legendY, Color.white);
                legendY += 16;
            }
        }

        private void BlendPixel(int x, int y, Color color)
        {
            if (x < 0 || x >= textureWidth || y < 0 || y >= textureHeight) return;

            Color existing = mapTexture.GetPixel(x, y);
            Color blended = Color.Lerp(existing, color, color.a);
            mapTexture.SetPixel(x, y, blended);
        }

        private Color GetSeverityColor(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return minorColor;
                case DefectSeverity.Moderate: return moderateColor;
                case DefectSeverity.Severe: return severeColor;
                case DefectSeverity.Critical: return criticalColor;
                default: return Color.gray;
            }
        }

        private float GetDefectSize(DefectSeverity severity)
        {
            return defectBaseSize * (1f + ((int)severity - 1) * 0.3f) * severityMultiplier;
        }

        public void SaveMapToPNG(string path)
        {
            if (mapTexture == null) return;

            byte[] bytes = mapTexture.EncodeToPNG();
            System.IO.File.WriteAllBytes(path, bytes);
            Debug.Log($"[TunnelMapGenerator] 地图已保存至: {path}");
        }

        private void OnDestroy()
        {
            if (mapTexture != null)
                Destroy(mapTexture);
        }
    }
}
