// Dosya: Assets/_Project/Scripts/Combat/Health.cs
// Eklenecek obje: Player ve her düşman (eşkıya, şövalye, Minotor...). Objede Collider olmalı.
// Görev: Can, hasar alma, ölüm. Oyuncu kaçınma (dash) sırasında hasar almaz.
using System;
using UnityEngine;
using UnityEngine.Events;

namespace GameCore
{
    [DisallowMultipleComponent]
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [Tooltip("Hasardan sonra kısa dokunulmazlık (sn).")]
        [SerializeField] private float invulnerableAfterHit = 0.25f;
        [Tooltip("Ölünce obje bu kadar saniye sonra yok edilir. Negatifse yok edilmez.")]
        [SerializeField] private float destroyDelayOnDeath = 2f;
        [SerializeField] private UnityEvent onDeath = new UnityEvent();

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead => Current <= 0f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;
        public event Action Changed;

        private PlayerMotor motor;
        private float invulnerableUntil;

        private void Awake()
        {
            Current = maxHealth;
            motor = GetComponent<PlayerMotor>();
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || info.amount <= 0f) return false;
            if (Time.time < invulnerableUntil) return false;
            if (motor != null && motor.IsDodging) return false;

            Current = Mathf.Max(0f, Current - info.amount);
            invulnerableUntil = Time.time + invulnerableAfterHit;

            Damaged?.Invoke(info);
            Changed?.Invoke();

            if (IsDead) Die();
            return true;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke();
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            Changed?.Invoke();
        }

        private void Die()
        {
            Died?.Invoke();
            onDeath.Invoke();
            if (destroyDelayOnDeath >= 0f) Destroy(gameObject, destroyDelayOnDeath);
        }
    }
}
