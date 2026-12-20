// Dosya: Assets/_Project/Scripts/Visuals/LightPulse.cs
// Eklenecek obje: Efekt prefablarındaki Light objesi (ör. VFX_AtesPatlamasi > Isik).
// Görev: Işık hızla parlar ve söner (patlama, vuruş kıvılcımı).
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(Light))]
    public class LightPulse : MonoBehaviour
    {
        [SerializeField] private float peakIntensity = 8f;
        [SerializeField] private float riseTime = 0.05f;
        [SerializeField] private float fadeTime = 0.45f;

        private Light lightSource;
        private float age;

        private void Awake()
        {
            lightSource = GetComponent<Light>();
            lightSource.intensity = 0f;
        }

        private void OnEnable()
        {
            age = 0f;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float intensity;
            if (age < riseTime)
            {
                intensity = peakIntensity * (age / Mathf.Max(riseTime, 0.0001f));
            }
            else
            {
                float t = Mathf.Clamp01((age - riseTime) / Mathf.Max(fadeTime, 0.0001f));
                intensity = peakIntensity * (1f - t) * (1f - t);
            }
            lightSource.intensity = intensity;
            if (age > riseTime + fadeTime) lightSource.enabled = false;
        }
    }
}
