using UnityEngine;

namespace Proto.FpsRail
{
    /// <summary>
    /// 플레이어가 발사하는 단순 직선 투사체.
    /// - 매 프레임 raycast 로 이동 경로 충돌 검사 → 어떤 오브젝트에 맞아도 즉시 소멸.
    /// - IDamageable(적) 명중 시에만 데미지 적용 + Debug.Log 출력.
    /// - 일반 월드(벽/엄폐물 등) 명중 시엔 조용히 소멸.
    /// </summary>
    public class FpsPlayerProjectile : MonoBehaviour
    {
        [Header("Flight")]
        [SerializeField] private float speed = 40f;
        [SerializeField] private float maxLifetime = 5f;

        private Vector3 _direction;
        private int _damage;
        private float _spawnTime;
        private bool _consumed;
        private Collider[] _ignored;

        public void Init(Vector3 direction, int damage, float? overrideSpeed = null, Collider[] ignoredColliders = null)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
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

            if (step > 0f && Physics.Raycast(transform.position, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!IsIgnored(hit.collider))
                {
                    var dmg = hit.collider.GetComponentInParent<IDamageable>();
                    if (dmg != null)
                    {
                        dmg.TakeDamage(_damage);
                        Debug.Log($"[Player] 적 명중 → {hit.collider.name} ({_damage} 데미지)");
                    }

                    transform.position = hit.point;
                    _consumed = true;
                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += _direction * step;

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
