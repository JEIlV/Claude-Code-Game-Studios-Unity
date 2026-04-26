using UnityEngine;

namespace Proto.FpsRail
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CoverSlotController : MonoBehaviour
    {
        [SerializeField] private CoverSlot currentSlot;
        [SerializeField] private float hiddenDip = 0.6f;
        [SerializeField] private float dipLerpSpeed = 8f;
        [SerializeField] private float switchDuration = 0.3f;

        private float _dip;
        private bool _hidden;
        private bool _followSlot = true;

        private bool _switching;
        private float _switchT;
        private CoverSlot _fromSlot;
        private CoverSlot _toSlot;

        public bool IsHidden => _hidden;
        public bool IsSwitching => _switching;
        public bool FollowEnabled => _followSlot;
        public CoverSlot CurrentSlot => currentSlot;

        public void SetHidden(bool hidden) => _hidden = hidden;
        public void PauseFollow() => _followSlot = false;
        public void ResumeFollow() => _followSlot = true;

        // 트윈 없이 즉시 currentSlot을 갈아끼움 — Rail 도착 후 사용.
        public void SetCurrentSlotImmediate(CoverSlot slot)
        {
            if (slot == null) return;
            currentSlot = slot;
            _switching = false;
            _switchT = 0f;
            _toSlot = null;
            _fromSlot = null;
        }

        public void SwitchTo(CoverSlot slot)
        {
            if (slot == null || slot == currentSlot || _switching) return;
            _fromSlot = currentSlot;
            _toSlot = slot;
            _switchT = 0f;
            _switching = true;
        }

        // direction: -1 = Q (현재 슬롯 기준 왼쪽 이웃), +1 = E (오른쪽 이웃)
        // 현재 슬롯의 right 축에 이웃 위치를 투영해 부호로 좌/우를 판정한다.
        public void SwitchToNeighbor(int direction)
        {
            if (currentSlot == null)
            {
                Debug.LogWarning("[CoverSlot] 전환 실패 — currentSlot 없음");
                return;
            }
            if (_switching) return;

            var neighbors = currentSlot.Neighbors;
            if (neighbors == null || neighbors.Count == 0)
            {
                Debug.LogWarning($"[CoverSlot] 전환 실패 — '{currentSlot.name}' 에 이웃 슬롯 없음");
                return;
            }

            Vector3 origin = currentSlot.transform.position;
            Vector3 rightAxis = currentSlot.transform.right;

            CoverSlot best = null;
            float minDistance = float.MaxValue;
            foreach (var n in neighbors)
            {
                if (n == null) continue;
                float dot = Vector3.Dot(rightAxis, n.transform.position - origin);
                float signedScore = direction * dot; // E(+1)·우측 → +, Q(-1)·좌측 → +
                
                // 올바른 방향(signedScore > 0.1f)에 있는 이웃 중 가장 가까운 것 선택
                if (signedScore > 0.1f && signedScore < minDistance)
                {
                    minDistance = signedScore;
                    best = n;
                }
            }
            if (best == null)
            {
                string side = direction < 0 ? "왼쪽" : "오른쪽";
                Debug.LogWarning($"[CoverSlot] 전환 실패 — '{currentSlot.name}' 의 {side} 이웃 없음");
                return;
            }
            SwitchTo(best);
        }

        private void LateUpdate()
        {
            if (!_followSlot) return;

            // 플레이어 행동(엄폐 dip, 슬롯 전환)은 슬로우모션 영향 X — unscaledDeltaTime 사용.
            float dt = Time.unscaledDeltaTime;

            float dipTarget = _hidden ? hiddenDip : 0f;
            _dip = Mathf.Lerp(_dip, dipTarget, dt * dipLerpSpeed);

            if (_switching && _toSlot != null)
            {
                _switchT += dt / Mathf.Max(0.0001f, switchDuration);
                float raw = Mathf.Clamp01(_switchT);
                float t = Mathf.SmoothStep(0f, 1f, raw);

                Vector3 fromPos = _fromSlot != null ? _fromSlot.CameraPosition : transform.position;
                Quaternion fromRot = _fromSlot != null ? _fromSlot.CameraRotation : transform.rotation;
                Vector3 toPos = _toSlot.CameraPosition;
                Quaternion toRot = _toSlot.CameraRotation;

                // 이동 방향(수평)을 보는 회전 — 전반부에 이쪽으로 돌렸다가 후반부에 toRot 으로 복귀.
                Vector3 travelDir = toPos - fromPos;
                travelDir.y = 0f;
                Quaternion travelRot = travelDir.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation(travelDir.normalized, Vector3.up)
                    : fromRot;

                Quaternion rot;
                if (raw < 0.5f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, raw / 0.5f);
                    rot = Quaternion.Slerp(fromRot, travelRot, u);
                }
                else
                {
                    float u = Mathf.SmoothStep(0f, 1f, (raw - 0.5f) / 0.5f);
                    rot = Quaternion.Slerp(travelRot, toRot, u);
                }

                transform.position = Vector3.Lerp(fromPos, toPos, t) + Vector3.down * _dip;
                transform.rotation = rot;

                if (_switchT >= 1f)
                {
                    currentSlot = _toSlot;
                    _switching = false;
                    _toSlot = null;
                    _fromSlot = null;
                    Debug.Log($"[CoverSlot] 이동 완료 → {currentSlot.name}");
                }
                return;
            }

            if (currentSlot == null) return;
            transform.position = currentSlot.CameraPosition + Vector3.down * _dip;
            transform.rotation = currentSlot.CameraRotation;
        }
    }
}
