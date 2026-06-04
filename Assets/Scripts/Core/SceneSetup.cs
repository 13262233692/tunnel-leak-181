using UnityEngine;

namespace TunnelInspection
{
    public class SceneSetup : MonoBehaviour
    {
        [Header("Auto Setup")]
        public bool setupOnAwake = true;

        [Header("Config")]
        public float tunnelLength = 200f;
        public int defectDensity = 15;
        public int tunnelSegments = 100;

        private void Awake()
        {
            if (setupOnAwake)
                SetupScene();
        }

        public void SetupScene()
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            GameObject gameManagerObj = new GameObject("GameManager");
            GameManager gm = gameManagerObj.AddComponent<GameManager>();

            GameObject tunnelObj = new GameObject("Tunnel");
            tunnelObj.transform.position = Vector3.zero;
            TunnelGenerator tunnelGen = tunnelObj.AddComponent<TunnelGenerator>();
            tunnelGen.totalSegments = tunnelSegments;
            gm.tunnelGenerator = tunnelGen;

            GameObject envObj = new GameObject("Environment");
            envObj.transform.SetParent(tunnelObj.transform);
            TunnelEnvironment env = envObj.AddComponent<TunnelEnvironment>();
            gm.tunnelEnvironment = env;

            GameObject trackObj = new GameObject("TrackSystem");
            trackObj.transform.SetParent(tunnelObj.transform);
            TrackSystem track = trackObj.AddComponent<TrackSystem>();
            track.tunnelGenerator = tunnelGen;
            track.trackLength = tunnelLength;
            gm.trackSystem = track;

            GameObject defectObj = new GameObject("DefectGenerator");
            defectObj.transform.SetParent(tunnelObj.transform);
            DefectGenerator defectGen = defectObj.AddComponent<DefectGenerator>();
            defectGen.tunnelGenerator = tunnelGen;
            defectGen.trackSystem = track;
            defectGen.defectDensity = defectDensity;
            gm.defectGenerator = defectGen;

            GameObject vehicleObj = new GameObject("InspectionVehicle");
            vehicleObj.transform.position = new Vector3(0f, -GameConstants.TUNNEL_RADIUS * 0.7f + 0.3f, 0f);
            InspectionVehicle vehicle = vehicleObj.AddComponent<InspectionVehicle>();
            vehicle.trackSystem = track;
            vehicle.defectGenerator = defectGen;
            gm.vehicle = vehicle;

            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.transform.SetParent(vehicleObj.transform);
            cameraObj.transform.localPosition = new Vector3(0f, 1.5f, -2f);
            cameraObj.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cameraObj.AddComponent<AudioListener>();
            CameraController camCtrl = cameraObj.AddComponent<CameraController>();
            camCtrl.vehicle = vehicle;
            gm.cameraController = camCtrl;
            vehicle.cameraController = camCtrl;

            GameObject markingObj = new GameObject("MarkingTool");
            MarkingTool markingTool = markingObj.AddComponent<MarkingTool>();
            markingTool.vehicle = vehicle;
            markingTool.cameraController = camCtrl;
            markingTool.defectGenerator = defectGen;
            gm.markingTool = markingTool;

            GameObject reportObj = new GameObject("InspectionReport");
            InspectionReport report = reportObj.AddComponent<InspectionReport>();
            report.markingTool = markingTool;
            report.defectGenerator = defectGen;
            report.vehicle = vehicle;
            gm.inspectionReport = report;

            GameObject scoringObj = new GameObject("ScoringSystem");
            ScoringSystem scoring = scoringObj.AddComponent<ScoringSystem>();
            gm.scoringSystem = scoring;
            report.scoringSystem = scoring;

            GameObject seamFixObj = new GameObject("SeamWrappingFix");
            SeamWrappingFix seamFix = seamFixObj.AddComponent<SeamWrappingFix>();
            seamFix.defectGenerator = defectGen;

            GameObject conditionMgrObj = new GameObject("ConditionManager");
            ConditionManager conditionMgr = conditionMgrObj.AddComponent<ConditionManager>();
            conditionMgr.defectGenerator = defectGen;
            conditionMgr.tunnelEnvironment = env;
            conditionMgr.vibrationTarget = tunnelObj;

            GameObject historyMgrObj = new GameObject("HistoricalDataManager");
            HistoricalDataManager historyMgr = historyMgrObj.AddComponent<HistoricalDataManager>();
            historyMgr.tunnelName = "地铁1号线南段";

            GameObject trendAnalyzerObj = new GameObject("TrendAnalyzer");
            TrendAnalyzer trendAnalyzer = trendAnalyzerObj.AddComponent<TrendAnalyzer>();
            trendAnalyzer.historicalDataManager = historyMgr;

            CreateUI(gm, markingTool, report, scoring, vehicle, tunnelGen, defectGen,
                     seamFix, conditionMgr, historyMgr, trendAnalyzer, env);

            Debug.Log("[SceneSetup] 场景初始化完成");
            Debug.Log($"  隧道段数: {tunnelSegments}");
            Debug.Log($"  病害密度: {defectDensity}/100m");
            Debug.Log($"  隧道长度: {tunnelLength}m");
            Debug.Log($"  接缝环绕修复: 已启用");
            Debug.Log($"  工况系统: 已启用");
            Debug.Log($"  历史数据系统: 已启用");
            Debug.Log($"  趋势分析系统: 已启用");
        }

        private void CreateUI(GameManager gm, MarkingTool markingTool, InspectionReport report, ScoringSystem scoring,
                              InspectionVehicle vehicle, TunnelGenerator tunnelGen, DefectGenerator defectGen,
                              SeamWrappingFix seamFix, ConditionManager conditionMgr,
                              HistoricalDataManager historyMgr, TrendAnalyzer trendAnalyzer, TunnelEnvironment env)
        {
            GameObject canvasObj = new GameObject("UI_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject hudObj = CreatePanel(canvasObj.transform, "HUD", true);
            HUDUI hud = hudObj.AddComponent<HUDUI>();
            hud.gameManager = gm;
            hud.vehicle = vehicle;
            hud.markingTool = markingTool;
            hud.defectGenerator = gm.defectGenerator;
            gm.hudUI = hud;

            CreateHUDLabels(hudObj);

            GameObject menuObj = CreatePanel(canvasObj.transform, "MainMenu", true);
            MainMenuUI mainMenu = menuObj.AddComponent<MainMenuUI>();
            mainMenu.gameManager = gm;
            gm.mainMenuUI = mainMenu;

            GameObject reportUIObj = CreatePanel(canvasObj.transform, "ReportUI", false);
            ReportUI reportUI = reportUIObj.AddComponent<ReportUI>();
            reportUI.inspectionReport = report;
            reportUI.tunnelGenerator = tunnelGen;
            reportUI.vehicle = vehicle;
            reportUI.historicalDataManager = historyMgr;
            reportUI.trendAnalyzer = trendAnalyzer;
            reportUI.conditionManager = conditionMgr;
            gm.reportUI = reportUI;

            report.conditionManager = conditionMgr;
            report.historicalDataManager = historyMgr;

            conditionMgr.historicalDataManager = historyMgr;

            GameObject conditionUIObj = CreatePanel(canvasObj.transform, "ConditionUI", false);
            ConditionUI conditionUI = conditionUIObj.AddComponent<ConditionUI>();
            conditionUI.conditionManager = conditionMgr;
            conditionUI.defectGenerator = defectGen;
            conditionUI.tunnelEnvironment = env;
            gm.conditionUI = conditionUI;

            GameObject trendUIObj = CreatePanel(canvasObj.transform, "TrendUI", false);
            TrendUI trendUI = trendUIObj.AddComponent<TrendUI>();
            trendUI.analyzer = trendAnalyzer;
            trendUI.historyManager = historyMgr;
            trendUI.conditionManager = conditionMgr;
            gm.trendUI = trendUI;

            TrendChartGenerator chartGen = trendUIObj.AddComponent<TrendChartGenerator>();
            trendUI.chartGenerator = chartGen;

            GameObject scoreUIObj = CreatePanel(canvasObj.transform, "ScoreUI", true);
            ScoreUI scoreUI = scoreUIObj.AddComponent<ScoreUI>();
            scoreUI.scoringSystem = scoring;
            gm.scoreUI = scoreUI;

            GameObject completeUIObj = CreatePanel(canvasObj.transform, "TrainingComplete", false);
            TrainingCompleteUI completeUI = completeUIObj.AddComponent<TrainingCompleteUI>();
            completeUI.gameManager = gm;
            completeUI.inspectionReport = report;
            completeUI.scoringSystem = scoring;
            gm.trainingCompleteUI = completeUI;
        }

        private GameObject CreatePanel(Transform parent, string name, bool fullScreen)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent);

            RectTransform rt = panel.AddComponent<RectTransform>();
            if (fullScreen)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
            }

            panel.AddComponent<CanvasRenderer>();
            panel.AddComponent<Image>().color = new Color(0, 0, 0, 0);

            return panel;
        }

        private void CreateHUDLabels(GameObject hudObj)
        {
            CreateUILabel(hudObj.transform, "TimeLabel", new Vector2(0, 1), new Vector2(20, -20), new Vector2(200, 40));
            CreateUILabel(hudObj.transform, "SpeedLabel", new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(150, 30));
            CreateUILabel(hudObj.transform, "ProgressLabel", new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(300, 30));
            CreateUILabel(hudObj.transform, "MarkedLabel", new Vector2(1, 1), new Vector2(-200, -20), new Vector2(180, 30));
        }

        private GameObject CreateUILabel(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            GameObject label = new GameObject(name);
            label.transform.SetParent(parent);

            RectTransform rt = label.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;

            label.AddComponent<CanvasRenderer>();
            Text text = label.AddComponent<Text>();
            text.font = Resources.GetBuiltinAsset<Font>("Arial.ttf");
            text.fontSize = 18;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;

            return label;
        }
    }
}
