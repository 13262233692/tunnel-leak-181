using UnityEngine;

namespace TunnelInspection
{
    public class DefectVisualizer : MonoBehaviour
    {
        [Header("Defect Type Materials")]
        public Material crackMaterial;
        public Material waterLeakageMaterial;
        public Material spallingMaterial;
        public Material corrosionMaterial;
        public Material deformationMaterial;
        public Material jointDamageMaterial;

        [Header("Particle Effects")]
        public GameObject waterDripParticlePrefab;
        public GameObject dustFallParticlePrefab;

        [Header("Highlight")]
        public Material highlightMaterial;
        public Material markedMaterial;

        private DefectRecord defectData;
        private GameObject visualObject;
        private ParticleSystem activeParticle;
        private bool isHighlighted;
        private bool isMarked;

        public DefectRecord DefectData => defectData;
        public bool IsHighlighted => isHighlighted;
        public bool IsMarked => isMarked;

        public void Initialize(DefectRecord data, TunnelGenerator tunnel, TrackSystem track)
        {
            defectData = data;

            Vector3 position = track.GetPositionAtDistance(data.distanceAlongTrack);
            Quaternion rotation = track.GetRotationAtDistance(data.distanceAlongTrack);

            Vector3 surfaceOffset = rotation * new Vector3(
                Mathf.Cos(data.angleOnSurface) * GameConstants.TUNNEL_RADIUS * 0.95f,
                Mathf.Sin(data.angleOnSurface) * GameConstants.TUNNEL_RADIUS * 0.95f,
                0f
            );

            Vector3 worldPos = position + surfaceOffset;
            transform.position = worldPos;
            transform.rotation = Quaternion.LookRotation(-surfaceOffset.normalized, rotation * Vector3.up);

            CreateVisual(data);
        }

        private void CreateVisual(DefectRecord data)
        {
            switch (data.defectType)
            {
                case DefectType.Crack:
                    visualObject = CreateCrackVisual(data);
                    break;
                case DefectType.WaterLeakage:
                    visualObject = CreateWaterLeakageVisual(data);
                    break;
                case DefectType.Spalling:
                    visualObject = CreateSpallingVisual(data);
                    break;
                case DefectType.Corrosion:
                    visualObject = CreateCorrosionVisual(data);
                    break;
                case DefectType.Deformation:
                    visualObject = CreateDeformationVisual(data);
                    break;
                case DefectType.JointDamage:
                    visualObject = CreateJointDamageVisual(data);
                    break;
            }

            if (visualObject != null)
            {
                visualObject.transform.SetParent(transform);
            }
        }

        private GameObject CreateCrackVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("Crack");
            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();

            Mesh mesh = new Mesh();
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uvs = new List<Vector2>();

            float width = 0.02f * (int)data.trueSeverity;
            float length = data.size * 0.5f;
            int segments = 8;

            Vector3 currentPos = Vector3.zero;
            Vector3 direction = Vector3.up;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float xOffset = Mathf.PerlinNoise(t * 3f, data.position.x * 0.1f) * 0.1f - 0.05f;
                currentPos = new Vector3(xOffset, t * length - length * 0.5f, 0f);

                Vector3 perpDir = new Vector3(-direction.y, direction.x, 0f);
                vertices.Add(currentPos + perpDir * width * 0.5f);
                vertices.Add(currentPos - perpDir * width * 0.5f);
                uvs.Add(new Vector2(0, t));
                uvs.Add(new Vector2(1, t));

                if (i < segments)
                {
                    int idx = i * 2;
                    triangles.Add(idx);
                    triangles.Add(idx + 2);
                    triangles.Add(idx + 1);
                    triangles.Add(idx + 1);
                    triangles.Add(idx + 2);
                    triangles.Add(idx + 3);
                }
            }

            if (data.trueSeverity >= DefectSeverity.Severe)
            {
                for (int b = 0; b < 3; b++)
                {
                    float branchT = Random.Range(0.2f, 0.8f);
                    int branchStart = Mathf.RoundToInt(branchT * segments) * 2;
                    if (branchStart < vertices.Count)
                    {
                        Vector3 branchOrigin = (vertices[branchStart] + vertices[branchStart + 1]) * 0.5f;
                        float branchAngle = Random.Range(-45f, 45f);
                        Quaternion branchRot = Quaternion.Euler(0, 0, branchAngle);

                        for (int j = 0; j <= 3; j++)
                        {
                            float bt = j / 3f;
                            Vector3 branchPos = branchOrigin + branchRot * Vector3.up * bt * length * 0.3f;
                            vertices.Add(branchPos + Vector3.right * width * 0.3f);
                            vertices.Add(branchPos - Vector3.right * width * 0.3f);
                        }
                    }
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mf.mesh = mesh;

            mr.material = crackMaterial != null ? crackMaterial : CreateCrackMaterial(data.trueSeverity);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return obj;
        }

        private GameObject CreateWaterLeakageVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("WaterLeakage");
            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();

            float size = data.size * 0.3f * (int)data.trueSeverity;

            Mesh mesh = new Mesh();
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uvs = new List<Vector2>();

            int rings = 5;
            int radialPts = 12;

            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float ringRadius = Mathf.Sin(t * Mathf.PI) * size * 0.5f;
                float yOffset = -t * size;

                for (int pt = 0; pt <= radialPts; pt++)
                {
                    float angle = pt / (float)radialPts * Mathf.PI * 2f;
                    vertices.Add(new Vector3(
                        Mathf.Cos(angle) * ringRadius,
                        yOffset,
                        Mathf.Sin(angle) * ringRadius * 0.1f
                    ));
                    uvs.Add(new Vector2(pt / (float)radialPts, t));
                }
            }

            for (int ring = 0; ring < rings; ring++)
            {
                for (int pt = 0; pt < radialPts; pt++)
                {
                    int current = ring * (radialPts + 1) + pt;
                    int next = current + 1;
                    int below = current + radialPts + 1;
                    int belowNext = below + 1;

                    triangles.Add(current);
                    triangles.Add(below);
                    triangles.Add(next);
                    triangles.Add(next);
                    triangles.Add(below);
                    triangles.Add(belowNext);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mf.mesh = mesh;

            mr.material = waterLeakageMaterial != null ? waterLeakageMaterial : CreateWaterMaterial();

            if (waterDripParticlePrefab != null)
            {
                GameObject particles = Instantiate(waterDripParticlePrefab, transform.position, Quaternion.identity, obj.transform);
                activeParticle = particles.GetComponent<ParticleSystem>();
            }
            else
            {
                GameObject dripObj = new GameObject("WaterDrip");
                dripObj.transform.SetParent(obj.transform);
                dripObj.transform.localPosition = new Vector3(0, -size * 0.5f, 0);
                activeParticle = dripObj.AddComponent<ParticleSystem>();

                var main = activeParticle.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
                main.startColor = new Color(0.6f, 0.8f, 1f, 0.7f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = 1f;

                var emission = activeParticle.emission;
                emission.rateOverTime = new ParticleSystem.MinMaxCurve(2f, 8f);

                var shape = activeParticle.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 15f;
                shape.radius = 0.02f;
            }

            return obj;
        }

        private GameObject CreateSpallingVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("Spalling");
            float size = data.size * 0.2f * (int)data.trueSeverity;

            GameObject depression = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            depression.transform.SetParent(obj.transform);
            depression.transform.localPosition = Vector3.zero;
            depression.transform.localRotation = Quaternion.Euler(90, 0, 0);
            depression.transform.localScale = new Vector3(size, 0.05f * (int)data.trueSeverity, size);

            MeshRenderer mr = depression.GetComponent<MeshRenderer>();
            mr.material = spallingMaterial != null ? spallingMaterial : CreateSpallingMaterial();

            for (int i = 0; i < 5; i++)
            {
                GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
                debris.transform.SetParent(obj.transform);
                debris.transform.localPosition = new Vector3(
                    Random.Range(-size, size),
                    Random.Range(-0.1f, 0.1f),
                    Random.Range(0.05f, 0.2f)
                );
                debris.transform.localRotation = Random.rotation;
                debris.transform.localScale = Vector3.one * Random.Range(0.02f, 0.06f);
                debris.GetComponent<MeshRenderer>().material = mr.material;
            }

            return obj;
        }

        private GameObject CreateCorrosionVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("Corrosion");
            float size = data.size * 0.3f * (int)data.trueSeverity;

            GameObject stain = GameObject.CreatePrimitive(PrimitiveType.Quad);
            stain.transform.SetParent(obj.transform);
            stain.transform.localPosition = Vector3.forward * 0.01f;
            stain.transform.localRotation = Quaternion.identity;
            stain.transform.localScale = new Vector3(size, size * 0.6f, 1f);

            MeshRenderer mr = stain.GetComponent<MeshRenderer>();
            mr.material = corrosionMaterial != null ? corrosionMaterial : CreateCorrosionMaterial(data.trueSeverity);

            return obj;
        }

        private GameObject CreateDeformationVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("Deformation");
            float size = data.size * 0.3f * (int)data.trueSeverity;

            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();

            Mesh mesh = new Mesh();
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uvs = new List<Vector2>();

            int gridSize = 8;
            for (int y = 0; y <= gridSize; y++)
            {
                for (int x = 0; x <= gridSize; x++)
                {
                    float u = x / (float)gridSize;
                    float v = y / (float)gridSize;

                    float bulge = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.15f * (int)data.trueSeverity;
                    vertices.Add(new Vector3(
                        (u - 0.5f) * size,
                        (v - 0.5f) * size * 0.6f,
                        bulge
                    ));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int y = 0; y < gridSize; y++)
            {
                for (int x = 0; x < gridSize; x++)
                {
                    int idx = y * (gridSize + 1) + x;
                    triangles.Add(idx);
                    triangles.Add(idx + gridSize + 1);
                    triangles.Add(idx + 1);
                    triangles.Add(idx + 1);
                    triangles.Add(idx + gridSize + 1);
                    triangles.Add(idx + gridSize + 2);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mf.mesh = mesh;

            mr.material = new Material(Shader.Find("Standard"))
            {
                color = new Color(0.4f, 0.4f, 0.38f)
            };

            return obj;
        }

        private GameObject CreateJointDamageVisual(DefectRecord data)
        {
            GameObject obj = new GameObject("JointDamage");
            float size = data.size * 0.2f * (int)data.trueSeverity;

            for (int i = 0; i < 3; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.transform.SetParent(obj.transform);
                piece.transform.localPosition = new Vector3(
                    Random.Range(-size * 0.5f, size * 0.5f),
                    Random.Range(-size * 0.3f, size * 0.3f),
                    Random.Range(0.02f, 0.1f)
                );
                piece.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));
                piece.transform.localScale = new Vector3(
                    Random.Range(size * 0.3f, size * 0.8f),
                    Random.Range(0.05f, 0.15f),
                    0.1f
                );

                MeshRenderer mr = piece.GetComponent<MeshRenderer>();
                mr.material = jointDamageMaterial != null ? jointDamageMaterial : CreateJointDamageMaterial();
            }

            return obj;
        }

        private Material CreateCrackMaterial(DefectSeverity severity)
        {
            Material mat = new Material(Shader.Find("Standard"));
            float intensity = (int)severity / 4f;
            mat.color = new Color(0.1f, 0.05f, 0f, 1f);
            mat.SetFloat("_Glossiness", 0f);
            return mat;
        }

        private Material CreateWaterMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.3f, 0.5f, 0.7f, 0.8f);
            mat.SetFloat("_Glossiness", 0.8f);
            mat.SetFloat("_Metallic", 0.1f);
            return mat;
        }

        private Material CreateSpallingMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.55f, 0.5f, 0.45f);
            mat.SetFloat("_Glossiness", 0f);
            return mat;
        }

        private Material CreateCorrosionMaterial(DefectSeverity severity)
        {
            Material mat = new Material(Shader.Find("Standard"));
            float intensity = (int)severity / 4f;
            mat.color = new Color(0.6f - intensity * 0.2f, 0.4f - intensity * 0.2f, 0.1f);
            mat.SetFloat("_Glossiness", 0.3f);
            mat.SetFloat("_Metallic", 0.2f);
            return mat;
        }

        private Material CreateJointDamageMaterial()
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.5f, 0.45f, 0.4f);
            mat.SetFloat("_Glossiness", 0.1f);
            return mat;
        }

        public void SetHighlight(bool highlighted)
        {
            isHighlighted = highlighted;
            if (visualObject == null) return;

            MeshRenderer mr = visualObject.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                if (highlighted && !isMarked)
                {
                    if (highlightMaterial != null)
                        mr.material = highlightMaterial;
                }
                else if (!isMarked)
                {
                    RestoreOriginalMaterial(mr);
                }
            }
        }

        public void SetMarked(bool marked, DefectSeverity markedSeverity)
        {
            isMarked = marked;
            if (defectData != null)
            {
                defectData.isMarked = marked;
                defectData.markedSeverity = markedSeverity;
            }

            if (visualObject == null) return;

            MeshRenderer mr = visualObject.GetComponentInChildren<MeshRenderer>();
            if (mr != null && marked && markedMaterial != null)
            {
                mr.material = markedMaterial;
            }

            if (marked)
            {
                GameObject marker = new GameObject("Marker");
                marker.transform.SetParent(transform);
                marker.transform.localPosition = Vector3.forward * 0.05f;

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.transform.SetParent(marker.transform);
                ring.transform.localPosition = Vector3.zero;
                ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                ring.transform.localScale = new Vector3(0.3f, 0.01f, 0.3f);

                MeshRenderer ringMr = ring.GetComponent<MeshRenderer>();
                Color markColor = GetSeverityColor(markedSeverity);
                ringMr.material = new Material(Shader.Find("Standard"))
                {
                    color = markColor,
                    EnableInstancing = true
                };
            }
        }

        private Color GetSeverityColor(DefectSeverity severity)
        {
            switch (severity)
            {
                case DefectSeverity.Minor: return Color.green;
                case DefectSeverity.Moderate: return Color.yellow;
                case DefectSeverity.Severe: return new Color(1f, 0.5f, 0f);
                case DefectSeverity.Critical: return Color.red;
                default: return Color.white;
            }
        }

        private void RestoreOriginalMaterial(MeshRenderer mr)
        {
            if (defectData == null) return;

            switch (defectData.defectType)
            {
                case DefectType.Crack:
                    mr.material = crackMaterial != null ? crackMaterial : CreateCrackMaterial(defectData.trueSeverity);
                    break;
                case DefectType.WaterLeakage:
                    mr.material = waterLeakageMaterial != null ? waterLeakageMaterial : CreateWaterMaterial();
                    break;
                case DefectType.Spalling:
                    mr.material = spallingMaterial != null ? spallingMaterial : CreateSpallingMaterial();
                    break;
                case DefectType.Corrosion:
                    mr.material = corrosionMaterial != null ? corrosionMaterial : CreateCorrosionMaterial(defectData.trueSeverity);
                    break;
                default:
                    mr.material = new Material(Shader.Find("Standard")) { color = Color.gray };
                    break;
            }
        }

        private void Update()
        {
            if (activeParticle != null && activeParticle.isPlaying)
            {
                var emission = activeParticle.emission;
                float rate = (int)defectData.trueSeverity * 2f;
                emission.rateOverTime = new ParticleSystem.MinMaxCurve(rate, rate * 2f);
            }
        }
    }
}
