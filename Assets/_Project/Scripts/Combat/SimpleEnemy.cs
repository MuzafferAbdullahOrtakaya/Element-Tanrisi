// Dosya: Assets/_Project/Scripts/Combat/SimpleEnemy.cs
// Eklenecek obje: Her eşkıya/şövalye düşmanın kök objesi. Health ve CharacterController gerekir.
// Görev: Oyuncu yaklaşınca kovalar, menzile girince silahını kaldırır (uyarı), sonra indirir.
// Vurulunca sendeler ve geri savrulur; hazırlığı bozulur. Oyuncu ölünce saldırmayı bırakır.
// Düşmanlar birbirinin içine girmesin diye hafifçe birbirini iter. NavMesh sonra eklenecek.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public class SimpleEnemy : MonoBehaviour
    {
        private enum Mode { Idle, Chase, WindUp, Recover, Stagger, Dead }

        [Header("Algılama")]
        [SerializeField] private float aggroRange = 8f;
        [Tooltip("Kovalarken bu kadar uzaklaşırsa vazgeçer (aggroRange x).")]
        [SerializeField] private float leashMultiplier = 1.8f;

        [Header("Hareket")]
        [SerializeField] private float moveSpeed = 2.8f;
        [SerializeField] private float turnSpeed = 540f;
        [SerializeField] private float separationRadius = 1.1f;

        [Header("Saldırı")]
        [SerializeField] private float attackRange = 1.7f;
        [SerializeField] private float damage = 10f;
        [SerializeField] private float attackCooldown = 1.4f;
        [Tooltip("Vuruştan önce silahı kaldırma süresi (sn): oyuncunun kaçınabilmesi için uyarı.")]
        [SerializeField] private float windUp = 0.45f;
        [SerializeField] private float recoverTime = 0.4f;
        [SerializeField] private float playerKnockback = 6f;

        [Header("Darbe alma")]
        [SerializeField] private float staggerTime = 0.35f;
        [SerializeField] private float knockbackSpeed = 5f;

        /// <summary>Silah kaldırıldı (süre). ProceduralHumanoid görsel hazırlığı oynatır.</summary>
        public event Action<float> WindUpStarted;
        /// <summary>Silah indirildi (isabet olsun olmasın).</summary>
        public event Action Struck;

        private static readonly List<SimpleEnemy> All = new List<SimpleEnemy>();

        private CharacterController controller;
        private Health health;
        private Mode mode = Mode.Idle;
        private float modeTimer;
        private float nextAttackTime;
        private float verticalVelocity;
        private Vector3 knockback;
        private PlayerMotor cachedPlayer;
        private Health playerHealth;

        public bool IsAggro => mode != Mode.Idle && mode != Mode.Dead;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            All.Add(this);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            All.Remove(this);
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (mode == Mode.Dead) return;

            Vector3 away = transform.position - info.sourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) knockback = away.normalized * knockbackSpeed;

            // Vurulan düşman hazırlığını kaybeder ve kısa süre sendeler.
            mode = Mode.Stagger;
            modeTimer = staggerTime;
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time + staggerTime + 0.3f);
        }

        private void OnDied()
        {
            mode = Mode.Dead;
            controller.enabled = false;
            enabled = false;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing) return;

            float dt = Time.deltaTime;
            PlayerMotor player = PlayerMotor.Current;
            if (player != cachedPlayer)
            {
                cachedPlayer = player;
                playerHealth = player != null ? player.GetComponent<Health>() : null;
            }
            bool playerAlive = player != null && (playerHealth == null || !playerHealth.IsDead);

            Vector3 toPlayer = Vector3.zero;
            float distance = float.MaxValue;
            if (player != null)
            {
                toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                distance = toPlayer.magnitude;
            }
            Vector3 dir = distance > 0.01f && distance < float.MaxValue ? toPlayer / distance : transform.forward;

            Vector3 move = Vector3.zero;
            modeTimer -= dt;

            switch (mode)
            {
                case Mode.Idle:
                    if (playerAlive && distance < aggroRange)
                    {
                        mode = Mode.Chase;
                        nextAttackTime = Time.time + UnityEngine.Random.Range(0.2f, 0.8f);
                    }
                    break;

                case Mode.Chase:
                    if (!playerAlive || distance > aggroRange * leashMultiplier)
                    {
                        mode = Mode.Idle;
                        break;
                    }
                    Face(dir, turnSpeed * dt);
                    if (distance > attackRange * 0.85f)
                    {
                        move = dir * moveSpeed;
                    }
                    else if (Time.time >= nextAttackTime && Vector3.Dot(transform.forward, dir) > 0.7f)
                    {
                        mode = Mode.WindUp;
                        modeTimer = windUp;
                        WindUpStarted?.Invoke(windUp);
                    }
                    break;

                case Mode.WindUp:
                    // Hazırlıkta yavaşça döner: oyuncu yana kaçarsa ıskalayabilir.
                    Face(dir, turnSpeed * 0.3f * dt);
                    if (modeTimer <= 0f) Strike(player, distance, dir);
                    break;

                case Mode.Recover:
                    if (modeTimer <= 0f) mode = playerAlive ? Mode.Chase : Mode.Idle;
                    break;

                case Mode.Stagger:
                    if (modeTimer <= 0f) mode = playerAlive ? Mode.Chase : Mode.Idle;
                    break;
            }

            move += Separation() * moveSpeed;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 20f * dt);
            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 25f * dt;
            controller.Move((move + knockback + Vector3.up * verticalVelocity) * dt);
        }

        private void Strike(PlayerMotor player, float distance, Vector3 dir)
        {
            mode = Mode.Recover;
            modeTimer = recoverTime;
            nextAttackTime = Time.time + attackCooldown + UnityEngine.Random.Range(0f, 0.4f);
            Struck?.Invoke();

            if (player == null || playerHealth == null) return;
            bool inFront = Vector3.Dot(transform.forward, dir) > 0.3f;
            if (distance > attackRange * 1.25f || !inFront) return;

            if (playerHealth.TakeDamage(new DamageInfo(damage, ElementType.None, transform.position, gameObject)))
            {
                player.AddImpulse(dir * playerKnockback);
                IsometricCameraFollow cam = Camera.main != null ? Camera.main.GetComponent<IsometricCameraFollow>() : null;
                if (cam != null) cam.AddShake(0.35f);
            }
        }

        private void Face(Vector3 direction, float maxDegrees)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), maxDegrees);
        }

        private Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            Vector3 position = transform.position;
            for (int i = 0; i < All.Count; i++)
            {
                SimpleEnemy other = All[i];
                if (other == this || other.mode == Mode.Dead) continue;
                Vector3 away = position - other.transform.position;
                away.y = 0f;
                float d = away.magnitude;
                if (d > 0.001f && d < separationRadius) push += away / d * (1f - d / separationRadius);
            }
            return push;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, aggroRange);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
