// Dosya: Assets/_Project/Scripts/Player/PlayerMotor.cs
// Eklenecek obje: Sahnedeki "Player" objesi (Tag = Player). CharacterController otomatik eklenir.
// Görev: İzometrik kameraya göre hareket (W ekranın yukarısına gider), yürü/koş,
// yumuşak hızlanma, harekete doğru dönme, yerçekimi, zıplama (coyote time + tuş tamponu) ve kaçınma (dash).
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class PlayerMotor : MonoBehaviour
    {
        public static PlayerMotor Current { get; private set; }

        [Header("Hız (m/sn)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float deceleration = 40f;
        [Tooltip("Derece/sn. Karakterin hareket yönüne dönme hızı.")]
        [SerializeField] private float turnSpeed = 900f;

        [Header("Yerçekimi")]
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float groundedStickForce = -2f;
        [Tooltip("Düşerken yerçekimi çarpanı: iniş daha ağır ve tok hissettirir.")]
        [SerializeField] private float fallGravityMultiplier = 1.7f;

        [Header("Zıplama")]
        [Tooltip("Tuşa basılı tutulunca ulaşılan yükseklik (m).")]
        [SerializeField] private float jumpHeight = 1.05f;
        [Tooltip("Tuş erken bırakılırsa yükseliş bu çarpanla kesilir (kısa zıplama).")]
        [SerializeField] private float lowJumpGravityMultiplier = 2.2f;
        [Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre (sn).")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("Yere değmeden hemen önce basılan zıplama tuşu bu süre kadar hatırlanır (sn).")]
        [SerializeField] private float jumpBufferTime = 0.12f;
        [Tooltip("Havadayken yön değiştirme oranı (0 = hiç, 1 = yerdeki gibi).")]
        [Range(0f, 1f)] [SerializeField] private float airControl = 0.45f;

        [Header("Kaçınma (dash)")]
        [SerializeField] private float dodgeDistance = 3.5f;
        [SerializeField] private float dodgeDuration = 0.22f;
        [SerializeField] private float dodgeCooldown = 0.6f;

        [Header("Kamera")]
        [Tooltip("Boşsa Camera.main kullanılır.")]
        [SerializeField] private Transform cameraOverride;

        private CharacterController controller;
        private Transform cameraTransform;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float dodgeTimer;
        private float dodgeCooldownTimer;
        private Vector3 dodgeDirection;
        private Vector3 impulseVelocity;
        private Health health;
        private PlayerInteractor interactor;
        private float timeSinceGrounded;
        private float jumpBufferTimer;
        private bool jumping;
        private bool wasGrounded = true;
        private float airTime;

        /// <summary>Saldırı sırasında yavaşlatmak için 0-1 arası çarpan (PlayerMeleeAttack kullanır).</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        public bool IsDodging => dodgeTimer > 0f;
        public float Speed01 => horizontalVelocity.magnitude / Mathf.Max(runSpeed, 0.01f);
        public bool IsGrounded => controller != null && controller.isGrounded;
        /// <summary>Basamak inerken titremesin diye kısa süreli yerden kesilmeleri saymaz.</summary>
        public bool IsAirborne => airTime > 0.1f;
        /// <summary>Dikey hız (m/sn). Animasyon havadaki pozu seçerken kullanır.</summary>
        public float VerticalVelocity => verticalVelocity;

        public bool CanAct
        {
            get
            {
                if (health != null && health.IsDead) return false;
                GameManager gm = GameManager.Instance;
                // Diyaloğu kapatan tuş aynı karede kaçınma/saldırı yapmasın.
                return gm == null || (gm.State == GameState.Playing && gm.StateChangedFrame != Time.frameCount);
            }
        }

        public event System.Action Dodged;
        public event System.Action Jumped;
        /// <summary>Yere iniş (çarpma hızı m/sn, pozitif). Toz, ses ve iniş çömelmesi için.</summary>
        public event System.Action<float> Landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            interactor = GetComponent<PlayerInteractor>();
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            InputReader input = InputReader.Instance;
            bool canAct = CanAct && input != null;

            Vector2 moveInput = canAct ? input.Move : Vector2.zero;
            Vector3 moveDir = CameraRelative(moveInput);

            dodgeCooldownTimer -= dt;
            if (canAct && !IsDodging && dodgeCooldownTimer <= 0f && input.DodgePressed)
            {
                StartDodge(moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward);
            }

            // Zıplama: gamepad'de A hem etkileşim hem zıplama; yakında etkileşilecek bir şey varsa etkileşim kazanır.
            bool interactWins = interactor != null && interactor.Current != null && input != null && input.InteractPressed;
            if (canAct && input.JumpPressed && !interactWins) jumpBufferTimer = jumpBufferTime;
            else jumpBufferTimer -= dt;

            if (jumpBufferTimer > 0f && !IsDodging && !jumping && timeSinceGrounded <= coyoteTime)
            {
                jumpBufferTimer = 0f;
                jumping = true;
                timeSinceGrounded = coyoteTime + 1f;
                verticalVelocity = Mathf.Sqrt(2f * -gravity * Mathf.Max(0.05f, jumpHeight));
                Jumped?.Invoke();
            }

            bool airborne = IsAirborne || jumping;
            if (IsDodging)
            {
                dodgeTimer -= dt;
                horizontalVelocity = dodgeDirection * (dodgeDistance / dodgeDuration);
                if (dodgeTimer <= 0f) horizontalVelocity = dodgeDirection * walkSpeed;
            }
            else
            {
                bool running = canAct && input.RunHeld;
                float targetSpeed = (running ? runSpeed : walkSpeed) * moveInput.magnitude * SpeedMultiplier;
                Vector3 targetVelocity = moveDir * targetSpeed;
                float rate = targetVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration;
                // Havada momentum korunur: koşarak zıplayan ileri uçar, yön az değişir.
                if (airborne) rate *= airControl * (moveInput.sqrMagnitude > 0.01f ? 1f : 0.15f);
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * dt);

                if (moveDir.sqrMagnitude > 0.001f && SpeedMultiplier > 0.05f)
                {
                    FaceDirection(moveDir, turnSpeed * (airborne ? 0.35f : 1f) * dt);
                }
            }

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickForce;
            }
            else
            {
                float g = gravity;
                if (verticalVelocity < 0f) g *= fallGravityMultiplier;
                else if (jumping && !(canAct && input.JumpHeld)) g *= lowJumpGravityMultiplier;
                verticalVelocity += g * dt;
            }

            // Darbe itmesi (düşman vuruşu vb.) zamanla söner.
            impulseVelocity = Vector3.MoveTowards(impulseVelocity, Vector3.zero, 18f * dt);

            float fallSpeed = -verticalVelocity;
            CollisionFlags flags = controller.Move((horizontalVelocity + impulseVelocity + Vector3.up * verticalVelocity) * dt);
            // Tavana/kirişe çarpınca yapışmasın, hemen düşmeye başlasın.
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            UpdateGrounding(dt, fallSpeed);
        }

        private void UpdateGrounding(float dt, float fallSpeed)
        {
            bool grounded = controller.isGrounded;
            if (grounded)
            {
                // Zıplamanın ilk karesinde hâlâ yere değiyor görünebilir; yükselirken inmiş sayma.
                if (jumping && verticalVelocity > 0f) grounded = false;
            }

            if (grounded)
            {
                if (!wasGrounded && airTime > 0.1f) Landed?.Invoke(Mathf.Max(0f, fallSpeed));
                timeSinceGrounded = 0f;
                airTime = 0f;
                jumping = false;
                if (verticalVelocity < groundedStickForce) verticalVelocity = groundedStickForce;
            }
            else
            {
                timeSinceGrounded += dt;
                airTime += dt;
            }
            wasGrounded = grounded;
        }

        /// <summary>Karakteri iter (m/sn). Hasar alınca geri savrulma için.</summary>
        public void AddImpulse(Vector3 velocity)
        {
            velocity.y = 0f;
            impulseVelocity += velocity;
        }

        private void StartDodge(Vector3 direction)
        {
            direction.y = 0f;
            dodgeDirection = direction.normalized;
            dodgeTimer = dodgeDuration;
            dodgeCooldownTimer = dodgeCooldown;
            transform.rotation = Quaternion.LookRotation(dodgeDirection, Vector3.up);
            Dodged?.Invoke();
        }

        /// <summary>Karakteri verilen yöne döndürür (maxDegrees sınırıyla). Saldırıda hedefe dönmek için de kullanılır.</summary>
        public void FaceDirection(Vector3 direction, float maxDegrees)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, maxDegrees);
        }

        /// <summary>Girdi vektörünü kameranın yatay yönüne göre dünya yönüne çevirir.</summary>
        public Vector3 CameraRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

            Vector3 forward = Vector3.forward;
            Transform cam = GetCameraTransform();
            if (cam != null)
            {
                forward = cam.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                {
                    forward = cam.up;
                    forward.y = 0f;
                }
                forward.Normalize();
            }

            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 direction = forward * input.y + right * input.x;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
        }

        /// <summary>Karakteri ışınlar (sahne geçişi, kayıt yükleme).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            impulseVelocity = Vector3.zero;
            dodgeTimer = 0f;
            jumping = false;
            jumpBufferTimer = 0f;
            airTime = 0f;
            timeSinceGrounded = 0f;
            wasGrounded = true;
        }

        private Transform GetCameraTransform()
        {
            if (cameraOverride != null) return cameraOverride;
            if (cameraTransform == null)
            {
                Camera main = Camera.main;
                if (main != null) cameraTransform = main.transform;
            }
            return cameraTransform;
        }
    }
}
