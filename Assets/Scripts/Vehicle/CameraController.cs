using UnityEngine;

namespace TunnelInspection
{
    public class CameraController : MonoBehaviour
    {
        [Header("Camera Settings")]
        public float rotationSpeed = GameConstants.CAMERA_ROTATION_SPEED;
        public float verticalMinAngle = -30f;
        public float verticalMaxAngle = 60f;
        public float zoomSpeed = 3f;
        public float minZoomDist = 1f;
        public float maxZoomDist = 5f;

        [Header("Smoothing")]
        public float positionSmoothTime = 0.1f;
        public float rotationSmoothTime = 0.08f;

        [Header("References")]
        public InspectionVehicle vehicle;

        private float horizontalAngle;
        private float verticalAngle;
        private float currentZoom = 2f;
        private Vector3 positionVelocity;
        private float rotationVelocity;
        private Camera cam;
        private bool isFreeLook;

        public float HorizontalAngle => horizontalAngle;
        public float VerticalAngle => verticalAngle;
        public bool IsFreeLook => isFreeLook;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
                cam = GetComponentInChildren<Camera>();
        }

        private void Start()
        {
            if (vehicle != null)
            {
                Transform mount = vehicle.cameraMountPoint != null ? vehicle.cameraMountPoint : vehicle.transform;
                transform.position = mount.position + Vector3.up * 1.5f;
            }
        }

        private void Update()
        {
            HandleInput();
            UpdateCameraPosition();
        }

        private void HandleInput()
        {
            isFreeLook = Input.GetMouseButton(1) || Input.GetKey(KeyCode.Q);

            if (isFreeLook || Input.GetMouseButton(0))
            {
                float mouseX = Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
                float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed * Time.deltaTime;

                horizontalAngle += mouseX;
                verticalAngle -= mouseY;
                verticalAngle = Mathf.Clamp(verticalAngle, verticalMinAngle, verticalMaxAngle);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                currentZoom -= scroll * zoomSpeed;
                currentZoom = Mathf.Clamp(currentZoom, minZoomDist, maxZoomDist);
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetCamera();
            }
        }

        private void UpdateCameraPosition()
        {
            if (vehicle == null) return;

            Transform mount = vehicle.cameraMountPoint != null ? vehicle.cameraMountPoint : vehicle.transform;
            Vector3 basePos = mount.position;

            Quaternion vehicleRot = vehicle.transform.rotation;
            Quaternion orbitRotation = vehicleRot * Quaternion.Euler(verticalAngle, horizontalAngle, 0f);

            Vector3 offset = orbitRotation * new Vector3(0f, 0.5f, -currentZoom);
            Vector3 targetPos = basePos + offset;

            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref positionVelocity, positionSmoothTime);

            Vector3 lookTarget = basePos + vehicleRot * Vector3.forward * 2f;
            Quaternion targetRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - rotationSmoothTime);
        }

        public void ResetCamera()
        {
            horizontalAngle = 0f;
            verticalAngle = 15f;
            currentZoom = 2f;
        }

        public void SetCameraView(CameraViewMode mode)
        {
            switch (mode)
            {
                case CameraViewMode.FirstPerson:
                    currentZoom = 0.1f;
                    verticalAngle = 10f;
                    break;
                case CameraViewMode.ThirdPerson:
                    currentZoom = 2f;
                    verticalAngle = 15f;
                    break;
                case CameraViewMode.TopDown:
                    currentZoom = 4f;
                    verticalAngle = 70f;
                    break;
                case CameraViewMode.Side:
                    currentZoom = 3f;
                    horizontalAngle = 90f;
                    verticalAngle = 0f;
                    break;
            }
        }

        public Vector3 GetCameraForward()
        {
            return transform.forward;
        }

        public Vector3 GetCameraPosition()
        {
            return transform.position;
        }

        public Ray GetViewRay()
        {
            return new Ray(transform.position, transform.forward);
        }
    }

    public enum CameraViewMode
    {
        FirstPerson,
        ThirdPerson,
        TopDown,
        Side
    }
}
