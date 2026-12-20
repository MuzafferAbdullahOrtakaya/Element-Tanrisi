// Dosya: Assets/_Project/Scripts/Visuals/HitFlash.cs
// Eklenecek obje: Health'i olan karakterin kök objesi (Player, eşkıya).
// Görev: Hasar alınca modelin tüm parçaları çok kısa süre beyaz parlar.
// Flash Material: KurulumAraci'nın oluşturduğu M_Flash (URP Unlit, beyaz, HDR).
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] private Material flashMaterial;
        [Tooltip("Gerçek zaman (sn); vuruş donması sırasında da görünür kalır.")]
        [SerializeField] private float duration = 0.08f;
        [Tooltip("Boşsa bu objenin altındaki tüm MeshRenderer'lar.")]
        [SerializeField] private Renderer[] renderers;

        private Material[][] originals;
        private Material[][] flashed;
        private Health health;
        private float endTime;
        private bool flashing;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<MeshRenderer>(true);

            originals = new Material[renderers.Length][];
            flashed = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originals[i] = renderers[i].sharedMaterials;
                flashed[i] = new Material[originals[i].Length];
                for (int k = 0; k < flashed[i].Length; k++) flashed[i][k] = flashMaterial;
            }
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (flashing) Restore();
        }

        private void OnDamaged(DamageInfo info)
        {
            if (flashMaterial == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].sharedMaterials = flashed[i];
            }
            flashing = true;
            endTime = Time.unscaledTime + duration;
        }

        private void LateUpdate()
        {
            if (flashing && Time.unscaledTime >= endTime) Restore();
        }

        private void Restore()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].sharedMaterials = originals[i];
            }
            flashing = false;
        }
    }
}
