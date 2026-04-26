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

        [Header("Ammo")]
        [Tooltip("탄창 한 회 분량의 최대 총알 수.")]
        [SerializeField] private int magazineSize = 6;
        [Tooltip("탄창을 다 비웠을 때 재장전에 걸리는 시간(초).")]
        [SerializeField] private float reloadDuration = 2.5f;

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

        // 마지막으로 플레이어를 가시 상태로 본 위치 (엄폐 중에는 이쪽으로 계속 사격).
        private Vector3 _lastSeenPos;
        private bool _hasLastSeen;

        // 탄창 상태
        private int _ammoLeft;
        private bool _isReloading;
        private float _reloadEndTime;

        public UnityEvent OnDeath;
        public UnityEvent<int, int> OnHpChanged;
        public bool IsAlive => _alive;
        public int CurrentHp => currentHp;
        public int MaxHp => maxHp;
        public int AmmoLeft => _ammoLeft;
        public int MagazineSize => magazineSize;
        public bool IsReloading => _isReloading;

        private void Awake()
        {
            currentHp = maxHp;
            _ammoLeft = Mathf.Max(0, magazineSize);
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

            float now = Time.time;

            // 방 사이를 이동 중인 플레이어는 인식 불가 — 인식·캐시 모두 리셋.
            if (!playerSlot.FollowEnabled)
            {
                _firstSeenAt = -1f;
                _hasLastSeen = false;
                return;
            }

            // 가시 상태 = 엄폐 안 한 상태이거나, 슬롯 전환 중(이동 중에는 노출됨).
            bool playerVisible = !playerSlot.IsHidden || playerSlot.IsSwitching;
            if (playerVisible)
            {
                _lastSeenPos = playerSlot.transform.position;
                _hasLastSeen = true;
                if (_firstSeenAt < 0f) _firstSeenAt = now;
            }
            // 엄폐 중이면 _firstSeenAt 와 _lastSeenPos 는 유지 — 마지막 위치로 계속 사격.

            // 한 번도 보지 못했으면 발사 불가 (엄폐 시작 상태로 스폰된 경우).
            if (!_hasLastSeen || _firstSeenAt < 0f) return;
            if (now - _firstSeenAt < perceptionDelay) return;

            // 재장전 처리 — 진행 중이면 종료 시점까지 대기, 종료 시 탄창 보충.
            if (_isReloading)
            {
                if (now < _reloadEndTime) return;
                _ammoLeft = Mathf.Max(1, magazineSize);
                _isReloading = false;
                Debug.Log($"[{gameObject.name}] 재장전 완료 — 탄창 {_ammoLeft}/{magazineSize}");
            }

            if (now < _nextFireTime) return;

            // 탄창 비었으면 재장전 시작.
            if (_ammoLeft <= 0)
            {
                _isReloading = true;
                _reloadEndTime = now + Mathf.Max(0f, reloadDuration);
                Debug.Log($"[{gameObject.name}] 재장전 시작 ({reloadDuration:0.0}s)");
                return;
            }

            _nextFireTime = now + fireInterval;
            _ammoLeft--;
            FireProjectile();
        }

        // 인식·딜레이·발사 간격 로직은 변경하지 않고, 공격 방식만 즉시 데미지 → 투사체로 교체.
        private void FireProjectile()
        {
            Vector3 origin = muzzle != null
                ? muzzle.position
                : transform.position + Vector3.up * 0.8f;

            // 마지막 가시 위치를 향해 발사. 캐시가 없을 때만 현재 위치(폴백) 사용.
            Vector3 targetPos = _hasLastSeen ? _lastSeenPos : playerSlot.transform.position;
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

            // 발사한 적 자신의 콜라이더는 충돌 무시 — 총구가 자기 몸 안에서 시작해도 즉시 소멸하지 않도록.
            var selfColliders = GetComponentsInChildren<Collider>();
            projectile.Init(dir, playerSlot.transform, playerHealth, damage, projectileSpeed, selfColliders);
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
