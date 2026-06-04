using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    public class TrackSystem : MonoBehaviour
    {
        [Header("Track Config")]
        public float trackGauge = GameConstants.TRACK_WIDTH;
        public float trackLength = 200f;

        [Header("References")]
        public TunnelGenerator tunnelGenerator;

        private List<Vector3> trackPoints = new List<Vector3>();
        private float[] cumulativeDistances;

        public List<Vector3> TrackPoints => trackPoints;
        public float TotalLength => trackLength;

        private void Start()
        {
            GenerateTrackPoints();
        }

        private void GenerateTrackPoints()
        {
            trackPoints.Clear();
            float step = 0.5f;
            int pointCount = Mathf.CeilToInt(trackLength / step) + 1;

            for (int i = 0; i < pointCount; i++)
            {
                float distance = i * step;
                if (tunnelGenerator != null)
                    trackPoints.Add(tunnelGenerator.GetPositionAtDistance(distance));
                else
                    trackPoints.Add(transform.position + Vector3.forward * distance);
            }

            CalculateCumulativeDistances();
        }

        private void CalculateCumulativeDistances()
        {
            cumulativeDistances = new float[trackPoints.Count];
            cumulativeDistances[0] = 0f;

            for (int i = 1; i < trackPoints.Count; i++)
            {
                float segmentDist = Vector3.Distance(trackPoints[i], trackPoints[i - 1]);
                cumulativeDistances[i] = cumulativeDistances[i - 1] + segmentDist;
            }
        }

        public Vector3 GetPositionAtDistance(float distance)
        {
            if (trackPoints.Count == 0) return transform.position;

            distance = Mathf.Clamp(distance, 0f, cumulativeDistances[cumulativeDistances.Length - 1]);

            for (int i = 1; i < cumulativeDistances.Length; i++)
            {
                if (cumulativeDistances[i] >= distance)
                {
                    float segmentLength = cumulativeDistances[i] - cumulativeDistances[i - 1];
                    float t = segmentLength > 0 ? (distance - cumulativeDistances[i - 1]) / segmentLength : 0f;
                    return Vector3.Lerp(trackPoints[i - 1], trackPoints[i], t);
                }
            }

            return trackPoints[trackPoints.Count - 1];
        }

        public Quaternion GetRotationAtDistance(float distance)
        {
            if (trackPoints.Count < 2) return transform.rotation;

            distance = Mathf.Clamp(distance, 0.1f, cumulativeDistances[cumulativeDistances.Length - 1] - 0.1f);

            Vector3 posA = GetPositionAtDistance(distance - 0.1f);
            Vector3 posB = GetPositionAtDistance(distance + 0.1f);
            Vector3 direction = (posB - posA).normalized;

            if (direction == Vector3.zero) return transform.rotation;

            return Quaternion.LookRotation(direction, Vector3.up);
        }

        public float GetProgressAlongTrack(Vector3 position)
        {
            float closestDist = float.MaxValue;
            int closestIdx = 0;

            for (int i = 0; i < trackPoints.Count; i++)
            {
                float dist = Vector3.SqrMagnitude(position - trackPoints[i]);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestIdx = i;
                }
            }

            return cumulativeDistances[closestIdx];
        }

        public Vector3 GetTrackUpVector(float distance)
        {
            Quaternion rot = GetRotationAtDistance(distance);
            return rot * Vector3.up;
        }

        public Vector3 GetTrackRightVector(float distance)
        {
            Quaternion rot = GetRotationAtDistance(distance);
            return rot * Vector3.right;
        }

        private void OnDrawGizmos()
        {
            if (trackPoints == null || trackPoints.Count < 2) return;

            Gizmos.color = Color.green;
            for (int i = 1; i < trackPoints.Count; i++)
            {
                Gizmos.DrawLine(trackPoints[i - 1], trackPoints[i]);
            }
        }
    }
}
