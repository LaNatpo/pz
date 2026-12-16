using System;
using UnityEngine;

namespace Zaliczenie
{
    public class Health : MonoBehaviour
    {
        public int MaxHealth { get; private set; }
        public int Current { get; private set; }

        public event Action<int> HealthChanged;
        public event Action Died;

        public const float PlayerInvulnerability = 0.8f;

        bool dead;
        float invulnerableUntil;

        public void Init(int maxHealth)
        {
            MaxHealth = maxHealth;
            Current = maxHealth;
            dead = false;
            invulnerableUntil = 0f;
            HealthChanged?.Invoke(Current);
        }

        public void DamageTaken(int amount, bool pierceInvulnerability = false)
        {
            if (dead || amount <= 0)
                return;

            bool player = CompareTag("Player");
            if (player && !pierceInvulnerability && Time.time < invulnerableUntil)
                return;

            int cap = MaxHealth > 0 ? MaxHealth : Current;
            Current = Mathf.Clamp(Current - amount, 0, cap);
            HealthChanged?.Invoke(Current);
            if (player && Current > 0)
                invulnerableUntil = Time.time + PlayerInvulnerability;

            if (Current <= 0)
            {
                dead = true;
                Died?.Invoke();
            }
        }

        public void Heal(int amount)
        {
            Current = Mathf.Min(MaxHealth, Current + amount);
            HealthChanged?.Invoke(Current);
        }

        public void RestoreFull()
        {
            dead = false;
            invulnerableUntil = 0f;
            Current = MaxHealth;
            HealthChanged?.Invoke(Current);
        }
    }

    public static class PlayerHurt
    {
        public static int Portion(int numerator, int denominator)
        {
            if (denominator <= 0)
                denominator = 1;
            if (numerator < 0)
                numerator = 0;

            int max = 1000;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Health health = player.GetComponent<Health>();
                if (health != null && health.MaxHealth > 0)
                    max = health.MaxHealth;
            }

            return Mathf.Max(1, max * numerator / denominator);
        }

        public static void Hit(Health health, int numerator, int denominator)
        {
            if (health == null)
                return;

            health.DamageTaken(Portion(numerator, denominator));
        }
    }
}
