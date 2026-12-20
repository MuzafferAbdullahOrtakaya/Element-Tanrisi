// Dosya: Assets/_Project/Scripts/Visuals/ElementGlow.cs
// Eklenecek obje: Player (PlayerElementPowers ile aynı obje). Glow Light: Player'ın çocuğu olan nokta ışık.
// Görev: Oyuncunun etrafındaki küçük ışık seçili elementin rengini alır; element kullanılınca parlar.
// Karanlık sahnede kahramanın her zaman okunmasını da sağlar.
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(PlayerElementPowers))]
    public class ElementGlow : MonoBehaviour
    {
        [SerializeField] private Light glowLight;
        [SerializeField] private float idleIntensity = 0.9f;
        [SerializeField] private float elementIntensity = 1.4f;
        [SerializeField] private float burstIntensity = 7f;
        [SerializeField] private float burstFade = 0.6f;

        [Header("Renkler")]
        [SerializeField] private Color noneColor = new Color(1f, 0.82f, 0.62f);
        [SerializeField] private Color fireColor = new Color(1f, 0.48f, 0.15f);
        [SerializeField] private Color waterColor = new Color(0.3f, 0.6f, 1f);
        [SerializeField] private Color airColor = new Color(0.8f, 0.92f, 1f);
        [SerializeField] private Color earthColor = new Color(0.5f, 0.85f, 0.35f);

        private PlayerElementPowers powers;
        private float targetIntensity;
        private float burst;

        private void Awake()
        {
            powers = GetComponent<PlayerElementPowers>();
            if (glowLight == null) glowLight = GetComponentInChildren<Light>();
        }

        private void OnEnable()
        {
            powers.SelectedChanged += OnSelectedChanged;
            powers.Used += OnUsed;
            OnSelectedChanged(powers.SelectedElement);
        }

        private void OnDisable()
        {
            powers.SelectedChanged -= OnSelectedChanged;
            powers.Used -= OnUsed;
        }

        private void OnSelectedChanged(ElementType element)
        {
            if (glowLight == null) return;
            glowLight.color = ColorFor(element);
            targetIntensity = element == ElementType.None ? idleIntensity : elementIntensity;
        }

        private void OnUsed(ElementType element)
        {
            burst = 1f;
        }

        private void Update()
        {
            if (glowLight == null) return;
            burst = Mathf.Max(0f, burst - Time.deltaTime / Mathf.Max(burstFade, 0.01f));
            float pulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.06f;
            glowLight.intensity = targetIntensity * pulse + burstIntensity * burst * burst;
        }

        public Color ColorFor(ElementType element)
        {
            switch (element)
            {
                case ElementType.Ates: return fireColor;
                case ElementType.Su: return waterColor;
                case ElementType.Hava: return airColor;
                case ElementType.Toprak: return earthColor;
                default: return noneColor;
            }
        }
    }
}
