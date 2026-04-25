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
        [SerializeField] private float maxRange = 100f;
        [SerializeField] private LayerMask hitMask = ~0;

        private float _nextFireTime;
        private bool _reloading;
        private float _reloadEndTime;

        public UnityEvent<int, int> OnAmmoChanged;
        public UnityEvent OnReloadStart;
        public UnityEvent OnReloadEnd;
        public UnityEvent OnFire;
        public UnityEvent<RaycastHit> OnHit;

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

            DoRaycast();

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

        private void DoRaycast()
        {
            if (shooterCamera == null || cursor == null) return;

            Vector2 screen = cursor.ScreenPosition;
            Ray ray = shooterCamera.ScreenPointToRay(screen);

            if (Physics.Raycast(ray, out RaycastHit hit, maxRange, hitMask, QueryTriggerInteraction.Ignore))
            {
                OnHit?.Invoke(hit);
                if (hit.collider.TryGetComponent<IDamageable>(out var dmg))
                {
                    dmg.TakeDamage(damage);
                }
            }
        }
    }
}
