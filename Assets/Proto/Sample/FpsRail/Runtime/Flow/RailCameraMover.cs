using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailCameraMover : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private float moveDuration = 2f;
        [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public UnityEvent OnArrive;

        private bool _moving;
        private float _t;
        private Vector3 _fromPos;
        private Quaternion _fromRot;
        private Vector3 _toPos;
        private Quaternion _toRot;

        public bool IsMoving => _moving;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = GetComponent<UnityEngine.Camera>();
            if (targetCamera == null) targetCamera = UnityEngine.Camera.main;
        }

        public void MoveTo(Vector3 toPos, Quaternion toRot)
        {
            if (targetCamera == null)
            {
                Debug.LogWarning("[RailCameraMover] targetCamera 없음 — 이동 취소");
                return;
            }
            _fromPos = targetCamera.transform.position;
            _fromRot = targetCamera.transform.rotation;
            _toPos = toPos;
            _toRot = toRot;
            _t = 0f;
            _moving = true;
            Debug.Log($"[RailCameraMover] 이동 시작 → {toPos}");
        }

        private void Update()
        {
            if (!_moving || targetCamera == null) return;

            // 룸 간 카메라 이동도 플레이어 시점 — 슬로우모션 영향 X.
            _t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, moveDuration);
            float k = curve.Evaluate(Mathf.Clamp01(_t));

            targetCamera.transform.position = Vector3.Lerp(_fromPos, _toPos, k);
            targetCamera.transform.rotation = Quaternion.Slerp(_fromRot, _toRot, k);

            if (_t >= 1f)
            {
                _moving = false;
                Debug.Log("[RailCameraMover] 이동 완료");
                OnArrive?.Invoke();
            }
        }
    }
}
