// Dosya: Assets/_Project/Scripts/Visuals/FlickerLight.cs
// Eklenecek obje: Mangal, meşale gibi ateşlerin Light objesi.
// Görev: Işığın şiddetini ve konumunu gürültüyle titretir (alev etkisi). Gölge kullanmaz, ucuzdur.
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] private float baseIntensity = 2.2f;
        [SerializeField] private float flickerAmount = 0.6f;
        [SerializeField] private float speed = 7f;
        [Tooltip("Işık noktasının titreme miktarı (metre).")]
        [SerializeField] private float jitter = 0.04f;

        private Light lightSource;
        private Vector3 basePosition;
        private float seed;

        private void Awake()
        {
            lightSource = GetComponent<Light>();
            basePosition = transform.localPosition;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * speed;
            float n = Mathf.PerlinNoise(seed, t) * 0.7f + Mathf.PerlinNoise(seed + 5f, t * 2.3f) * 0.3f;
            lightSource.intensity = baseIntensity + (n - 0.5f) * 2f * flickerAmount;

            if (jitter > 0f)
            {
                Vector3 offset = new Vector3(Mathf.PerlinNoise(seed + 9f, t * 0.5f) - 0.5f, 0f, Mathf.PerlinNoise(seed + 13f, t * 0.5f) - 0.5f);
                transform.localPosition = basePosition + offset * (2f * jitter);
            }
        }
    }
}
