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

        public void Init(Vector3 direction, Transform targetTracker, FpsHealth targetHealth, int damage, float? overrideSpeed = null)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _targetTracker = targetTracker;
            _targetHealth = targetHealth;
            _damage = damage;
            _spawnTime = Time.time;
            if (overrideSpeed.HasValue) speed = overrideSpeed.Value;

            transform.rotation = Quaternion.LookRotation(_direction);
        }

        private void Update()
        {
            if (_consumed) return;

            transform.position += _direction * (speed * Time.deltaTime);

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

            if (Time.time - _spawnTime >= maxLifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
