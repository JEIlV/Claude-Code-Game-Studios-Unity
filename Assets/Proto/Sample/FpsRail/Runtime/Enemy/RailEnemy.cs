using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailEnemy : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private int maxHp = 30;
        [SerializeField] private int currentHp;

        [Header("Combat")]
        [SerializeField] private int damage = 10;
        [SerializeField] private float perceptionDelay = 1.5f;
        [SerializeField] private float fireInterval = 1.5f;

        [Header("Target")]
        [SerializeField] private CoverSlotController playerSlot;
        [SerializeField] private FpsHealth playerHealth;

        private float _firstSeenAt = -1f;
        private float _nextFireTime;
        private bool _alive = true;

        public UnityEvent OnDeath;
        public UnityEvent<int, int> OnHpChanged;
        public bool IsAlive => _alive;
        public int CurrentHp => currentHp;
        public int MaxHp => maxHp;

        private void Awake()
        {
            currentHp = maxHp;
            if (playerSlot == null) playerSlot = FindFirstObjectByType<CoverSlotController>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<FpsHealth>();

            // 피격 피드백(빨간색 깜빡임)을 모듈식으로 자동 부착합니다. (나중에 쉽게 삭제/주석처리 가능)
            if (GetComponent<RailEnemyHitFlash>() == null)
            {
                gameObject.AddComponent<RailEnemyHitFlash>();
            }
        }

        private void Update()
        {
            if (!_alive) return;
            if (playerSlot == null || playerHealth == null) return;
            if (playerHealth.IsDead) return;

            // 방 사이를 이동 중이거나, 가만히 엄폐 중(슬롯 전환 중이 아님)인 플레이어는 발견 카운트 리셋
            if (!playerSlot.FollowEnabled || (playerSlot.IsHidden && !playerSlot.IsSwitching))
            {
                _firstSeenAt = -1f;
                return;
            }

            float now = Time.time;
            if (_firstSeenAt < 0f) _firstSeenAt = now;

            if (now - _firstSeenAt < perceptionDelay) return;
            if (now < _nextFireTime) return;

            _nextFireTime = now + fireInterval;
            playerHealth.TakeDamage(damage);
            Debug.Log($"[{gameObject.name}]에게 공격당했습니다!");
        }

        public void TakeDamage(int amount)
        {
            if (!_alive || amount <= 0) return;
            currentHp = Mathf.Max(0, currentHp - amount);
            Debug.Log("적을 맞췄습니다");
            OnHpChanged?.Invoke(currentHp, maxHp);
            if (currentHp == 0)
            {
                _alive = false;
                OnDeath?.Invoke();
                gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _alive ? Color.red : Color.gray;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, Vector3.one * 1.05f);
        }
    }
}
