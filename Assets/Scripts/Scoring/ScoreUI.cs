using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace TunnelInspection
{
    public class ScoreUI : MonoBehaviour
    {
        [Header("Score Display")]
        public Text totalScoreText;
        public Text gradeText;
        public Text comboText;

        [Header("Score Bars")]
        public Slider completenessBar;
        public Slider accuracyBar;
        public Slider timeBar;
        public Text completenessValueText;
        public Text accuracyValueText;
        public Text timeValueText;

        [Header("Score Popup")]
        public GameObject scorePopupPrefab;
        public Transform popupParent;
        public float popupDuration = 1.5f;

        [Header("Grade Display")]
        public Image gradeBackground;
        public Color gradeAColor = new Color(0.3f, 0.7f, 0.3f);
        public Color gradeBColor = new Color(0.5f, 0.7f, 0.3f);
        public Color gradeCColor = new Color(0.8f, 0.7f, 0.2f);
        public Color gradeDColor = new Color(0.9f, 0.5f, 0.1f);
        public Color gradeFColor = new Color(0.8f, 0.2f, 0.2f);

        [Header("References")]
        public ScoringSystem scoringSystem;

        private float displayedScore;
        private Coroutine scoreAnimation;

        private void Start()
        {
            if (scoringSystem != null)
            {
                scoringSystem.OnScoreChanged += OnScoreChanged;
                scoringSystem.OnGradeChanged += OnGradeChanged;
                scoringSystem.OnComboChanged += OnComboChanged;
            }
        }

        private void Update()
        {
            UpdateScoreAnimation();
        }

        private void OnScoreChanged(float score)
        {
            if (scoreAnimation != null)
                StopCoroutine(scoreAnimation);
            scoreAnimation = StartCoroutine(AnimateScore(displayedScore, score, 0.5f));
        }

        private void OnGradeChanged(GradeLevel grade)
        {
            if (gradeText != null)
                gradeText.text = grade.ToString();

            if (gradeBackground != null)
            {
                switch (grade)
                {
                    case GradeLevel.A: gradeBackground.color = gradeAColor; break;
                    case GradeLevel.B: gradeBackground.color = gradeBColor; break;
                    case GradeLevel.C: gradeBackground.color = gradeCColor; break;
                    case GradeLevel.D: gradeBackground.color = gradeDColor; break;
                    case GradeLevel.F: gradeBackground.color = gradeFColor; break;
                }
            }
        }

        private void OnComboChanged(int combo)
        {
            if (comboText != null)
            {
                if (combo > 1)
                {
                    comboText.text = $"连击 x{combo}";
                    comboText.color = Color.yellow;
                    comboText.gameObject.SetActive(true);
                }
                else
                {
                    comboText.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateScoreAnimation()
        {
            if (totalScoreText != null)
                totalScoreText.text = $"得分: {displayedScore:F0}";
        }

        private IEnumerator AnimateScore(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = 1f - (1f - t) * (1f - t);
                displayedScore = Mathf.Lerp(from, to, t);
                yield return null;
            }
            displayedScore = to;
            scoreAnimation = null;
        }

        public void ShowScorePopup(float points, Vector3 worldPosition)
        {
            if (scorePopupPrefab != null && Camera.main != null)
            {
                Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPosition);
                GameObject popup = Instantiate(scorePopupPrefab, popupParent);
                popup.transform.position = screenPos;

                Text popupText = popup.GetComponent<Text>();
                if (popupText != null)
                {
                    popupText.text = $"+{points:F0}";
                    popupText.color = points > 0 ? Color.green : Color.red;
                }

                Destroy(popup, popupDuration);
            }
        }

        public void UpdateScoreBars(float completeness, float accuracy, float time)
        {
            if (completenessBar != null) completenessBar.value = completeness / 100f;
            if (accuracyBar != null) accuracyBar.value = accuracy / 100f;
            if (timeBar != null) timeBar.value = time / 100f;

            if (completenessValueText != null) completenessValueText.text = $"{completeness:F0}";
            if (accuracyValueText != null) accuracyValueText.text = $"{accuracy:F0}";
            if (timeValueText != null) timeValueText.text = $"{time:F0}";
        }

        public void ShowFinalScore(InspectionSession session)
        {
            if (totalScoreText != null)
                totalScoreText.text = $"最终得分: {session.totalScore:F0}";

            if (gradeText != null)
            {
                gradeText.text = $"等级: {scoringSystem.CurrentGrade}";
            }

            UpdateScoreBars(session.completenessScore, session.accuracyScore, session.timeScore);
        }
    }
}
