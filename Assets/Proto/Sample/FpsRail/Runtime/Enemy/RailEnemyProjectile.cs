using UnityEngine;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적이 발사하는 단순 직선 투사체. 발사 시점의 방향으로 직진.
    /// 플레이어 위치 근처(hitRadius)에 도달하면 데미지 적용 후 자동 소멸.
    /// 수명(maxLifetime) 이 지나면 미명중이라도 자동 소멸.
    /// </summary>
    public class RailEnemyProjectile : MonoBehaviour
    {
        [Header("Flight")]
        [SerializeField] private float speed = 12f;
        [SerializeField] private float maxLifetime = 5f;
        [SerializeField] private float hitRadius = 0.5f;

        private Vector3 _direction;
        private Transform _targetTracker;
        private FpsHealth _targetHealth;
        private int _damage;
        private float _spawnTime;
        private bool _consumed;
        private Collider[] _ignored;

        public void Init(Vector3 direction, Transform targetTracker, FpsHealth targetHealth, int damage, float? overrideSpeed = null, Collider[] ignoredColliders = null)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _targetTracker = targetTracker;
            _targetHealth = targetHealth;
            _damage = damage;
            _spawnTime = Time.time;
            _ignored = ignoredColliders;
            if (overrideSpeed.HasValue) speed = overrideSpeed.Value;

            transform.rotation = Quaternion.LookRotation(_direction);
        }

        private void Update()
        {
            if (_consumed) return;

            float step = speed * Time.deltaTime;

            // 1) 월드 충돌 검사 — 이번 프레임 이동 거리 만큼 직진 경로에 다른 오브젝트가 있으면 즉시 소멸.
            if (step > 0f && Physics.Raycast(transform.position, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!IsIgnored(hit.collider))
                {
                    // 플레이어 콜라이더에 직접 맞은 경우엔 데미지 적용.
                    var fh = hit.collider.GetComponentInParent<FpsHealth>();
                    if (fh != null && !fh.IsDead)
                    {
                        fh.TakeDamage(_damage);
                    }

                    transform.position = hit.point;
                    _consumed = true;
                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += _direction * step;

            // 2) 카메라(슬롯) 위치 근접 체크 — 플레이어 시점에 콜라이더가 없을 때를 위한 보조 명중 판정.
            if (_targetHealth != null && !_targetHealth.IsDead && _targetTracker != null)
            {
                float distSq = (_targetTracker.position - transform.position).sqrMagnitude;
                if (distSq <= hitRadius * hitRadius)
                {
                    _targetHealth.TakeDamage(_damage);
                    _consumed = true;
                    Destroy(gameObject);
                    return;
                }
            }

            // 3) 수명 초과 시 소멸.
            if (Time.time - _spawnTime >= maxLifetime)
            {
                Destroy(gameObject);
            }
        }

        private bool IsIgnored(Collider c)
        {
            if (_ignored == null) return false;
            for (int i = 0; i < _ignored.Length; i++)
            {
                if (_ignored[i] == c) return true;
            }
            return false;
        }
    }
}
