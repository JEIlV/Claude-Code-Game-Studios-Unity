using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적이 인스펙터에 지정된 웨이포인트(Transform 리스트) 를 따라 이동.
    /// 씬에 빈 GameObject 를 만들어 waypoints 슬롯에 드래그하면 경로가 됩니다.
    /// Once 모드 + moverToEnableOnComplete 를 함께 쓰면 경로 도착 후 RailEnemyMover 가 자동 활성화됩니다.
    /// </summary>
    public class RailEnemyPathMover : MonoBehaviour
    {
        public enum PathLoopMode
        {
            Loop,      // 끝 포인트에서 첫 포인트로 순환 이동
            PingPong,  // 왕복 (끝에서 역방향으로)
            Once       // 마지막 포인트에 도달하면 정지
        }

        [Header("Path")]
        [Tooltip("이동할 경로 포인트 목록. 씬에 빈 GameObject 를 만들어 순서대로 드래그.")]
        [SerializeField] private List<Transform> waypoints = new();

        [Tooltip("경로 순회 방식.")]
        [SerializeField] private PathLoopMode loopMode = PathLoopMode.Loop;

        [Header("Movement")]
        [Tooltip("이동 속도 (units/sec).")]
        [SerializeField] private float moveSpeed = 2f;

        [Tooltip("이 거리 이내면 포인트에 도달한 것으로 간주하고 다음 포인트로 진행.")]
        [SerializeField] private float arriveThreshold = 0.05f;

        [Tooltip("이동 방향으로 자연스럽게 회전 (Y 축 기준). 끄면 회전 그대로 유지.")]
        [SerializeField] private bool faceMoveDirection = false;

        [Tooltip("회전 속도 — faceMoveDirection 활성 시 사용.")]
        [SerializeField] private float turnSpeed = 10f;

        [Header("Completion (Once 모드 전용)")]
        [Tooltip("경로 완료 시 자동으로 활성화할 RailEnemyMover. 비워두면 자동 활성화 없이 이벤트만 발화.")]
        [SerializeField] private RailEnemyMover moverToEnableOnComplete;

        [Tooltip("Awake 시 위 mover 를 강제로 비활성화 — 두 mover 가 동시에 동작해 위치가 충돌하는 사고 방지.")]
        [SerializeField] private bool disableLinkedMoverOnAwake = true;

        [Tooltip("경로 완료 시 추가로 발화할 이벤트 (애니메이션·사운드·HUD 갱신 등 후속 처리).")]
        public UnityEvent OnPathCompleted;

        private int _index;
        private int _direction = 1; // PingPong 용 진행 방향
        private bool _stopped;
        private bool _completed;

        private void Awake()
        {
            if (disableLinkedMoverOnAwake && moverToEnableOnComplete != null)
            {
                // 시퀀스 시작 — 핑퐁 mover 는 PathMover 가 끝낼 때까지 멈춰 있어야 함.
                moverToEnableOnComplete.enabled = false;
            }

            if (moverToEnableOnComplete != null && loopMode != PathLoopMode.Once)
            {
                Debug.LogWarning($"[{name}] RailEnemyPathMover: moverToEnableOnComplete 가 연결됐지만 loopMode 가 Once 가 아닙니다 — 경로가 끝나지 않으니 활성화 이벤트도 발화되지 않습니다.");
            }
        }

        private void Update()
        {
            if (_stopped) return;
            if (moveSpeed <= 0f) return;
            if (waypoints == null || waypoints.Count == 0) return;
            if (_index < 0 || _index >= waypoints.Count) return;

            Transform target = waypoints[_index];
            if (target == null) { Advance(); return; }

            Vector3 to = target.position;
            Vector3 delta = to - transform.position;
            float dist = delta.magnitude;
            float step = moveSpeed * Time.deltaTime;

            // 도달 — 다음 포인트로 즉시 전환 (남은 step 손실은 프로토 단계에서 무시).
            if (dist <= arriveThreshold || dist <= step)
            {
                transform.position = to;
                Advance();
                return;
            }

            Vector3 dir = delta / dist;
            transform.position += dir * step;

            if (faceMoveDirection)
            {
                Vector3 flat = dir;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        Quaternion.LookRotation(flat.normalized, Vector3.up),
                        turnSpeed * Time.deltaTime);
                }
            }
        }

        private void Advance()
        {
            switch (loopMode)
            {
                case PathLoopMode.Loop:
                    _index = (_index + 1) % waypoints.Count;
                    break;

                case PathLoopMode.PingPong:
                    if (waypoints.Count <= 1) { _index = 0; return; }
                    _index += _direction;
                    if (_index >= waypoints.Count)
                    {
                        _index = waypoints.Count - 2;
                        _direction = -1;
                    }
                    else if (_index < 0)
                    {
                        _index = 1;
                        _direction = 1;
                    }
                    break;

                case PathLoopMode.Once:
                    if (_index < waypoints.Count - 1)
                    {
                        _index++;
                    }
                    else
                    {
                        _stopped = true;
                        FireCompletion();
                    }
                    break;
            }
        }

        private void FireCompletion()
        {
            if (_completed) return;
            _completed = true;

            if (moverToEnableOnComplete != null)
            {
                // 활성화 직후 mover.OnEnable() 이 _origin 을 현재 위치(=경로 도착 지점) 로 다시 잡아준다.
                moverToEnableOnComplete.enabled = true;
            }

            OnPathCompleted?.Invoke();

            // 이후 Update 는 의미 없음 — 컴포넌트 자체 비활성화로 cost 0.
            enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null || waypoints.Count == 0) return;

            Gizmos.color = new Color(0.3f, 0.9f, 0.5f, 0.9f);
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawWireSphere(waypoints[i].position, 0.18f);

                if (i + 1 < waypoints.Count && waypoints[i + 1] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                }
            }

            // Loop 모드일 때 마지막 → 첫 포인트 연결 라인을 흐리게.
            if (loopMode == PathLoopMode.Loop && waypoints.Count > 1)
            {
                Transform first = waypoints[0];
                Transform last = waypoints[waypoints.Count - 1];
                if (first != null && last != null)
                {
                    Gizmos.color = new Color(0.3f, 0.9f, 0.5f, 0.4f);
                    Gizmos.DrawLine(last.position, first.position);
                }
            }
        }
    }
}
