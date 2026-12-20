// Dosya: Assets/_Project/Scripts/Visuals/StoneTabletGlow.cs
// Eklenecek obje: Yazıt taşı (Yazit modeli). Çocuklarında Sembol_Ates, Sembol_Su, Sembol_Hava, Sembol_Toprak olmalı.
// Görev: Açılan elementin sembolü taşın üstünde parlar ve nabız gibi atar; kapalı olanlar sönük kalır.
// Bayraklar: element_ates, element_su, element_hava, element_toprak.
using UnityEngine;

namespace GameCore
{
    public class StoneTabletGlow : MonoBehaviour
    {
        [System.Serializable]
        public class Symbol
        {
            public string childName = "Sembol_Ates";
            public string unlockFlag = "element_ates";
            [ColorUsage(false, true)] public Color color = new Color(1f, 0.45f, 0.1f);
            [HideInInspector] public Renderer renderer;
            [HideInInspector] public float level;
        }

        [SerializeField] private Symbol[] symbols =
        {
            new Symbol { childName = "Sembol_Ates", unlockFlag = "element_ates", color = new Color(1f, 0.45f, 0.1f) },
            new Symbol { childName = "Sembol_Su", unlockFlag = "element_su", color = new Color(0.2f, 0.5f, 1f) },
            new Symbol { childName = "Sembol_Hava", unlockFlag = "element_hava", color = new Color(0.75f, 0.9f, 1f) },
            new Symbol { childName = "Sembol_Toprak", unlockFlag = "element_toprak", color = new Color(0.45f, 0.8f, 0.3f) }
        };
        [SerializeField] private float lockedIntensity = 0.25f;
        [SerializeField] private float unlockedIntensity = 5f;
        [Tooltip("İsteğe bağlı: taşın önündeki küçük ışık, açık elementin rengini alır.")]
        [SerializeField] private Light tabletLight;
        [SerializeField] private float lightIntensity = 2.5f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            foreach (Symbol s in symbols)
            {
                Transform child = FindDeep(transform, s.childName);
                if (child != null) s.renderer = child.GetComponent<Renderer>();
            }
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            float t = Time.time;
            Color lightColor = Color.black;
            float lightAmount = 0f;

            for (int i = 0; i < symbols.Length; i++)
            {
                Symbol s = symbols[i];
                bool unlocked = gm != null && gm.Flags.Has(s.unlockFlag);
                // Açılınca birden parlar, sonra yavaşça nabız atar.
                s.level = Mathf.MoveTowards(s.level, unlocked ? 1f : 0f, Time.deltaTime * 1.5f);
                float pulse = 1f + Mathf.Sin(t * 2.4f + i) * 0.25f;
                float intensity = Mathf.Lerp(lockedIntensity, unlockedIntensity * pulse, s.level);

                if (s.renderer != null)
                {
                    s.renderer.GetPropertyBlock(block);
                    block.SetColor(EmissionId, s.color * intensity);
                    s.renderer.SetPropertyBlock(block);
                }

                if (s.level > 0.01f)
                {
                    lightColor += s.color * s.level;
                    lightAmount = Mathf.Max(lightAmount, s.level * pulse);
                }
            }

            if (tabletLight != null)
            {
                tabletLight.enabled = lightAmount > 0.01f;
                if (tabletLight.enabled)
                {
                    tabletLight.color = lightColor.maxColorComponent > 0f ? lightColor / lightColor.maxColorComponent : Color.white;
                    tabletLight.intensity = lightIntensity * lightAmount;
                }
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
