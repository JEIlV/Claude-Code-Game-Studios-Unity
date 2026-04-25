using UnityEngine;
using UnityEngine.InputSystem;

namespace Proto.FpsRail
{
    public class SlowMoController : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float maxGauge = 100f;
        [SerializeField] private float consumePerSec = 30f;
        [SerializeField] private float recoverPerSec = 10f;
        [SerializeField] private float slowMoScale = 0.3f; // 인스펙터 수정 가능 배속

        private float _currentGauge;
        private bool _isActive;

        public float CurrentGauge => _currentGauge;
        public float MaxGauge => maxGauge;
        public bool IsActive => _isActive;

        private void Awake()
        {
            _currentGauge = maxGauge;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Shift 입력은 토글 — 누른 프레임에만 상태 전환.
            bool togglePressed =
                (kb.leftShiftKey != null && kb.leftShiftKey.wasPressedThisFrame) ||
                (kb.rightShiftKey != null && kb.rightShiftKey.wasPressedThisFrame);

            if (togglePressed)
            {
                if (_isActive) Deactivate();
                else if (_currentGauge > 0f) Activate();
            }

            if (_isActive)
            {
                // unscaledDeltaTime — 슬로우모션 중에도 실시간 기준으로 게이지 소모.
                _currentGauge -= consumePerSec * Time.unscaledDeltaTime;
                if (_currentGauge <= 0f)
                {
                    _currentGauge = 0f;
                    Deactivate();
                }
            }
            else
            {
                if (_currentGauge < maxGauge)
                {
                    _currentGauge += recoverPerSec * Time.unscaledDeltaTime;
                    if (_currentGauge > maxGauge) _currentGauge = maxGauge;
                }
            }
        }

        private void Activate()
        {
            if (_isActive) return;
            _isActive = true;
            if (Time.timeScale > 0f) Time.timeScale = slowMoScale;
        }

        private void Deactivate()
        {
            if (!_isActive) return;
            _isActive = false;
            if (Time.timeScale > 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private void OnDisable()
        {
            if (_isActive)
            {
                Deactivate();
            }
        }
    }
}
