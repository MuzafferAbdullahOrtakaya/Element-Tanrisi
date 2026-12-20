// Dosya: Assets/_Project/Scripts/Combat/PlayerElementPowers.cs
// Eklenecek obje: Player
// Görev: Lykiay'ın element güçleri. Her element bir hikaye bayrağı açılınca kullanılabilir olur
// (ör. Bölüm 4 sonunda "element_ates" bayrağı). Q / Sağ tık / Y ile seçili elementin patlaması,
// Tab / RB ile açık elementler arasında geçiş.
// İlk sürümde her element aynı tip "çevre patlaması" yapar; elementlere özel davranış sonra eklenecek.
using System;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerElementPowers : MonoBehaviour
    {
        [Serializable]
        public class Power
        {
            public ElementType element = ElementType.Ates;
            [Tooltip("Bu bayrak açıksa güç kullanılabilir.")]
            public string unlockFlag = "element_ates";
            public float damage = 30f;
            public float radius = 3f;
            public float cooldown = 2f;
            [Tooltip("İsteğe bağlı görsel efekt prefabı (URP partikül). Oyuncunun konumunda oluşur.")]
            public GameObject vfxPrefab;
            [HideInInspector] public float readyTime;
        }

        [SerializeField] private Power[] powers =
        {
            new Power { element = ElementType.Ates, unlockFlag = "element_ates" },
            new Power { element = ElementType.Su, unlockFlag = "element_su" },
            new Power { element = ElementType.Hava, unlockFlag = "element_hava" },
            new Power { element = ElementType.Toprak, unlockFlag = "element_toprak" }
        };
        [SerializeField] private LayerMask hitMask = ~0;

        private readonly Collider[] hits = new Collider[32];
        private PlayerMotor motor;
        private Health ownHealth;
        private int selected = -1;

        /// <summary>Seçili element değişince (None = hiç açık element yok). HUD dinler.</summary>
        public event Action<ElementType> SelectedChanged;
        /// <summary>Element gücü kullanıldı. ProceduralHumanoid ve ElementGlow dinler.</summary>
        public event Action<ElementType> Used;

        public ElementType SelectedElement => selected >= 0 ? powers[selected].element : ElementType.None;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            ownHealth = GetComponent<Health>();
        }

        private void Update()
        {
            // Bayrak sonradan açılabilir; seçim yoksa ilk açık gücü seç.
            if (selected < 0 || !IsUnlocked(powers[selected])) SelectNext();

            InputReader input = InputReader.Instance;
            if (input == null || !motor.CanAct) return;

            if (input.NextElementPressed) SelectNext();
            if (input.AbilityPressed) Use();
        }

        private bool IsUnlocked(Power power)
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.Flags.Has(power.unlockFlag);
        }

        private void SelectNext()
        {
            int previous = selected;
            int start = selected;
            selected = -1;
            for (int step = 1; step <= powers.Length; step++)
            {
                int index = ((start < 0 ? -1 : start) + step) % powers.Length;
                if (IsUnlocked(powers[index]))
                {
                    selected = index;
                    break;
                }
            }
            if (selected != previous) SelectedChanged?.Invoke(SelectedElement);
        }

        private void Use()
        {
            if (selected < 0) return;
            Power power = powers[selected];
            if (Time.time < power.readyTime) return;
            power.readyTime = Time.time + power.cooldown;

            if (power.vfxPrefab != null)
            {
                GameObject vfx = Instantiate(power.vfxPrefab, transform.position, transform.rotation);
                Destroy(vfx, 3f);
            }
            Used?.Invoke(power.element);

            int count = Physics.OverlapSphereNonAlloc(transform.position, power.radius, hits, hitMask, QueryTriggerInteraction.Ignore);
            int hitCount = 0;
            for (int i = 0; i < count; i++)
            {
                Health target = hits[i].GetComponentInParent<Health>();
                if (target == null || target == ownHealth || target.IsDead) continue;
                if (target.TakeDamage(new DamageInfo(power.damage, power.element, transform.position, gameObject))) hitCount++;
            }
            if (hitCount > 0) HitStop.Request(0.08f);

            IsometricCameraFollow cam = Camera.main != null ? Camera.main.GetComponent<IsometricCameraFollow>() : null;
            if (cam != null) cam.AddShake(0.5f);
        }
    }
}
