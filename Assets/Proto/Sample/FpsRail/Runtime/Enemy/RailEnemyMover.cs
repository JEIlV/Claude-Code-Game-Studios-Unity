using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적 이동 통합 컴포넌트.
    ///   • Pingpong 모드 — 시작 위치 기준 좌우 핑퐁
    ///   • Path 모드     — 웨이포인트 순회 (Loop / PingPong / Once)
    ///   • Path + Once 종료 시 onPathCompleteSwitchTo 모드로 자동 전환 가능
    ///     (예: "지정 경로로 진입 → 도착 후 그 자리에서 좌우 핑퐁" 시퀀스)
    /// 모드 전환은 SwitchTo() 또는 인스펙터에서 mode 변경 후 컴포넌트 재활성화로 처리.
    /// </summary>
    public class RailEnemyMover : MonoBehaviour
    {
        public enum MoveMode { None, Pingpong, Path }
        public enum PathLoopMode { Loop, PingPong, Once }

        [Header("Mode")]
        [SerializeField] private MoveMode mode = MoveMode.Pingpong;

        [Tooltip("Path + Once 완료 시 자동 전환할 모드. None 이면 정지. (Pingpong 추천)")]
        [SerializeField] private MoveMode onPathCompleteSwitchTo = MoveMode.None;

        [Header("Movement")]
        [Tooltip("이동 속도 (units/sec) — 모든 모드 공통.")]
        [SerializeField] private float moveSpeed = 2f;

        [Header("Pingpong")]
        [Tooltip("시작 위치 기준 편도 진폭 (units). 0 이면 정지.")]
        [SerializeField] private float moveDistance = 3f;

        [Tooltip("로컬 right 축으로 이동. 끄면 로컬 forward 축으로 이동.")]
        [SerializeField] private bool useLocalRightAxis = true;

        [Header("Path")]
        [Tooltip("이동할 경로 포인트 목록. 씬에 빈 GameObject 를 만들어 순서대로 드래그.")]
        [SerializeField] private List<Transform> waypoints = new();

        [Tooltip("경로 순회 방식.")]
        [SerializeField] private PathLoopMode loopMode = PathLoopMode.Loop;

        [Tooltip("이 거리 이내면 포인트에 도달한 것으로 간주.")]
        [SerializeField] private float arriveThreshold = 0.05f;

        [Tooltip("이동 방향으로 자연스럽게 회전 (Y축 기준).")]
        [SerializeField] private bool faceMoveDirection = false;

        [Tooltip("회전 속도 — faceMoveDirection 활성 시 사용.")]
        [SerializeField] private float turnSpeed = 10f;

        [Header("Events")]
        [Tooltip("Path + Once 완료 시 발화. 자동 전환과 별개로 후속 처리(사운드·HUD 등) 연결용.")]
        public UnityEvent OnPathCompleted;

        // --- Pingpong 내부 상태 ---
        private Vector3 _ppOrigin;
        private Vector3 _ppWorldAxis;
        private float _ppPhase;

        // --- Path 내부 상태 ---
        private int _pathIndex;
        private int _pathDir = 1;
        private bool _pathCompleted;

        public MoveMode Mode => mode;
        public bool PathCompleted => _pathCompleted;

        /// <summary>외부에서 모드를 변경하고 즉시 그 모드로 초기화. 현재 위치를 새 기준점으로 사용.</summary>
        public void SwitchTo(MoveMode newMode)
        {
            mode = newMode;
            ResetForCurrentMode();
        }

        private void OnEnable()
        {
            // 컴포넌트 활성화 시점의 현재 위치를 기준으로 모드 상태 재초기화.
            ResetForCurrentMode();
        }

        private void ResetForCurrentMode()
        {
            switch (mode)
            {
                case MoveMode.Pingpong:
                    _ppOrigin = transform.position;
                    Vector3 localDir = useLocalRightAxis ? Vector3.right : Vector3.forward;
                    _ppWorldAxis = transform.parent != null
                        ? transform.parent.TransformDirection(localDir)
                        : localDir;
                    // 현재 위치에서 시작해 좌우 대칭으로 흔들리도록 위상을 moveDistance 로 오프셋.
                    // (Mathf.PingPong(d, 2d) = d → pp = 0 → position = origin)
                    _ppPhase = moveDistance;
                    break;

                case MoveMode.Path:
                    _pathIndex = 0;
                    _pathDir = 1;
                    _pathCompleted = false;
                    break;
            }
        }

        private void Update()
        {
            if (moveSpeed <= 0f) return;

            switch (mode)
            {
                case MoveMode.Pingpong: TickPingpong(); break;
                case MoveMode.Path:     TickPath();     break;
            }
        }

        private void TickPingpong()
        {
            if (moveDistance <= 0f) return;

            _ppPhase += moveSpeed * Time.deltaTime;
            float pp = Mathf.PingPong(_ppPhase, moveDistance * 2f) - moveDistance;
            transform.position = _ppOrigin + _ppWorldAxis * pp;
        }

        private void TickPath()
        {
            if (_pathCompleted) return;

            int count = waypoints?.Count ?? 0;
            if (count == 0) return;
            if (_pathIndex < 0 || _pathIndex >= count) return;

            Transform target = waypoints[_pathIndex];
            if (target == null) { AdvancePath(); return; }

            Vector3 to = target.position;
            Vector3 delta = to - transform.position;
            float dist = delta.magnitude;
            float step = moveSpeed * Time.deltaTime;

            if (dist <= arriveThreshold || dist <= step)
            {
                transform.position = to;
                AdvancePath();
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

        private void AdvancePath()
        {
            int count = waypoints.Count;

            switch (loopMode)
            {
                case PathLoopMode.Loop:
                    _pathIndex = (_pathIndex + 1) % count;
                    break;

                case PathLoopMode.PingPong:
                    if (count <= 1) { _pathIndex = 0; return; }
                    _pathIndex += _pathDir;
                    if (_pathIndex >= count)
                    {
                        _pathIndex = count - 2;
                        _pathDir = -1;
                    }
                    else if (_pathIndex < 0)
                    {
                        _pathIndex = 1;
                        _pathDir = 1;
                    }
                    break;

                case PathLoopMode.Once:
                    if (_pathIndex < count - 1)
                    {
                        _pathIndex++;
                    }
                    else
                    {
                        FirePathCompletion();
                    }
                    break;
            }
        }

        private void FirePathCompletion()
        {
            if (_pathCompleted) return;
            _pathCompleted = true;

            OnPathCompleted?.Invoke();

            // 자동 모드 전환 — None 또는 Path 면 무시 (Path → Path 자기참조 방지).
            if (onPathCompleteSwitchTo != MoveMode.None && onPathCompleteSwitchTo != MoveMode.Path)
            {
                SwitchTo(onPathCompleteSwitchTo);
            }
            // None 이면 _pathCompleted 가드로 TickPath 가 즉시 return → 정지.
        }

        private void OnDrawGizmosSelected()
        {
            // Pingpong 라인 — 현재 모드가 Pingpong 이거나, 완료 후 Pingpong 으로 전환되는 시퀀스일 때 표시.
            if (mode == MoveMode.Pingpong || onPathCompleteSwitchTo == MoveMode.Pingpong)
            {
                Vector3 origin;
                Vector3 axis;
                if (Application.isPlaying && mode == MoveMode.Pingpong)
                {
                    origin = _ppOrigin;
                    axis = _ppWorldAxis;
                }
                else
                {
                    Vector3 localDir = useLocalRightAxis ? Vector3.right : Vector3.forward;
                    origin = transform.position;
                    axis = transform.parent != null
                        ? transform.parent.TransformDirection(localDir)
                        : localDir;
                }

                Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.9f);
                Gizmos.DrawLine(origin - axis * moveDistance, origin + axis * moveDistance);
                Gizmos.DrawWireSphere(origin - axis * moveDistance, 0.12f);
                Gizmos.DrawWireSphere(origin + axis * moveDistance, 0.12f);
            }

            // Path 라인 — 경로 모드일 때만 그리기.
            if (mode == MoveMode.Path && waypoints != null && waypoints.Count > 0)
            {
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
}
