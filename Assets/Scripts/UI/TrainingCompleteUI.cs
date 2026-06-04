using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace TunnelInspection
{
    public class TrainingCompleteUI : MonoBehaviour
    {
        [Header("Panel")]
        public GameObject completePanel;

        [Header("Results Display")]
        public Text titleText;
        public Text gradeText;
        public Text totalScoreText;
        public Image gradeBadgeImage;

        [Header("Score Breakdown")]
        public Text completenessText;
        public Text accuracyText;
        public Text timeText;
        public Slider completenessBar;
        public Slider accuracyBar;
        public Slider timeBar;

        [Header("Statistics")]
        public Text totalDefectsText;
        public Text correctMarkedText;
        public Text missedText;
        public Text falsePositiveText;
        public Text inspectionTimeText;
        public Text inspectionDistanceText;

        [Header("Buttons")]
        public Button viewReportButton;
        public Button retryButton;
        public Button mainMenuButton;
        public Button exportButton;

        [Header("Animation")]
        public float revealDuration = 2f;
        public AnimationCurve revealCurve;

        [Header("Grade Colors")]
        public Color gradeAColor = new Color(0.3f, 0.7f, 0.3f);
        public Color gradeBColor = new Color(0.5f, 0.7f, 0.3f);
        public Color gradeCColor = new Color(0.8f, 0.7f, 0.2f);
        public Color gradeDColor = new Color(0.9f, 0.5f, 0.1f);
        public Color gradeFColor = new Color(0.8f, 0.2f, 0.2f);

        [Header("References")]
        public GameManager gameManager;
        public InspectionReport inspectionReport;
        public ScoringSystem scoringSystem;

        private void Start()
        {
            if (viewReportButton != null)
                viewReportButton.onClick.AddListener(OnViewReport);
            if (retryButton != null)
                retryButton.onClick.AddListener(OnRetry);
            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(OnMainMenu);
            if (exportButton != null)
                exportButton.onClick.AddListener(OnExport);

            if (completePanel != null)
                completePanel.SetActive(false);
        }

        public void ShowResults(InspectionSession session)
        {
            if (completePanel != null)
                completePanel.SetActive(true);

            StartCoroutine(RevealResults(session));
        }

        private IEnumerator RevealResults(InspectionSession session)
        {
            yield return new WaitForSecondsRealtime(0.5f);

            GradeLevel grade = scoringSystem != null ? scoringSystem.CurrentGrade : GradeLevel.F;
            string gradeDescription = scoringSystem != null ? scoringSystem.GetGradeDescription(grade) : "";

            if (titleText != null)
                titleText.text = "巡检训练完成";

            if (gradeText != null)
            {
                gradeText.text = grade.ToString();
                gradeText.color = GetGradeColor(grade);
            }

            if (gradeBadgeImage != null)
                gradeBadgeImage.color = GetGradeColor(grade);

            float elapsed = 0f;
            float startScore = 0f;
            float targetScore = session.totalScore;

            while (elapsed < revealDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = revealCurve != null ? revealCurve.Evaluate(elapsed / revealDuration) : elapsed / revealDuration;

                float currentScore = Mathf.Lerp(startScore, targetScore, t);

                if (totalScoreText != null)
                    totalScoreText.text = $"{currentScore:F0} 分";

                yield return null;
            }

            if (totalScoreText != null)
                totalScoreText.text = $"{targetScore:F0} 分";

            if (completenessText != null)
                completenessText.text = $"完整度: {session.completenessScore:F0}";
            if (accuracyText != null)
                accuracyText.text = $"准确度: {session.accuracyScore:F0}";
            if (timeText != null)
                timeText.text = $"时间: {session.timeScore:F0}";

            if (completenessBar != null)
                completenessBar.value = session.completenessScore / 100f;
            if (accuracyBar != null)
                accuracyBar.value = session.accuracyScore / 100f;
            if (timeBar != null)
                timeBar.value = session.timeScore / 100f;

            if (totalDefectsText != null)
                totalDefectsText.text = $"总病害: {session.totalDefectsCount}";
            if (correctMarkedText != null)
                correctMarkedText.text = $"正确标记: {session.correctlyMarkedCount}";
            if (missedText != null)
                missedText.text = $"漏检: {session.missedCount}";
            if (falsePositiveText != null)
                falsePositiveText.text = $"误报: {session.falsePositiveCount}";
            if (inspectionTimeText != null)
                inspectionTimeText.text = $"巡检时长: {session.elapsedSeconds / 60f:F1} 分钟";
            if (inspectionDistanceText != null)
                inspectionDistanceText.text = $"巡检距离: {session.totalDistance:F0} 米";
        }

        private Color GetGradeColor(GradeLevel grade)
        {
            switch (grade)
            {
                case GradeLevel.A: return gradeAColor;
                case GradeLevel.B: return gradeBColor;
                case GradeLevel.C: return gradeCColor;
                case GradeLevel.D: return gradeDColor;
                case GradeLevel.F: return gradeFColor;
                default: return Color.white;
            }
        }

        private void OnViewReport()
        {
            if (gameManager != null)
                gameManager.SetState(InspectionState.Report);
        }

        private void OnRetry()
        {
            if (gameManager != null)
                gameManager.SetState(InspectionState.Inspecting);
        }

        private void OnMainMenu()
        {
            if (gameManager != null)
                gameManager.SetState(InspectionState.MainMenu);
        }

        private void OnExport()
        {
            if (inspectionReport != null)
            {
                string path = System.IO.Path.Combine(
                    Application.persistentDataPath,
                    $"TrainingReport_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt");
                inspectionReport.SaveReportToFile(path);
                Debug.Log($"报告已导出至: {path}");
            }
        }
    }
}
