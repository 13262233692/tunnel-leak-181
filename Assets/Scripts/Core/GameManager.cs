using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace TunnelInspection
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        public InspectionState currentState = InspectionState.MainMenu;
        public TrainingConfig trainingConfig;

        [Header("Scene References")]
        public TunnelGenerator tunnelGenerator;
        public TunnelEnvironment tunnelEnvironment;
        public TrackSystem trackSystem;
        public DefectGenerator defectGenerator;
        public InspectionVehicle vehicle;
        public CameraController cameraController;
        public MarkingTool markingTool;
        public InspectionReport inspectionReport;
        public ScoringSystem scoringSystem;

        [Header("UI References")]
        public HUDUI hudUI;
        public MainMenuUI mainMenuUI;
        public ReportUI reportUI;
        public ScoreUI scoreUI;
        public TrainingCompleteUI trainingCompleteUI;
        public ConditionUI conditionUI;
        public TrendUI trendUI;

        [Header("Time")]
        public float timeLimit = GameConstants.INSPECTION_TIME_LIMIT;
        public bool useTimeLimit = true;

        private float elapsedInspectionTime;
        private bool isPaused;
        private bool isInspectionComplete;

        public float ElapsedTime => elapsedInspectionTime;
        public float RemainingTime => useTimeLimit ? Mathf.Max(0f, timeLimit - elapsedInspectionTime) : float.MaxValue;
        public bool IsPaused => isPaused;
        public bool IsInspectionComplete => isInspectionComplete;
        public float Progress => vehicle != null ? vehicle.Progress : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (trainingConfig == null)
                trainingConfig = new TrainingConfig();
        }

        private void Start()
        {
            SetState(InspectionState.MainMenu);
        }

        private void Update()
        {
            if (currentState == InspectionState.Inspecting && !isPaused && !isInspectionComplete)
            {
                elapsedInspectionTime += Time.deltaTime;

                if (useTimeLimit && elapsedInspectionTime >= timeLimit)
                {
                    TimeUp();
                }

                if (vehicle != null && vehicle.Progress >= 0.99f)
                {
                    CompleteInspection();
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
            }
        }

        public void SetState(InspectionState newState)
        {
            InspectionState oldState = currentState;
            currentState = newState;

            switch (newState)
            {
                case InspectionState.MainMenu:
                    ShowMainMenu();
                    break;
                case InspectionState.Briefing:
                    ShowBriefing();
                    break;
                case InspectionState.Inspecting:
                    StartInspection();
                    break;
                case InspectionState.Marking:
                    EnterMarkingMode();
                    break;
                case InspectionState.Report:
                    ShowReport();
                    break;
                case InspectionState.Complete:
                    ShowComplete();
                    break;
            }
        }

        private void ShowMainMenu()
        {
            Time.timeScale = 0f;
            if (mainMenuUI != null) mainMenuUI.Show();
            if (hudUI != null) hudUI.Hide();
        }

        private void ShowBriefing()
        {
            Time.timeScale = 0f;
        }

        private void StartInspection()
        {
            Time.timeScale = 1f;
            isPaused = false;
            isInspectionComplete = false;
            elapsedInspectionTime = 0f;

            if (tunnelGenerator != null)
                tunnelGenerator.GenerateTunnel();

            if (defectGenerator != null)
                defectGenerator.GenerateDefects();

            if (vehicle != null)
                vehicle.ResetToStart();

            if (inspectionReport != null)
                inspectionReport.StartInspection();

            if (scoringSystem != null)
                scoringSystem.Reset();

            if (hudUI != null) hudUI.Show();
            if (mainMenuUI != null) mainMenuUI.Hide();
        }

        private void EnterMarkingMode()
        {
            if (markingTool != null)
                markingTool.SetMarkingMode(true);
        }

        private void ShowReport()
        {
            Time.timeScale = 0f;

            if (vehicle != null)
                vehicle.Stop();

            if (reportUI != null)
                reportUI.ShowReport();

            if (scoreUI != null && inspectionReport != null && inspectionReport.CurrentSession != null)
                scoreUI.ShowFinalScore(inspectionReport.CurrentSession);
        }

        private void ShowComplete()
        {
            Time.timeScale = 0f;

            if (inspectionReport != null)
            {
                var session = inspectionReport.GenerateReport();
                if (trainingCompleteUI != null)
                    trainingCompleteUI.ShowResults(session);
            }
        }

        public void CompleteInspection()
        {
            if (isInspectionComplete) return;
            isInspectionComplete = true;

            if (vehicle != null)
                vehicle.Stop();

            SetState(InspectionState.Complete);
        }

        private void TimeUp()
        {
            CompleteInspection();
        }

        public void TogglePause()
        {
            if (currentState != InspectionState.Inspecting) return;

            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
        }

        public void RestartTraining()
        {
            SetState(InspectionState.MainMenu);
        }

        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ApplyConfig(TrainingConfig config)
        {
            trainingConfig = config;

            if (tunnelGenerator != null)
                tunnelGenerator.totalSegments = Mathf.RoundToInt(config.tunnelLength / GameConstants.TUNNEL_SEGMENT_LENGTH);

            if (defectGenerator != null)
                defectGenerator.defectDensity = config.defectDensity;

            if (useTimeLimit)
                timeLimit = config.timeLimit;
        }

        public int GetTotalDefects()
        {
            return defectGenerator != null ? defectGenerator.TotalDefectCount : 0;
        }

        public int GetMarkedDefects()
        {
            return markingTool != null ? markingTool.MarkedCount : 0;
        }

        public string GetTimeDisplay()
        {
            float time = useTimeLimit ? RemainingTime : elapsedInspectionTime;
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            return $"{minutes:00}:{seconds:00}";
        }
    }
}
