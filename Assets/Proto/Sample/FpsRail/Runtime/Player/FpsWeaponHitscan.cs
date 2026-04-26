using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class FpsWeaponHitscan : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private UnityEngine.Camera shooterCamera;
        [SerializeField] private FpsAimCursor cursor;

        [Header("Magazine")]
        [SerializeField] private int magazineSize = 11;
        [SerializeField] private int currentAmmo;
        [SerializeField] private float fireCooldown = 0.3f;
        [SerializeField] private float reloadDuration = 1.5f;

        [Header("Damage")]
        [SerializeField] private int damage = 15;

        [Header("Projectile")]
        [Tooltip("발사할 투사체 프리팹(FpsPlayerProjectile 포함). 비워두면 런타임에 기본 시안색 구체 자동 생성.")]
        [SerializeField] private GameObject projectilePrefab;
        [Tooltip("투사체 비행 속도 (units/sec). 인스펙터에서 자유롭게 조절 가능.")]
        [SerializeField] private float projectileSpeed = 40f;
        [Tooltip("카메라 위치에서 발사 방향으로 살짝 떨어진 곳에서 스폰 — 자기 자신 콜라이더와 즉시 충돌하지 않도록.")]
        [SerializeField] private float spawnForwardOffset = 0.5f;

        private float _nextFireTime;
        private bool _reloading;
        private float _reloadEndTime;

        public UnityEvent<int, int> OnAmmoChanged;
        public UnityEvent OnReloadStart;
        public UnityEvent OnReloadEnd;
        public UnityEvent OnFire;

        public int CurrentAmmo => currentAmmo;
        public int MagazineSize => magazineSize;
        public bool IsReloading => _reloading;

        private void Reset()
        {
            shooterCamera = GetComponent<UnityEngine.Camera>();
            cursor = GetComponent<FpsAimCursor>();
        }

        private void Awake()
        {
            currentAmmo = magazineSize;
            if (shooterCamera == null) shooterCamera = GetComponent<UnityEngine.Camera>();
            if (cursor == null) cursor = GetComponent<FpsAimCursor>();
        }

        private void Update()
        {
            if (_reloading && Time.unscaledTime >= _reloadEndTime)
            {
                _reloading = false;
                currentAmmo = magazineSize;
                OnAmmoChanged?.Invoke(currentAmmo, magazineSize);
                OnReloadEnd?.Invoke();
            }
        }

        public void TryFire()
        {
            if (_reloading) return;
            if (Time.unscaledTime < _nextFireTime) return;

            if (currentAmmo == 0)
            {
                StartReload();
                return;
            }

            currentAmmo--;
            _nextFireTime = Time.unscaledTime + fireCooldown;
            OnAmmoChanged?.Invoke(currentAmmo, magazineSize);
            OnFire?.Invoke();

            FireProjectile();

            if (currentAmmo == 0) StartReload();
        }

        public void TryManualReload()
        {
            if (_reloading) return;
            if (currentAmmo >= magazineSize) return;
            StartReload();
        }

        private void StartReload()
        {
            _reloading = true;
            _reloadEndTime = Time.unscaledTime + reloadDuration;
            OnReloadStart?.Invoke();
        }

        private void FireProjectile()
        {
            if (shooterCamera == null || cursor == null) return;

            // 카메라 위치에서 커서가 가리키는 방향으로 발사 — 기존 hitscan 의 조준 방식 그대로 보존.
            Vector2 screen = cursor.ScreenPosition;
            Ray ray = shooterCamera.ScreenPointToRay(screen);

            Vector3 origin = ray.origin + ray.direction * spawnForwardOffset;
            Vector3 dir = ray.direction;

            GameObject projObj;
            if (projectilePrefab != null)
            {
                projObj = Instantiate(projectilePrefab, origin, Quaternion.identity);
            }
            else
            {
                // 프리팹 미설정 시 — 시안색 0.15 단위 구체 자동 생성 (적 투사체 주황과 시각적으로 구분).
                projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projObj.name = "PlayerProjectile(Auto)";
                projObj.transform.position = origin;
                projObj.transform.localScale = Vector3.one * 0.15f;
                var col = projObj.GetComponent<Collider>();
                if (col != null) col.enabled = false; // 충돌은 컴포넌트 raycast 로 처리.
                var rend = projObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(0.4f, 0.85f, 1f);
            }

            var projectile = projObj.GetComponent<FpsPlayerProjectile>();
            if (projectile == null) projectile = projObj.AddComponent<FpsPlayerProjectile>();

            // 발사한 자기 자신(카메라/플레이어) 콜라이더는 무시 — 즉시 자폭 방지.
            var ignoredColliders = GetComponentsInChildren<Collider>();
            projectile.Init(dir, damage, projectileSpeed, ignoredColliders);
        }
    }
}
