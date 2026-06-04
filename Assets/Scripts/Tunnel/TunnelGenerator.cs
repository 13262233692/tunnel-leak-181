using UnityEngine;
using System.Collections.Generic;

namespace TunnelInspection
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TunnelGenerator : MonoBehaviour
    {
        [Header("Tunnel Parameters")]
        public float tunnelRadius = GameConstants.TUNNEL_RADIUS;
        public float segmentLength = GameConstants.TUNNEL_SEGMENT_LENGTH;
        public int totalSegments = 100;
        public int radialSegments = 24;
        public float wallThickness = 0.3f;

        [Header("Curve Parameters")]
        public float curveAngle = 0f;
        public float curveRadius = 500f;

        [Header("Materials")]
        public Material tunnelWallMaterial;
        public Material tunnelFloorMaterial;
        public Material tunnelRailMaterial;

        private List<TunnelSegmentData> segments = new List<TunnelSegmentData>();
        private List<GameObject> segmentObjects = new List<GameObject>();
        private float totalTunnelLength;

        public List<TunnelSegmentData> Segments => segments;
        public float TotalLength => totalTunnelLength;

        private void Start()
        {
            GenerateTunnel();
        }

        public void GenerateTunnel()
        {
            ClearExisting();
            totalTunnelLength = totalSegments * segmentLength;

            for (int i = 0; i < totalSegments; i++)
            {
                TunnelSegmentData data = CreateSegmentData(i);
                segments.Add(data);
                GameObject segmentObj = CreateSegmentMesh(data);
                segmentObjects.Add(segmentObj);
            }

            GenerateFloor();
            GenerateRails();
            GenerateLighting();
            GenerateSafetyEquipment();
        }

        private TunnelSegmentData CreateSegmentData(int index)
        {
            float distance = index * segmentLength;
            Vector3 startPos = GetPositionAtDistance(distance);
            Vector3 endPos = GetPositionAtDistance(distance + segmentLength);
            Quaternion startRot = GetRotationAtDistance(distance);
            Quaternion endRot = GetRotationAtDistance(distance + segmentLength);

            TunnelSegmentType type = TunnelSegmentType.Straight;
            if (curveAngle > 0 && distance > totalTunnelLength * 0.3f && distance < totalTunnelLength * 0.7f)
                type = TunnelSegmentType.Curve;

            return new TunnelSegmentData
            {
                segmentIndex = index,
                startPosition = startPos,
                endPosition = endPos,
                startRotation = startRot,
                endRotation = endRot,
                segmentType = type,
                isInspected = false
            };
        }

        private Vector3 GetPositionAtDistance(float distance)
        {
            if (curveAngle <= 0)
                return transform.position + Vector3.forward * distance;

            float straightLength = totalTunnelLength * 0.3f;
            float curveLength = totalTunnelLength * 0.4f;

            if (distance <= straightLength)
                return transform.position + Vector3.forward * distance;

            if (distance <= straightLength + curveLength)
            {
                float curveProgress = (distance - straightLength) / curveLength;
                float angle = curveProgress * curveAngle * Mathf.Deg2Rad;
                Vector3 curveStart = transform.position + Vector3.forward * straightLength;
                float x = curveRadius * Mathf.Sin(angle);
                float z = curveRadius * (1f - Mathf.Cos(angle));
                return curveStart + new Vector3(x, 0, z);
            }

            float remaining = distance - straightLength - curveLength;
            Quaternion endCurveRot = Quaternion.Euler(0, curveAngle, 0);
            Vector3 curveEnd = GetPositionAtDistance(straightLength + curveLength);
            return curveEnd + endCurveRot * Vector3.forward * remaining;
        }

        private Quaternion GetRotationAtDistance(float distance)
        {
            if (curveAngle <= 0)
                return transform.rotation;

            float straightLength = totalTunnelLength * 0.3f;
            float curveLength = totalTunnelLength * 0.4f;

            if (distance <= straightLength)
                return transform.rotation;

            if (distance <= straightLength + curveLength)
            {
                float curveProgress = (distance - straightLength) / curveLength;
                float angle = curveProgress * curveAngle;
                return transform.rotation * Quaternion.Euler(0, angle, 0);
            }

            return transform.rotation * Quaternion.Euler(0, curveAngle, 0);
        }

        private GameObject CreateSegmentMesh(TunnelSegmentData data)
        {
            GameObject obj = new GameObject($"TunnelSegment_{data.segmentIndex}");
            obj.transform.SetParent(transform);

            MeshFilter meshFilter = obj.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
            MeshCollider meshCollider = obj.AddComponent<MeshCollider>();

            Mesh mesh = GenerateCylinderSegment(data);
            meshFilter.mesh = mesh;
            meshCollider.sharedMesh = mesh;

            if (tunnelWallMaterial != null)
                meshRenderer.material = tunnelWallMaterial;
            else
                meshRenderer.material = CreateDefaultTunnelMaterial();

            return obj;
        }

        private Mesh GenerateCylinderSegment(TunnelSegmentData data)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();

            for (int ring = 0; ring <= 1; ring++)
            {
                float t = ring;
                Vector3 center = Vector3.Lerp(data.startPosition, data.endPosition, t);
                Quaternion rotation = Quaternion.Slerp(data.startRotation, data.endRotation, t);

                for (int seg = 0; seg <= radialSegments; seg++)
                {
                    float angle = (seg / (float)radialSegments) * Mathf.PI * 2f;
                    float bottomCutoff = Mathf.PI * 0.15f;

                    if (angle < bottomCutoff || angle > Mathf.PI * 2f - bottomCutoff)
                        continue;

                    Vector3 localPos = new Vector3(
                        Mathf.Cos(angle) * tunnelRadius,
                        Mathf.Sin(angle) * tunnelRadius,
                        0f
                    );

                    Vector3 worldPos = center + rotation * localPos;
                    vertices.Add(worldPos);
                    normals.Add((rotation * localPos).normalized);
                    uvs.Add(new Vector2(seg / (float)radialSegments, ring));
                }
            }

            int vertsPerRing = vertices.Count / 2;
            for (int i = 0; i < vertsPerRing - 1; i++)
            {
                int current = i;
                int next = i + 1;
                int currentNextRing = i + vertsPerRing;
                int nextNextRing = i + 1 + vertsPerRing;

                triangles.Add(current);
                triangles.Add(currentNextRing);
                triangles.Add(next);

                triangles.Add(next);
                triangles.Add(currentNextRing);
                triangles.Add(nextNextRing);
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void GenerateFloor()
        {
            GameObject floor = new GameObject("TunnelFloor");
            floor.transform.SetParent(transform);

            List<Vector3> floorVerts = new List<Vector3>();
            List<int> floorTris = new List<int>();
            List<Vector2> floorUvs = new List<Vector2>();

            float floorY = -tunnelRadius * 0.7f;
            float floorWidth = tunnelRadius * 1.6f;

            for (int i = 0; i <= totalSegments; i++)
            {
                float distance = i * segmentLength;
                Vector3 pos = GetPositionAtDistance(distance);
                Quaternion rot = GetRotationAtDistance(distance);

                Vector3 left = pos + rot * Vector3.left * floorWidth * 0.5f;
                Vector3 right = pos + rot * Vector3.right * floorWidth * 0.5f;
                left.y = floorY;
                right.y = floorY;

                floorVerts.Add(left);
                floorVerts.Add(right);
                floorUvs.Add(new Vector2(0, i / (float)totalSegments));
                floorUvs.Add(new Vector2(1, i / (float)totalSegments));

                if (i < totalSegments)
                {
                    int idx = i * 2;
                    floorTris.Add(idx);
                    floorTris.Add(idx + 2);
                    floorTris.Add(idx + 1);

                    floorTris.Add(idx + 1);
                    floorTris.Add(idx + 2);
                    floorTris.Add(idx + 3);
                }
            }

            MeshFilter mf = floor.AddComponent<MeshFilter>();
            MeshRenderer mr = floor.AddComponent<MeshRenderer>();
            MeshCollider mc = floor.AddComponent<MeshCollider>();

            Mesh mesh = new Mesh();
            mesh.SetVertices(floorVerts);
            mesh.SetTriangles(floorTris, 0);
            mesh.SetUVs(0, floorUvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            mf.mesh = mesh;
            mc.sharedMesh = mesh;

            if (tunnelFloorMaterial != null)
                mr.material = tunnelFloorMaterial;
            else
                mr.material = CreateDefaultFloorMaterial();
        }

        private void GenerateRails()
        {
            float floorY = -tunnelRadius * 0.7f;
            float railOffset = GameConstants.TRACK_WIDTH * 0.5f;

            for (int rail = 0; rail < 2; rail++)
            {
                GameObject railObj = new GameObject($"Rail_{rail}");
                railObj.transform.SetParent(transform);

                List<Vector3> railVerts = new List<Vector3>();
                List<int> railTris = new List<int>();
                List<Vector2> railUvs = new List<Vector2>();

                float xOffset = rail == 0 ? -railOffset : railOffset;
                float railWidth = 0.07f;
                float railHeight = 0.15f;

                for (int i = 0; i <= totalSegments; i++)
                {
                    float distance = i * segmentLength;
                    Vector3 pos = GetPositionAtDistance(distance);
                    Quaternion rot = GetRotationAtDistance(distance);

                    Vector3 center = pos + rot * Vector3.right * xOffset;
                    center.y = floorY + railHeight;

                    Vector3 left = center + rot * Vector3.left * railWidth * 0.5f;
                    Vector3 right = center + rot * Vector3.right * railWidth * 0.5f;

                    railVerts.Add(left);
                    railVerts.Add(right);
                    railUvs.Add(new Vector2(0, i / (float)totalSegments));
                    railUvs.Add(new Vector2(1, i / (float)totalSegments));

                    if (i < totalSegments)
                    {
                        int idx = i * 2;
                        railTris.Add(idx);
                        railTris.Add(idx + 2);
                        railTris.Add(idx + 1);
                        railTris.Add(idx + 1);
                        railTris.Add(idx + 2);
                        railTris.Add(idx + 3);
                    }
                }

                MeshFilter mf = railObj.AddComponent<MeshFilter>();
                MeshRenderer mr = railObj.AddComponent<MeshRenderer>();

                Mesh mesh = new Mesh();
                mesh.SetVertices(railVerts);
                mesh.SetTriangles(railTris, 0);
                mesh.SetUVs(0, railUvs);
                mesh.RecalculateNormals();
                mf.mesh = mesh;

                if (tunnelRailMaterial != null)
                    mr.material = tunnelRailMaterial;
                else
                    mr.material = CreateDefaultRailMaterial();
            }

            GenerateSleepers(floorY);
        }

        private void GenerateSleepers(float floorY)
        {
            float railOffset = GameConstants.TRACK_WIDTH * 0.5f;

            for (int i = 0; i < totalSegments * 2; i++)
            {
                float distance = i * segmentLength * 0.5f;
                Vector3 pos = GetPositionAtDistance(distance);
                Quaternion rot = GetRotationAtDistance(distance);

                GameObject sleeper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sleeper.name = $"Sleeper_{i}";
                sleeper.transform.SetParent(transform);
                sleeper.transform.position = new Vector3(pos.x, floorY + 0.05f, pos.z);
                sleeper.transform.rotation = rot;
                sleeper.transform.localScale = new Vector3(GameConstants.TRACK_WIDTH + 0.4f, 0.1f, 0.15f);

                MeshRenderer mr = sleeper.GetComponent<MeshRenderer>();
                mr.material = new Material(Shader.Find("Standard")) { color = new Color(0.4f, 0.3f, 0.2f) };
            }
        }

        private void GenerateLighting()
        {
            for (int i = 0; i < totalSegments; i += 4)
            {
                float distance = i * segmentLength;
                Vector3 pos = GetPositionAtDistance(distance);
                Quaternion rot = GetRotationAtDistance(distance);

                Vector3 lightPos = pos + rot * Vector3.up * (tunnelRadius * 0.9f);

                GameObject lightObj = new GameObject($"TunnelLight_{i}");
                lightObj.transform.SetParent(transform);
                lightObj.transform.position = lightPos;
                lightObj.transform.rotation = rot * Quaternion.Euler(90, 0, 0);

                Light light = lightObj.AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 12f;
                light.spotAngle = 80f;
                light.intensity = 1.5f;
                light.color = new Color(1f, 0.95f, 0.8f);
                light.shadows = LightShadows.Soft;

                GameObject fixture = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                fixture.name = $"LightFixture_{i}";
                fixture.transform.SetParent(lightObj.transform);
                fixture.transform.localPosition = Vector3.zero;
                fixture.transform.localRotation = Quaternion.identity;
                fixture.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);

                MeshRenderer fixtureMr = fixture.GetComponent<MeshRenderer>();
                fixtureMr.material = new Material(Shader.Find("Standard"))
                {
                    color = Color.white,
                    EnableInstancing = true
                };
            }
        }

        private void GenerateSafetyEquipment()
        {
            for (int i = 10; i < totalSegments; i += 20)
            {
                float distance = i * segmentLength;
                Vector3 pos = GetPositionAtDistance(distance);
                Quaternion rot = GetRotationAtDistance(distance);

                Vector3 wallPos = pos + rot * Vector3.right * (tunnelRadius * 0.85f);
                wallPos.y = -tunnelRadius * 0.1f;

                GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Plane);
                sign.name = $"SafetySign_{i}";
                sign.transform.SetParent(transform);
                sign.transform.position = wallPos;
                sign.transform.rotation = rot * Quaternion.Euler(0, -90, 0);
                sign.transform.localScale = new Vector3(0.5f, 1f, 0.5f);

                MeshRenderer signMr = sign.GetComponent<MeshRenderer>();
                signMr.material = new Material(Shader.Find("Standard"))
                {
                    color = new Color(0.2f, 0.6f, 1f)
                };
            }

            for (int i = 5; i < totalSegments; i += 15)
            {
                float distance = i * segmentLength;
                Vector3 pos = GetPositionAtDistance(distance);
                Quaternion rot = GetRotationAtDistance(distance);

                Vector3 pipePos = pos + rot * Vector3.left * (tunnelRadius * 0.88f);
                pipePos.y = -tunnelRadius * 0.3f;

                GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipe.name = $"Pipe_{i}";
                pipe.transform.SetParent(transform);
                pipe.transform.position = pipePos;
                pipe.transform.rotation = rot;
                pipe.transform.localScale = new Vector3(0.1f, segmentLength * 0.5f, 0.1f);

                MeshRenderer pipeMr = pipe.GetComponent<MeshRenderer>();
                pipeMr.material = new Material(Shader.Find("Standard"))
                {
                    color = new Color(0.3f, 0.3f, 0.35f)
                };
            }
        }

        public Vector3 GetPositionAtDistance(float distance)
        {
            if (curveAngle <= 0)
                return transform.position + Vector3.forward * distance;

            float straightLength = totalTunnelLength * 0.3f;
            float curveLength = totalTunnelLength * 0.4f;

            if (distance <= straightLength)
                return transform.position + Vector3.forward * distance;

            if (distance <= straightLength + curveLength)
            {
                float curveProgress = (distance - straightLength) / curveLength;
                float angle = curveProgress * curveAngle * Mathf.Deg2Rad;
                Vector3 curveStart = transform.position + Vector3.forward * straightLength;
                float x = curveRadius * Mathf.Sin(angle);
                float z = curveRadius * (1f - Mathf.Cos(angle));
                return curveStart + new Vector3(x, 0, z);
            }

            float remaining = distance - straightLength - curveLength;
            Quaternion endCurveRot = Quaternion.Euler(0, curveAngle, 0);
            Vector3 curveEnd = GetCurveEndPosition(straightLength, curveLength);
            return curveEnd + endCurveRot * Vector3.forward * remaining;
        }

        private Vector3 GetCurveEndPosition(float straightLength, float curveLength)
        {
            float angle = curveAngle * Mathf.Deg2Rad;
            Vector3 curveStart = transform.position + Vector3.forward * straightLength;
            float x = curveRadius * Mathf.Sin(angle);
            float z = curveRadius * (1f - Mathf.Cos(angle));
            return curveStart + new Vector3(x, 0, z);
        }

        public Quaternion GetRotationAtDistance(float distance)
        {
            if (curveAngle <= 0)
                return transform.rotation;

            float straightLength = totalTunnelLength * 0.3f;
            float curveLength = totalTunnelLength * 0.4f;

            if (distance <= straightLength)
                return transform.rotation;

            if (distance <= straightLength + curveLength)
            {
                float curveProgress = (distance - straightLength) / curveLength;
                float angle = curveProgress * curveAngle;
                return transform.rotation * Quaternion.Euler(0, angle, 0);
            }

            return transform.rotation * Quaternion.Euler(0, curveAngle, 0);
        }

        private Material CreateDefaultTunnelMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.45f, 0.45f, 0.42f);
            mat.SetFloat("_Glossiness", 0.1f);
            mat.SetFloat("_Metallic", 0.0f);
            return mat;
        }

        private Material CreateDefaultFloorMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.3f, 0.3f, 0.28f);
            mat.SetFloat("_Glossiness", 0.05f);
            return mat;
        }

        private Material CreateDefaultRailMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.5f, 0.5f, 0.52f);
            mat.SetFloat("_Glossiness", 0.6f);
            mat.SetFloat("_Metallic", 0.8f);
            return mat;
        }

        private void ClearExisting()
        {
            foreach (var obj in segmentObjects)
            {
                if (obj != null) Destroy(obj);
            }
            segmentObjects.Clear();
            segments.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        public TunnelSegmentData GetSegmentAtDistance(float distance)
        {
            int index = Mathf.FloorToInt(distance / segmentLength);
            if (index < 0 || index >= segments.Count) return null;
            return segments[index];
        }
    }
}
