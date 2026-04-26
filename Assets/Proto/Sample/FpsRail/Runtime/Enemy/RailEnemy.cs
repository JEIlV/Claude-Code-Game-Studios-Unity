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

        [Header("Projectile")]
        [Tooltip("발사할 투사체 프리팹 (RailEnemyProjectile 컴포넌트 포함). 비워두면 런타임에 기본 구체로 자동 생성.")]
        [SerializeField] private GameObject projectilePrefab;
        [Tooltip("발사 위치 (총구). 비워두면 적 위치 + (0,0.8,0) 사용.")]
        [SerializeField] private Transform muzzle;
        [Tooltip("프리팹 미설정 시 자동 생성되는 투사체의 비행 속도 (units/sec).")]
        [SerializeField] private float projectileSpeed = 12f;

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
            FireProjectile();
        }

        // 인식·딜레이·발사 간격 로직은 변경하지 않고, 공격 방식만 즉시 데미지 → 투사체로 교체.
        private void FireProjectile()
        {
            Vector3 origin = muzzle != null
                ? muzzle.position
                : transform.position + Vector3.up * 0.8f;

            // 발사 시점의 플레이어(카메라) 위치를 기준으로 직선 방향 결정.
            Vector3 targetPos = playerSlot.transform.position;
            Vector3 dir = (targetPos - origin);
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;

            GameObject projObj;
            if (projectilePrefab != null)
            {
                projObj = Instantiate(projectilePrefab, origin, Quaternion.identity);
            }
            else
            {
                // 프리팹 미설정 시 — 프로토타이핑용 기본 구체 자동 생성.
                projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projObj.name = "EnemyProjectile(Auto)";
                projObj.transform.position = origin;
                projObj.transform.localScale = Vector3.one * 0.2f;
                var col = projObj.GetComponent<Collider>();
                if (col != null) col.enabled = false; // 충돌은 컴포넌트 거리체크로 처리.
                var rend = projObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(1f, 0.4f, 0.2f);
            }

            var projectile = projObj.GetComponent<RailEnemyProjectile>();
            if (projectile == null) projectile = projObj.AddComponent<RailEnemyProjectile>();

            projectile.Init(dir, playerSlot.transform, playerHealth, damage, projectileSpeed);
            Debug.Log($"[{gameObject.name}] 투사체 발사");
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
