using System.Collections.Generic;
using UnityEngine;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적이 인스펙터에 지정된 웨이포인트(Transform 리스트) 를 따라 이동.
    /// 씬에 빈 GameObject 를 만들어 waypoints 슬롯에 드래그하면 경로가 됩니다.
    /// 좌우 핑퐁용 RailEnemyMover 와 동시에 부착하지 마세요.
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

        private int _index;
        private int _direction = 1; // PingPong 용 진행 방향
        private bool _stopped;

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
                    }
                    break;
            }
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
