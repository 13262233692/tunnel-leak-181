using UnityEngine;
using System.Collections;

namespace TunnelInspection
{
    [RequireComponent(typeof(Rigidbody))]
    public class InspectionVehicle : MonoBehaviour
    {
        [Header("Movement")]
        public float maxSpeed = GameConstants.VEHICLE_MAX_SPEED;
        public float acceleration = GameConstants.VEHICLE_ACCELERATION;
        public float deceleration = GameConstants.VEHICLE_DECELERATION;
        public float stopSpeed = 0.1f;

        [Header("References")]
        public TrackSystem trackSystem;
        public DefectGenerator defectGenerator;
        public CameraController cameraController;

        [Header("Vehicle Visual")]
        public GameObject vehicleModelPrefab;
        public Transform cameraMountPoint;

        [Header("Audio")]
        public AudioClip engineSound;
        public AudioClip brakeSound;
        public float engineVolume = 0.3f;

        private float currentSpeed;
        private float currentDistance;
        private VehicleState vehicleState = VehicleState.Stopped;
        private Rigidbody rb;
        private AudioSource engineAudioSource;
        private AudioSource brakeAudioSource;
        private GameObject vehicleModel;
        private float targetSpeed;

        public float CurrentSpeed => currentSpeed;
        public float CurrentDistance => currentDistance;
        public VehicleState State => vehicleState;
        public float Progress => trackSystem != null ? currentDistance / trackSystem.TotalLength : 0f;

        public System.Action<float> OnDistanceChanged;
        public System.Action<VehicleState> OnStateChanged;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            CreateVehicleModel();
            SetupAudio();
        }

        private void CreateVehicleModel()
        {
            if (vehicleModelPrefab != null)
            {
                vehicleModel = Instantiate(vehicleModelPrefab, transform);
            }
            else
            {
                vehicleModel = new GameObject("VehicleModel");
                vehicleModel.transform.SetParent(transform);
                vehicleModel.transform.localPosition = Vector3.zero;

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(vehicleModel.transform);
                body.transform.localPosition = Vector3.zero;
                body.transform.localScale = new Vector3(1.0f, 0.4f, 1.5f);

                MeshRenderer bodyMr = body.GetComponent<MeshRenderer>();
                bodyMr.material = new Material(Shader.Find("Standard"))
                {
                    color = new Color(0.9f, 0.7f, 0.1f),
                    EnableInstancing = true
                };

                for (int i = 0; i < 4; i++)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.transform.SetParent(vehicleModel.transform);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);

                    float xOff = (i % 2 == 0) ? -0.55f : 0.55f;
                    float zOff = (i < 2) ? -0.5f : 0.5f;
                    wheel.transform.localPosition = new Vector3(xOff, -0.2f, zOff);
                    wheel.transform.localScale = new Vector3(0.15f, 0.05f, 0.15f);

                    MeshRenderer wheelMr = wheel.GetComponent<MeshRenderer>();
                    wheelMr.material = new Material(Shader.Find("Standard"))
                    {
                        color = Color.black,
                        EnableInstancing = true
                    };
                }

                GameObject cameraMount = new GameObject("CameraMount");
                cameraMount.transform.SetParent(vehicleModel.transform);
                cameraMount.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                cameraMountPoint = cameraMount.transform;

                GameObject lightObj = new GameObject("Headlight");
                lightObj.transform.SetParent(vehicleModel.transform);
                lightObj.transform.localPosition = new Vector3(0f, 0.3f, 0.8f);
                lightObj.transform.localRotation = Quaternion.identity;

                Light headlight = lightObj.AddComponent<Light>();
                headlight.type = LightType.Spot;
                headlight.range = 15f;
                headlight.spotAngle = 60f;
                headlight.intensity = 2f;
                headlight.color = Color.white;
                headlight.shadows = LightShadows.Soft;

                GameObject sensorDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sensorDome.transform.SetParent(vehicleModel.transform);
                sensorDome.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                sensorDome.transform.localScale = new Vector3(0.3f, 0.2f, 0.3f);

                MeshRenderer domeMr = sensorDome.GetComponent<MeshRenderer>();
                domeMr.material = new Material(Shader.Find("Standard"))
                {
                    color = new Color(0.2f, 0.2f, 0.8f),
                    EnableInstancing = true
                };
            }
        }

        private void SetupAudio()
        {
            GameObject audioObj = new GameObject("VehicleAudio");
            audioObj.transform.SetParent(transform);

            engineAudioSource = audioObj.AddComponent<AudioSource>();
            engineAudioSource.loop = true;
            engineAudioSource.volume = engineVolume;
            engineAudioSource.spatialBlend = 0.5f;

            if (engineSound != null)
            {
                engineAudioSource.clip = engineSound;
            }

            brakeAudioSource = audioObj.AddComponent<AudioSource>();
            brakeAudioSource.volume = 0.5f;
            brakeAudioSource.spatialBlend = 0.5f;
            if (brakeSound != null)
                brakeAudioSource.clip = brakeSound;
        }

        private void Update()
        {
            HandleInput();
            UpdateMovement();
            UpdatePosition();
            UpdateAudio();
        }

        private void HandleInput()
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                targetSpeed = maxSpeed;
            }
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                targetSpeed = -maxSpeed * 0.3f;
            }
            else
            {
                targetSpeed = 0f;
            }

            float speedMod = 1f;
            if (Input.GetKey(KeyCode.LeftShift))
                speedMod = 0.5f;
            if (Input.GetKey(KeyCode.LeftControl))
                speedMod = 2f;

            targetSpeed *= speedMod;

            if (Input.GetKeyDown(KeyCode.Space))
            {
                targetSpeed = 0f;
                currentSpeed = 0f;
                SetState(VehicleState.Stopped);
            }
        }

        private void UpdateMovement()
        {
            float speedDiff = targetSpeed - currentSpeed;

            if (Mathf.Abs(speedDiff) < 0.01f)
            {
                currentSpeed = targetSpeed;
            }
            else if (speedDiff > 0)
            {
                currentSpeed += acceleration * Time.deltaTime;
                currentSpeed = Mathf.Min(currentSpeed, targetSpeed);
            }
            else
            {
                currentSpeed -= deceleration * Time.deltaTime;
                currentSpeed = Mathf.Max(currentSpeed, targetSpeed);
            }

            if (Mathf.Abs(currentSpeed) < stopSpeed && targetSpeed == 0f)
            {
                currentSpeed = 0f;
                SetState(VehicleState.Stopped);
            }
            else if (currentSpeed > 0)
            {
                SetState(VehicleState.Moving);
            }
        }

        private void UpdatePosition()
        {
            if (trackSystem == null) return;

            currentDistance += currentSpeed * Time.deltaTime;
            currentDistance = Mathf.Clamp(currentDistance, 0f, trackSystem.TotalLength);

            Vector3 newPos = trackSystem.GetPositionAtDistance(currentDistance);
            Quaternion newRot = trackSystem.GetRotationAtDistance(currentDistance);

            float floorY = -GameConstants.TUNNEL_RADIUS * 0.7f + 0.3f;
            newPos.y = floorY;

            transform.position = newPos;
            transform.rotation = newRot;

            OnDistanceChanged?.Invoke(currentDistance);
        }

        private void UpdateAudio()
        {
            if (engineAudioSource == null) return;

            float speedRatio = Mathf.Abs(currentSpeed) / maxSpeed;

            if (Mathf.Abs(currentSpeed) > 0.1f)
            {
                if (!engineAudioSource.isPlaying)
                    engineAudioSource.Play();

                engineAudioSource.pitch = 0.5f + speedRatio * 1.0f;
                engineAudioSource.volume = engineVolume * (0.3f + speedRatio * 0.7f);
            }
            else
            {
                if (engineAudioSource.isPlaying)
                    engineAudioSource.Stop();
            }
        }

        private void SetState(VehicleState newState)
        {
            if (vehicleState == newState) return;

            VehicleState oldState = vehicleState;
            vehicleState = newState;
            OnStateChanged?.Invoke(newState);

            if (newState == VehicleState.Stopped && oldState == VehicleState.Moving)
            {
                if (brakeAudioSource != null && brakeSound != null)
                    brakeAudioSource.PlayOneShot(brakeSound);
            }
        }

        public void SetSpeed(float speed)
        {
            targetSpeed = Mathf.Clamp(speed, -maxSpeed * 0.3f, maxSpeed);
        }

        public void Stop()
        {
            targetSpeed = 0f;
            currentSpeed = 0f;
            SetState(VehicleState.Stopped);
        }

        public void ResetToStart()
        {
            currentDistance = 0f;
            currentSpeed = 0f;
            targetSpeed = 0f;
            SetState(VehicleState.Stopped);
            UpdatePosition();
        }

        public float GetDistanceToEnd()
        {
            if (trackSystem == null) return 0f;
            return trackSystem.TotalLength - currentDistance;
        }
    }
}
