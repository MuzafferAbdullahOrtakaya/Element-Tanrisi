// Dosya: Assets/_Project/Scripts/Combat/PlayerMeleeAttack.cs
// Eklenecek obje: Player
// Görev: Kılıçla 3 vuruşluk kombo (sağdan sola, soldan sağa, tepeden). Hasar, kılıcın savrulduğu
// anda verilir (Hit Delay). İsabette: vuruş donması, kamera sarsıntısı, kıvılcım ve kan efekti.
// Görsel savuruş ProceduralHumanoid'dedir (Swung olayını dinler). Animator gelince "Attack" trigger
// ve "Combo" int parametresi de kullanılır (yoksa sorun olmaz).
using System;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerMeleeAttack : MonoBehaviour
    {
        [Header("Kombo")]
        [SerializeField] private float[] comboDamage = { 15f, 15f, 25f };
        [Tooltip("Her vuruşun süresi (sn). Son vuruş daha ağır.")]
        [SerializeField] private float[] comboDuration = { 0.34f, 0.34f, 0.46f };
        [Tooltip("Vuruş başladıktan kaç sn sonra hasar verilir (kılıcın değdiği an).")]
        [SerializeField] private float[] hitDelay = { 0.13f, 0.13f, 0.2f };
        [Tooltip("Vuruştan sonra komboyu sürdürmek için süre (sn).")]
        [SerializeField] private float comboWindow = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float moveMultiplierWhileAttacking = 0.2f;
        [Tooltip("Vuruş yönünde kısa ileri adım hızı (m/sn).")]
        [SerializeField] private float lungeSpeed = 3f;

        [Header("İsabet")]
        [SerializeField] private float hitRadius = 1.2f;
        [SerializeField] private Vector3 hitOffset = new Vector3(0f, 0.9f, 1.0f);
        [Tooltip("Düşmanların katmanı.")]
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private float hitStopDuration = 0.06f;
        [SerializeField] private float heavyHitStopDuration = 0.1f;
        [SerializeField] private float cameraShake = 0.25f;
        [Tooltip("İsabet noktasında oluşacak efekt (kıvılcım/kan).")]
        [SerializeField] private GameObject hitVfxPrefab;

        [Header("Ses (isteğe bağlı, Mehmet)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip swingClip;
        [SerializeField] private AudioClip hitClip;

        [SerializeField] private Animator animator;

        /// <summary>(kombo sırası, süre). ProceduralHumanoid görsel savuruşu bununla oynatır.</summary>
        public event Action<int, float> Swung;
        /// <summary>Kılıç bir veya daha fazla hedefe değdi (hedef sayısı).</summary>
        public event Action<int> Hit;

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int ComboHash = Animator.StringToHash("Combo");

        private readonly Collider[] hits = new Collider[16];
        private readonly Health[] alreadyHit = new Health[16];
        private PlayerMotor motor;
        private Health ownHealth;
        private int comboIndex;
        private int currentIndex;
        private float attackTimer;
        private float attackElapsed;
        private float comboTimer;
        private bool damagePending;
        private bool hasAnimatorParams;

        public bool IsAttacking => attackTimer > 0f;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            ownHealth = GetComponent<Health>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            hasAnimatorParams = animator != null && HasParam(animator, AttackHash) && HasParam(animator, ComboHash);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (attackTimer > 0f)
            {
                attackTimer -= dt;
                attackElapsed += dt;

                if (damagePending && attackElapsed >= Pick(hitDelay, currentIndex, 0.13f))
                {
                    damagePending = false;
                    if (motor.CanAct) DealDamage(Pick(comboDamage, currentIndex, 15f));
                }

                if (attackTimer <= 0f)
                {
                    motor.SpeedMultiplier = 1f;
                    damagePending = false;
                }
            }
            else if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) comboIndex = 0;
            }

            InputReader input = InputReader.Instance;
            if (input == null || !motor.CanAct || motor.IsDodging || IsAttacking) return;

            if (input.AttackPressed) Swing();
        }

        private void Swing()
        {
            // Saldırırken basılı yöne dön; yön yoksa yakındaki düşmana dön (isabet için önemli).
            Vector3 aim = motor.CameraRelative(InputReader.Instance.Move);
            if (aim.sqrMagnitude < 0.01f) aim = DirectionToNearestEnemy(4f);
            if (aim.sqrMagnitude > 0.01f)
            {
                motor.FaceDirection(aim, 360f);
                motor.AddImpulse(aim.normalized * lungeSpeed);
            }

            int count = Mathf.Max(1, comboDamage.Length);
            currentIndex = comboIndex % count;
            float duration = Pick(comboDuration, currentIndex, 0.35f);
            attackTimer = duration;
            attackElapsed = 0f;
            comboTimer = comboWindow;
            comboIndex = currentIndex + 1;
            damagePending = true;
            motor.SpeedMultiplier = moveMultiplierWhileAttacking;

            if (hasAnimatorParams)
            {
                animator.SetInteger(ComboHash, currentIndex);
                animator.SetTrigger(AttackHash);
            }
            if (audioSource != null && swingClip != null) audioSource.PlayOneShot(swingClip);

            Swung?.Invoke(currentIndex, duration);
        }

        private void DealDamage(float amount)
        {
            Vector3 center = transform.TransformPoint(hitOffset);
            int count = Physics.OverlapSphereNonAlloc(center, hitRadius, hits, hitMask, QueryTriggerInteraction.Ignore);
            int hitCount = 0;

            for (int i = 0; i < count; i++)
            {
                Health target = hits[i].GetComponentInParent<Health>();
                if (target == null || target == ownHealth || target.IsDead || Contains(target, hitCount)) continue;

                if (hitCount < alreadyHit.Length) alreadyHit[hitCount++] = target;
                bool damaged = target.TakeDamage(new DamageInfo(amount, ElementType.None, transform.position, gameObject));

                if (damaged && hitVfxPrefab != null)
                {
                    Vector3 point = hits[i].bounds.ClosestPoint(center);
                    point.y = Mathf.Max(point.y, transform.position.y + 1.1f);
                    Vector3 away = target.transform.position - transform.position;
                    away.y = 0f;
                    Quaternion rotation = away.sqrMagnitude > 0.001f ? Quaternion.LookRotation(away) : transform.rotation;
                    GameObject vfx = Instantiate(hitVfxPrefab, point, rotation);
                    Destroy(vfx, 2f);
                }
            }

            for (int i = 0; i < hitCount; i++) alreadyHit[i] = null;

            if (hitCount > 0)
            {
                bool heavy = currentIndex == comboDamage.Length - 1;
                HitStop.Request(heavy ? heavyHitStopDuration : hitStopDuration);
                IsometricCameraFollow cam = Camera.main != null ? Camera.main.GetComponent<IsometricCameraFollow>() : null;
                if (cam != null) cam.AddShake(heavy ? cameraShake * 1.6f : cameraShake);
                if (audioSource != null && hitClip != null) audioSource.PlayOneShot(hitClip);
                Hit?.Invoke(hitCount);
            }
        }

        private Vector3 DirectionToNearestEnemy(float range)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, range, hits, hitMask, QueryTriggerInteraction.Ignore);
            Vector3 best = Vector3.zero;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Health target = hits[i].GetComponentInParent<Health>();
                if (target == null || target == ownHealth || target.IsDead) continue;
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                float d = to.sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = to;
                }
            }
            return best;
        }

        private bool Contains(Health health, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (alreadyHit[i] == health) return true;
            }
            return false;
        }

        private static float Pick(float[] values, int index, float fallback)
        {
            if (values == null || values.Length == 0) return fallback;
            return values[Mathf.Clamp(index, 0, values.Length - 1)];
        }

        private static bool HasParam(Animator anim, int hash)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.nameHash == hash) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.TransformPoint(hitOffset), hitRadius);
        }
    }
}
