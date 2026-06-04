using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class MarkingTool : MonoBehaviour
    {
        [Header("Marking Settings")]
        public float markingRange = GameConstants.MARKING_RANGE;
        public float markingFOV = 90f;
        public LayerMask defectLayer = -1;

        [Header("Visual")]
        public GameObject crosshairPrefab;
        public Material selectionHighlightMaterial;
        public Color minorColor = Color.green;
        public Color moderateColor = Color.yellow;
        public Color severeColor = new Color(1f, 0.5f, 0f);
        public Color criticalColor = Color.red;

        [Header("Audio")]
        public AudioClip markSound;
        public AudioClip errorSound;
        public AudioClip selectSound;

        [Header("References")]
        public InspectionVehicle vehicle;
        public CameraController cameraController;
        public DefectGenerator defectGenerator;

        private DefectVisualizer selectedDefect;
        private DefectSeverity selectedSeverity = DefectSeverity.Moderate;
        private bool isMarkingMode;
        private List<DefectRecord> markedDefects = new List<DefectRecord>();
        private AudioSource audioSource;
        private GameObject crosshair;

        public DefectVisualizer SelectedDefect => selectedDefect;
        public DefectSeverity SelectedSeverity => selectedSeverity;
        public bool IsMarkingMode => isMarkingMode;
        public List<DefectRecord> MarkedDefects => markedDefects;
        public int MarkedCount => markedDefects.Count;

        public System.Action<DefectRecord> OnDefectMarked;
        public System.Action<DefectVisualizer> OnDefectSelected;
        public System.Action OnMarkingModeChanged;

        private void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0.5f;

            CreateCrosshair();
        }

        private void CreateCrosshair()
        {
            if (crosshairPrefab != null)
            {
                crosshair = Instantiate(crosshairPrefab, transform);
            }
            else
            {
                crosshair = new GameObject("Crosshair");
                crosshair.transform.SetParent(transform);
            }
        }

        private void Update()
        {
            HandleMarkingInput();
            UpdateSelection();
            UpdateCrosshair();
        }

        private void HandleMarkingInput()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleMarkingMode();
            }

            if (Input.GetKeyDown(KeyCode.Alpha1))
                selectedSeverity = DefectSeverity.Minor;
            if (Input.GetKeyDown(KeyCode.Alpha2))
                selectedSeverity = DefectSeverity.Moderate;
            if (Input.GetKeyDown(KeyCode.Alpha3))
                selectedSeverity = DefectSeverity.Severe;
            if (Input.GetKeyDown(KeyCode.Alpha4))
                selectedSeverity = DefectSeverity.Critical;

            if (isMarkingMode)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
                {
                    MarkSelectedDefect();
                }

                if (Input.GetKeyDown(KeyCode.X))
                {
                    RemoveLastMark();
                }
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                AutoScan();
            }
        }

        private void UpdateSelection()
        {
            if (defectGenerator == null || cameraController == null) return;

            Vector3 camPos = cameraController.GetCameraPosition();
            Vector3 camForward = cameraController.GetCameraForward();

            List<DefectVisualizer> visibleDefects = defectGenerator.GetDefectsInView(
                camPos, camForward, markingFOV, markingRange);

            DefectVisualizer closest = null;
            float closestDist = float.MaxValue;

            foreach (var viz in visibleDefects)
            {
                if (viz.DefectData.isMarked) continue;

                Vector3 screenPos = Camera.main.WorldToViewportPoint(viz.transform.position);
                if (screenPos.x < 0 || screenPos.x > 1 || screenPos.y < 0 || screenPos.y > 1)
                    continue;

                float dist = Vector3.Distance(camPos, viz.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = viz;
                }
            }

            if (selectedDefect != closest)
            {
                if (selectedDefect != null)
                    selectedDefect.SetHighlight(false);

                selectedDefect = closest;

                if (selectedDefect != null)
                {
                    selectedDefect.SetHighlight(true);
                    PlaySound(selectSound);
                    OnDefectSelected?.Invoke(selectedDefect);
                }
            }
        }

        private void UpdateCrosshair()
        {
            if (crosshair == null || Camera.main == null) return;

            Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, markingRange))
            {
                crosshair.transform.position = hit.point;
                crosshair.transform.rotation = Quaternion.LookRotation(hit.normal);
            }
            else
            {
                crosshair.transform.position = ray.GetPoint(markingRange * 0.5f);
            }
        }

        public void MarkSelectedDefect()
        {
            if (selectedDefect == null || selectedDefect.DefectData.isMarked) return;

            DefectRecord record = selectedDefect.DefectData;
            record.isMarked = true;
            record.markedSeverity = selectedSeverity;
            record.markedTimestamp = Time.time;
            record.isCorrectlyIdentified = EvaluateMarking(record);

            selectedDefect.SetMarked(true, selectedSeverity);
            markedDefects.Add(record);

            PlaySound(markSound);
            OnDefectMarked?.Invoke(record);

            selectedDefect = null;
        }

        private bool EvaluateMarking(DefectRecord record)
        {
            int severityDiff = Mathf.Abs((int)record.markedSeverity - (int)record.trueSeverity);
            return severityDiff <= 1;
        }

        public void MarkDefectAtPosition(Vector3 position, DefectType type, DefectSeverity severity)
        {
            if (defectGenerator == null) return;

            DefectVisualizer nearest = defectGenerator.GetNearestDefect(position, markingRange);
            if (nearest != null && !nearest.DefectData.isMarked)
            {
                nearest.DefectData.isMarked = true;
                nearest.DefectData.markedSeverity = severity;
                nearest.DefectData.markedTimestamp = Time.time;
                nearest.DefectData.isCorrectlyIdentified = EvaluateMarking(nearest.DefectData);

                nearest.SetMarked(true, severity);
                markedDefects.Add(nearest.DefectData);

                PlaySound(markSound);
                OnDefectMarked?.Invoke(nearest.DefectData);
            }
        }

        public void RemoveLastMark()
        {
            if (markedDefects.Count == 0) return;

            DefectRecord lastRecord = markedDefects[markedDefects.Count - 1];

            foreach (var viz in defectGenerator.Visualizers)
            {
                if (viz.DefectData.id == lastRecord.id)
                {
                    viz.SetMarked(false, DefectSeverity.None);
                    viz.DefectData.isMarked = false;
                    viz.DefectData.markedSeverity = DefectSeverity.None;
                    viz.DefectData.isCorrectlyIdentified = false;

                    Transform marker = viz.transform.Find("Marker");
                    if (marker != null) Destroy(marker.gameObject);

                    break;
                }
            }

            markedDefects.RemoveAt(markedDefects.Count - 1);
            PlaySound(errorSound);
        }

        public void ToggleMarkingMode()
        {
            isMarkingMode = !isMarkingMode;
            OnMarkingModeChanged?.Invoke();
        }

        public void SetMarkingMode(bool enabled)
        {
            isMarkingMode = enabled;
            OnMarkingModeChanged?.Invoke();
        }

        public void AutoScan()
        {
            if (defectGenerator == null || cameraController == null) return;

            Vector3 pos = cameraController.GetCameraPosition();
            List<DefectVisualizer> nearby = defectGenerator.GetDefectsInRange(pos, markingRange);

            foreach (var viz in nearby)
            {
                if (!viz.DefectData.isMarked)
                {
                    viz.SetHighlight(true);
                }
            }
        }

        public Color GetSeverityColor(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return minorColor;
                case DefectSeverity.Moderate: return moderateColor;
                case DefectSeverity.Severe: return severeColor;
                case DefectSeverity.Critical: return criticalColor;
                default: return Color.white;
            }
        }

        public string GetSeverityName(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return "轻微";
                case DefectSeverity.Moderate: return "中等";
                case DefectSeverity.Severe: return "严重";
                case DefectSeverity.Critical: return "紧急";
                default: return "未定";
            }
        }

        public string GetDefectTypeName(DefectType type)
        {
            switch (type)
            {
                case DefectType.Crack: return "裂缝";
                case DefectType.WaterLeakage: return "渗水";
                case DefectType.Spalling: return "剥落";
                case DefectType.Corrosion: return "腐蚀";
                case DefectType.Deformation: return "变形";
                case DefectType.JointDamage: return "接缝损坏";
                default: return "未知";
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
                audioSource.PlayOneShot(clip);
        }

        public void ClearAllMarks()
        {
            foreach (var viz in defectGenerator.Visualizers)
            {
                if (viz.DefectData.isMarked)
                {
                    viz.SetMarked(false, DefectSeverity.None);
                    viz.DefectData.isMarked = false;
                    viz.DefectData.markedSeverity = DefectSeverity.None;
                    viz.DefectData.isCorrectlyIdentified = false;
                }
            }
            markedDefects.Clear();
        }

        private void OnDrawGizmos()
        {
            if (!isMarkingMode || cameraController == null) return;

            Vector3 pos = cameraController.GetCameraPosition();
            Vector3 forward = cameraController.GetCameraForward();

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(pos, markingRange);

            Quaternion leftRot = Quaternion.Euler(0, -markingFOV * 0.5f, 0);
            Quaternion rightRot = Quaternion.Euler(0, markingFOV * 0.5f, 0);

            Gizmos.DrawRay(pos, forward * markingRange);
            Gizmos.DrawRay(pos, leftRot * forward * markingRange);
            Gizmos.DrawRay(pos, rightRot * forward * markingRange);
        }
    }
}
