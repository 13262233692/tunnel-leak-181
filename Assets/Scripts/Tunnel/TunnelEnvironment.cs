using UnityEngine;

namespace TunnelInspection
{
    public class TunnelEnvironment : MonoBehaviour
    {
        [Header("Ambient Settings")]
        public Color ambientColor = new Color(0.05f, 0.05f, 0.08f);
        public float ambientIntensity = 0.3f;
        public Color fogColor = new Color(0.02f, 0.02f, 0.05f);
        public float fogDensity = 0.02f;

        [Header("Sound")]
        public AudioClip ambientDripSound;
        public AudioClip ambientHumSound;
        public float ambientVolume = 0.3f;

        [Header("Particles")]
        public GameObject dustParticlePrefab;
        public int dustParticleCount = 50;

        private AudioSource ambientSource;
        private ParticleSystem dustParticles;

        private void Start()
        {
            SetupLighting();
            SetupFog();
            SetupAmbientAudio();
            SetupDustParticles();
        }

        private void SetupLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.ambientIntensity = ambientIntensity;

            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.intensity = 0f;
            }
        }

        private void SetupFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }

        private void SetupAmbientAudio()
        {
            GameObject audioObj = new GameObject("AmbientAudio");
            audioObj.transform.SetParent(transform);
            ambientSource = audioObj.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.volume = ambientVolume;
            ambientSource.spatialBlend = 0f;

            if (ambientHumSound != null)
            {
                ambientSource.clip = ambientHumSound;
                ambientSource.Play();
            }

            InvokeRepeating(nameof(PlayDripSound), 2f, Random.Range(3f, 8f));
        }

        private void PlayDripSound()
        {
            if (ambientDripSound != null && ambientSource != null)
            {
                ambientSource.PlayOneShot(ambientDripSound, 0.2f);
            }
            CancelInvoke(nameof(PlayDripSound));
            InvokeRepeating(nameof(PlayDripSound), Random.Range(3f, 10f), Random.Range(3f, 10f));
        }

        private void SetupDustParticles()
        {
            if (dustParticlePrefab == null)
            {
                GameObject dustObj = new GameObject("DustParticles");
                dustObj.transform.SetParent(transform);
                dustParticles = dustObj.AddComponent<ParticleSystem>();

                var main = dustParticles.main;
                main.maxParticles = dustParticleCount;
                main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 15f);
                main.startColor = new Color(0.7f, 0.7f, 0.65f, 0.3f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var shape = dustParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(6f, 6f, 200f);

                var emission = dustParticles.emission;
                emission.rateOverTime = new ParticleSystem.MinMaxCurve(5f, 15f);
            }
            else
            {
                Instantiate(dustParticlePrefab, transform);
            }
        }

        public void SetFogDensity(float density)
        {
            fogDensity = density;
            RenderSettings.fogDensity = density;
        }
    }
}
