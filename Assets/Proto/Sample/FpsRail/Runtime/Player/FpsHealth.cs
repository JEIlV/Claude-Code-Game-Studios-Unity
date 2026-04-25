using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class FpsHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHp = 100;
        [SerializeField] private int currentHp;

        public UnityEvent<int, int> OnHpChanged;
        public UnityEvent OnDeath;

        public int Current => currentHp;
        public int Max => maxHp;
        public bool IsDead => currentHp <= 0;

        private void Awake()
        {
            currentHp = maxHp;
        }

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;
            currentHp = Mathf.Max(0, currentHp - amount);
            OnHpChanged?.Invoke(currentHp, maxHp);
            if (currentHp == 0) OnDeath?.Invoke();
        }
    }
}
