using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class TrendChartGenerator : MonoBehaviour
    {
        public static Color BACKGROUND_COLOR = new Color32(20, 22, 30, 255);
        public static Color GRID_COLOR = new Color32(60, 65, 80, 255);
        public static Color TEXT_COLOR = new Color32(220, 220, 230, 255);

        [Header("Chart Settings")]
        public int textureWidth = 800;
        public int textureHeight = 400;
        public int margin = 60;
        public int pointRadius = 4;
        public float lineThickness = 2f;

        [Header("Data")]
        public List<TrendDataSet> datasets;
        public TrendDataType currentDataType;

        [Header("Colors")]
        public Color backgroundColor = new Color32(20, 22, 30, 255);
        public Color gridColor = new Color32(60, 65, 80, 255);
        public Color axisColor = new Color32(180, 180, 200, 255);
        public Color textColor = new Color32(220, 220, 230, 255);

        private Texture2D chartTexture;

        public Texture2D GenerateChart(TrendDataType dataType, TrendAnalyzer analyzer)
        {
            if (analyzer == null) return null;

            currentDataType = dataType;
            datasets = analyzer.GenerateTrendData(dataType);

            return GenerateChart(datasets);
        }

        public Texture2D GenerateChart(List<TrendDataSet> dataSets)
        {
            datasets = dataSets;

            if (datasets == null || datasets.Count == 0)
            {
                return GenerateEmptyChart();
            }

            if (chartTexture != null)
                Destroy(chartTexture);

            chartTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
            chartTexture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[textureWidth * textureHeight];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = backgroundColor;

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (var set in datasets)
            {
                foreach (var point in set.points)
                {
                    if (point.xValue < minX) minX = point.xValue;
                    if (point.xValue > maxX) maxX = point.xValue;
                    if (point.yValue < minY) minY = point.yValue;
                    if (point.yValue > maxY) maxY = point.yValue;
                }
            }

            if (Mathf.Approximately(minY, maxY))
            {
                minY = 0;
                maxY = minY + 10;
            }

            minY = Mathf.Floor(minY * 0.9f);
            maxY = Mathf.Ceil(maxY * 1.1f);

            DrawGrid(pixels, minX, maxX, minY, maxY);
            DrawAxes(pixels, minX, maxX, minY, maxY);

            foreach (var set in datasets)
            {
                DrawDataSet(pixels, set, minX, maxX, minY, maxY);
            }

            DrawXLabels(pixels, datasets, minX, maxX);
            DrawYLabels(pixels, minY, maxY);
            DrawLegend(pixels, datasets);

            chartTexture.SetPixels32(pixels);
            chartTexture.Apply();

            return chartTexture;
        }

        private Texture2D GenerateEmptyChart()
        {
            if (chartTexture != null)
                Destroy(chartTexture);

            chartTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
            chartTexture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[textureWidth * textureHeight];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = backgroundColor;

            for (int x = margin; x < textureWidth - margin; x++)
            {
                for (int y = margin; y < textureHeight - margin; y++)
                {
                    if ((x + y) % 20 < 2)
                        pixels[y * textureWidth + x] = gridColor;
                }
            }

            DrawText(pixels, textureWidth / 2 - 80, textureHeight / 2, "暂无历史数据", Color.gray, 2);

            chartTexture.SetPixels32(pixels);
            chartTexture.Apply();
            return chartTexture;
        }

        private void DrawGrid(Color32[] pixels, float minX, float maxX, float minY, float maxY)
        {
            int xStart = margin;
            int xEnd = textureWidth - margin;
            int yStart = margin;
            int yEnd = textureHeight - margin;

            int gridLinesX = 6;
            int gridLinesY = 5;

            for (int i = 0; i <= gridLinesX; i++)
            {
                float t = (float)i / gridLinesX;
                int x = Mathf.RoundToInt(Mathf.Lerp(xStart, xEnd, t));

                for (int y = yStart; y < yEnd; y++)
                {
                    if (y % 2 == 0)
                        pixels[y * textureWidth + x] = gridColor;
                }
            }

            for (int i = 0; i <= gridLinesY; i++)
            {
                float t = (float)i / gridLinesY;
                int y = Mathf.RoundToInt(Mathf.Lerp(yStart, yEnd, t));

                for (int x = xStart; x < xEnd; x++)
                {
                    if (x % 2 == 0)
                        pixels[y * textureWidth + x] = gridColor;
                }
            }
        }

        private void DrawAxes(Color32[] pixels, float minX, float maxX, float minY, float maxY)
        {
            int xStart = margin;
            int xEnd = textureWidth - margin;
            int yStart = margin;
            int yEnd = textureHeight - margin;

            for (int x = xStart; x < xEnd; x++)
            {
                pixels[yStart * textureWidth + x] = axisColor;
                pixels[(yStart + 1) * textureWidth + x] = axisColor;
            }

            for (int y = yStart; y < yEnd; y++)
            {
                pixels[y * textureWidth + xStart] = axisColor;
                pixels[y * textureWidth + xStart + 1] = axisColor;
            }

            for (int x = xStart; x < xEnd; x++)
            {
                pixels[(yEnd - 1) * textureWidth + x] = axisColor;
                pixels[yEnd * textureWidth + x] = axisColor;
            }

            for (int y = yStart; y < yEnd; y++)
            {
                pixels[y * textureWidth + (xEnd - 1)] = axisColor;
                pixels[y * textureWidth + xEnd] = axisColor;
            }
        }

        private void DrawDataSet(Color32[] pixels, TrendDataSet dataSet, float minX, float maxX, float minY, float maxY)
        {
            if (dataSet.points.Count < 2) return;

            int xStart = margin;
            int xEnd = textureWidth - margin;
            int yStart = margin;
            int yEnd = textureHeight - margin;

            List<Vector2Int> pixelPoints = new List<Vector2Int>();

            foreach (var point in dataSet.points)
            {
                float tX = Mathf.InverseLerp(minX, maxX, point.xValue);
                float tY = Mathf.InverseLerp(minY, maxY, point.yValue);

                int x = Mathf.RoundToInt(Mathf.Lerp(xStart, xEnd, tX));
                int y = Mathf.RoundToInt(Mathf.Lerp(yStart, yEnd, tY));

                pixelPoints.Add(new Vector2Int(x, y));
            }

            if (dataSet.showLine)
            {
                for (int i = 0; i < pixelPoints.Count - 1; i++)
                {
                    DrawLine(pixels, pixelPoints[i], pixelPoints[i + 1], dataSet.lineColor, dataSet.lineWidth);
                }
            }

            if (dataSet.showPoints)
            {
                foreach (var point in pixelPoints)
                {
                    DrawCircle(pixels, point.x, point.y, pointRadius, dataSet.lineColor, fill: true);
                    DrawCircle(pixels, point.x, point.y, pointRadius + 1, dataSet.lineColor, fill: false);
                }
            }

            if (dataSet.showLine && dataSet.points.Count > 2)
            {
                for (int i = 0; i < pixelPoints.Count; i++)
                {
                    int x = pixelPoints[i].x;
                    int bottomY = yStart;

                    Color fillColor = new Color(dataSet.fillColor.r, dataSet.fillColor.g, dataSet.fillColor.b, 0.3f);

                    for (int y = bottomY; y < pixelPoints[i].y; y++)
                    {
                        if (x >= 0 && x < textureWidth && y >= 0 && y < textureHeight)
                        {
                            float alpha = Mathf.InverseLerp(bottomY, pixelPoints[i].y, y) * 0.15f;
                            pixels[y * textureWidth + x] = Color.Lerp(pixels[y * textureWidth + x], dataSet.fillColor, alpha);
                        }
                    }
                }
            }
        }

        private void DrawXLabels(Color32[] pixels, List<TrendDataSet> datasets, float minX, float maxX)
        {
            if (datasets.Count == 0 || datasets[0].points.Count < 2) return;

            var points = datasets[0].points;
            int xStart = margin;
            int xEnd = textureWidth - margin;
            int y = margin - 20;

            int labelCount = Mathf.Min(6, points.Count);
            int step = Mathf.Max(1, points.Count / labelCount);

            for (int i = 0; i < points.Count; i += step)
            {
                float t = Mathf.InverseLerp(minX, maxX, points[i].xValue);
                int x = Mathf.RoundToInt(Mathf.Lerp(xStart, xEnd, t));

                string label = points[i].date != default ? points[i].date.ToString("MM/dd") : $"P{i}";
                DrawText(pixels, x - label.Length * 4, y, label, textColor, 1);
            }
        }

        private void DrawYLabels(Color32[] pixels, float minY, float maxY)
        {
            int x = margin - 35;
            int yStart = margin;
            int yEnd = textureHeight - margin;

            int labelCount = 5;
            for (int i = 0; i <= labelCount; i++)
            {
                float t = (float)i / labelCount;
                int y = Mathf.RoundToInt(Mathf.Lerp(yStart, yEnd, t));
                float value = Mathf.Lerp(minY, maxY, t);

                string label = value.ToString("0");
                DrawText(pixels, x, y - 5, label, textColor, 1);
            }
        }

        private void DrawLegend(Color32[] pixels, List<TrendDataSet> datasets)
        {
            int startX = textureWidth - margin - 120;
            int startY = textureHeight - margin - 15 - datasets.Count * 16;

            for (int i = 0; i < datasets.Count; i++)
            {
                int y = startY + i * 16;

                for (int x = 0; x < 12; x++)
                {
                    for (int dy = 0; dy < 3; dy++)
                    {
                        pixels[(y + dy) * textureWidth + (startX + x)] = datasets[i].lineColor;
                    }
                }

                DrawText(pixels, startX + 18, y - 2, datasets[i].name, textColor, 1);
            }
        }

        private void DrawLine(Color32[] pixels, Vector2Int p1, Vector2Int p2, Color color, float thickness)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(p1, p2));

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(p1.x, p2.x, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(p1.y, p2.y, t));

                if (thickness <= 1f)
                {
                    SetPixel(pixels, x, y, color);
                }
                else
                {
                    int r = Mathf.CeilToInt(thickness / 2f);
                    for (int dx = -r; dx <= r; dx++)
                    {
                        for (int dy = -r; dy <= r; dy++)
                        {
                            if (dx * dx + dy * dy <= r * r)
                            {
                                SetPixel(pixels, x + dx, y + dy, color);
                            }
                        }
                    }
                }
            }
        }

        private void DrawCircle(Color32[] pixels, int cx, int cy, int radius, Color color, bool fill)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    int distSq = x * x + y * y;
                    if (fill && distSq <= radius * radius)
                    {
                        SetPixel(pixels, cx + x, cy + y, color);
                    }
                    else if (!fill && distSq >= radius * radius - radius && distSq <= radius * radius + radius)
                    {
                        SetPixel(pixels, cx + x, cy + y, color);
                    }
                }
            }
        }

        private void DrawText(Color32[] pixels, int x, int y, string text, Color color, int size = 1)
        {
            int currentX = x;
            int currentY = y;

            foreach (char c in text)
            {
                int charWidth = DrawCharacter(pixels, currentX, currentY, c, color, size);
                currentX += charWidth + 1 * size;
            }
        }

        private int DrawCharacter(Color32[] pixels, int x, int y, char c, Color color, int size)
        {
            int[,] pattern = GetCharacterPattern(c);
            if (pattern == null) return 5 * size;

            int charW = pattern.GetLength(0);
            int charH = pattern.GetLength(1);

            for (int px = 0; px < charW; px++)
            {
                for (int py = 0; py < charH; py++)
                {
                    if (pattern[px, py] == 1)
                    {
                        for (int sx = 0; sx < size; sx++)
                        {
                            for (int sy = 0; sy < size; sy++)
                            {
                                int targetX = x + px * size + sx;
                                int targetY = y + (charH - 1 - py) * size + sy;
                                SetPixel(pixels, targetX, targetY, color);
                            }
                        }
                    }
                }
            }

            return charW * size;
        }

        private int[,] GetCharacterPattern(char c)
        {
            switch (c)
            {
                case '0': return new int[,] { {1,1,1},{1,0,1},{1,0,1},{1,0,1},{1,1,1} };
                case '1': return new int[,] { {0,1,0},{1,1,0},{0,1,0},{0,1,0},{1,1,1} };
                case '2': return new int[,] { {1,1,1},{0,0,1},{1,1,1},{1,0,0},{1,1,1} };
                case '3': return new int[,] { {1,1,1},{0,0,1},{0,1,1},{0,0,1},{1,1,1} };
                case '4': return new int[,] { {1,0,1},{1,0,1},{1,1,1},{0,0,1},{0,0,1} };
                case '5': return new int[,] { {1,1,1},{1,0,0},{1,1,1},{0,0,1},{1,1,1} };
                case '6': return new int[,] { {1,1,1},{1,0,0},{1,1,1},{1,0,1},{1,1,1} };
                case '7': return new int[,] { {1,1,1},{0,0,1},{0,1,0},{0,1,0},{0,1,0} };
                case '8': return new int[,] { {1,1,1},{1,0,1},{1,1,1},{1,0,1},{1,1,1} };
                case '9': return new int[,] { {1,1,1},{1,0,1},{1,1,1},{0,0,1},{1,1,1} };
                case '/': return new int[,] { {0,0,1},{0,1,0},{0,1,0},{1,0,0},{1,0,0} };
                case '-': return new int[,] { {0,0,0},{0,0,0},{1,1,1},{0,0,0},{0,0,0} };
                case '.': return new int[,] { {0,0},{0,0},{0,0},{0,0},{1,1} };
                case ' ': return new int[,] { {0},{0},{0},{0},{0} };
                case ':': return new int[,] { {0},{1},{0},{1},{0} };
                case '%': return new int[,] { {1,0,1},{0,1,0},{0,1,0},{1,0,1},{1,0,1} };
                case '+': return new int[,] { {0,1,0},{0,1,0},{1,1,1},{0,1,0},{0,1,0} };
                case '(': return new int[,] { {0,1,1},{1,0,0},{1,0,0},{1,0,0},{0,1,1} };
                case ')': return new int[,] { {1,1,0},{0,0,1},{0,0,1},{0,0,1},{1,1,0} };
                default:
                    if (c >= 'A' && c <= 'Z') return GetLetterPattern(c);
                    if (c >= 'a' && c <= 'z') return GetLetterPattern(char.ToUpper(c));
                    return new int[,] { {1,1,1},{1,0,1},{1,1,1},{1,0,1},{1,1,1} };
            }
        }

        private int[,] GetLetterPattern(char c)
        {
            switch (c)
            {
                case 'A': return new int[,] { {0,1,1,0},{1,0,0,1},{1,1,1,1},{1,0,0,1},{1,0,0,1} };
                case 'B': return new int[,] { {1,1,1,0},{1,0,0,1},{1,1,1,0},{1,0,0,1},{1,1,1,0} };
                case 'C': return new int[,] { {0,1,1,1},{1,0,0,0},{1,0,0,0},{1,0,0,0},{0,1,1,1} };
                case 'D': return new int[,] { {1,1,1,0},{1,0,0,1},{1,0,0,1},{1,0,0,1},{1,1,1,0} };
                case 'E': return new int[,] { {1,1,1,1},{1,0,0,0},{1,1,1,0},{1,0,0,0},{1,1,1,1} };
                case 'F': return new int[,] { {1,1,1,1},{1,0,0,0},{1,1,1,0},{1,0,0,0},{1,0,0,0} };
                case 'G': return new int[,] { {0,1,1,1},{1,0,0,0},{1,0,1,1},{1,0,0,1},{0,1,1,1} };
                case 'H': return new int[,] { {1,0,0,1},{1,0,0,1},{1,1,1,1},{1,0,0,1},{1,0,0,1} };
                case 'I': return new int[,] { {1,1,1},{0,1,0},{0,1,0},{0,1,0},{1,1,1} };
                case 'J': return new int[,] { {0,0,1,1},{0,0,0,1},{0,0,0,1},{1,0,0,1},{0,1,1,0} };
                case 'K': return new int[,] { {1,0,0,1},{1,0,1,0},{1,1,0,0},{1,0,1,0},{1,0,0,1} };
                case 'L': return new int[,] { {1,0,0,0},{1,0,0,0},{1,0,0,0},{1,0,0,0},{1,1,1,1} };
                case 'M': return new int[,] { {1,0,0,0,1},{1,1,0,1,1},{1,0,1,0,1},{1,0,0,0,1},{1,0,0,0,1} };
                case 'N': return new int[,] { {1,0,0,1},{1,1,0,1},{1,0,1,1},{1,0,0,1},{1,0,0,1} };
                case 'O': return new int[,] { {0,1,1,0},{1,0,0,1},{1,0,0,1},{1,0,0,1},{0,1,1,0} };
                case 'P': return new int[,] { {1,1,1,0},{1,0,0,1},{1,1,1,0},{1,0,0,0},{1,0,0,0} };
                case 'Q': return new int[,] { {0,1,1,0},{1,0,0,1},{1,0,0,1},{1,0,1,1},{0,1,1,1} };
                case 'R': return new int[,] { {1,1,1,0},{1,0,0,1},{1,1,1,0},{1,0,1,0},{1,0,0,1} };
                case 'S': return new int[,] { {0,1,1,1},{1,0,0,0},{0,1,1,0},{0,0,0,1},{1,1,1,0} };
                case 'T': return new int[,] { {1,1,1,1,1},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0} };
                case 'U': return new int[,] { {1,0,0,1},{1,0,0,1},{1,0,0,1},{1,0,0,1},{0,1,1,0} };
                case 'V': return new int[,] { {1,0,0,0,1},{1,0,0,0,1},{0,1,0,1,0},{0,1,0,1,0},{0,0,1,0,0} };
                case 'W': return new int[,] { {1,0,0,0,1},{1,0,0,0,1},{1,0,1,0,1},{1,1,0,1,1},{1,0,0,0,1} };
                case 'X': return new int[,] { {1,0,0,1},{0,1,1,0},{0,1,1,0},{0,1,1,0},{1,0,0,1} };
                case 'Y': return new int[,] { {1,0,0,0,1},{0,1,0,1,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0} };
                case 'Z': return new int[,] { {1,1,1,1},{0,0,0,1},{0,1,1,0},{1,0,0,0},{1,1,1,1} };
                default: return new int[,] { {1,1,1},{1,0,1},{1,1,1},{1,0,1},{1,1,1} };
            }
        }

        private void SetPixel(Color32[] pixels, int x, int y, Color color)
        {
            if (x < 0 || x >= textureWidth || y < 0 || y >= textureHeight) return;
            pixels[y * textureWidth + x] = color;
        }

        public Texture2D GetChartTexture()
        {
            return chartTexture;
        }

        public void ClearChart()
        {
            if (chartTexture != null)
            {
                Destroy(chartTexture);
                chartTexture = null;
            }
        }

        private void OnDestroy()
        {
            ClearChart();
        }
    }
}
