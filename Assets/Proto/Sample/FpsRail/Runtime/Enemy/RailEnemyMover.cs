using UnityEngine;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적을 자신의 시작 위치 기준으로 좌·우(로컬 right 축)로 핑퐁 이동시킴.
    /// 인스펙터에서 moveSpeed(units/sec) 와 moveDistance(편도 진폭, 단위) 를 직접 조정.
    /// </summary>
    public class RailEnemyMover : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("이동 속도 (units/sec)")]
        [SerializeField] private float moveSpeed = 2f;

        [Tooltip("시작 위치 기준 편도 진폭 (units). 0 이면 정지.")]
        [SerializeField] private float moveDistance = 3f;

        [Tooltip("로컬 right 축으로 이동. 끄면 로컬 forward 축으로 이동.")]
        [SerializeField] private bool useLocalRightAxis = true;

        private Vector3 _origin;
        private Vector3 _axisLocalDir;
        private float _phase;

        private void Awake()
        {
            _origin = transform.position;
            _axisLocalDir = useLocalRightAxis ? Vector3.right : Vector3.forward;
        }

        private void OnEnable()
        {
            _origin = transform.position;
        }

        private void Update()
        {
            if (moveDistance <= 0f || moveSpeed <= 0f) return;

            // 핑퐁 — 누적 이동거리(_phase)를 [0, 2*distance] 사이로 접고 [-distance, +distance] 로 매핑.
            _phase += moveSpeed * Time.deltaTime;
            float pp = Mathf.PingPong(_phase, moveDistance * 2f) - moveDistance;

            Vector3 worldAxis = transform.parent != null
                ? transform.parent.TransformDirection(_axisLocalDir)
                : _axisLocalDir;

            transform.position = _origin + worldAxis * pp;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = Application.isPlaying ? _origin : transform.position;
            Vector3 worldAxis = transform.parent != null
                ? transform.parent.TransformDirection(useLocalRightAxis ? Vector3.right : Vector3.forward)
                : (useLocalRightAxis ? Vector3.right : Vector3.forward);

            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.9f);
            Gizmos.DrawLine(origin - worldAxis * moveDistance, origin + worldAxis * moveDistance);
            Gizmos.DrawWireSphere(origin - worldAxis * moveDistance, 0.12f);
            Gizmos.DrawWireSphere(origin + worldAxis * moveDistance, 0.12f);
        }
    }
}
