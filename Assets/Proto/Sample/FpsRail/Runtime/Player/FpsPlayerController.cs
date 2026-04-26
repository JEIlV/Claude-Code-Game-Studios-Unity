using UnityEngine;
using UnityEngine.InputSystem;

namespace Proto.FpsRail
{
    public class FpsPlayerController : MonoBehaviour
    {
        [SerializeField] private CoverSlotController slotController;
        [SerializeField] private FpsWeaponHitscan weapon;
        [SerializeField] private FpsHealth playerHealth;

        private void Reset()
        {
            slotController = GetComponent<CoverSlotController>();
            weapon = GetComponent<FpsWeaponHitscan>();
            playerHealth = GetComponent<FpsHealth>();
        }

        private void Awake()
        {
            if (slotController == null) slotController = GetComponent<CoverSlotController>();
            if (weapon == null) weapon = GetComponent<FpsWeaponHitscan>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<FpsHealth>();
        }

        // 입력 잠금 관리 카운터 (예외 상황 및 타 시스템 제어용)
        private int _keyboardLockCount = 0;

        public void AddKeyboardLock() => _keyboardLockCount++;
        public void RemoveKeyboardLock() => _keyboardLockCount = Mathf.Max(0, _keyboardLockCount - 1);
        public bool IsKeyboardLocked => _keyboardLockCount > 0;

        // SPACE 토글 — 누른 프레임에만 상태 전환.
        private bool _coverToggle;

        private void Update()
        {
            if (playerHealth != null && playerHealth.IsDead) return;

            if (slotController == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // 키보드 입력은 잠기지 않았을 때만 처리 (마우스 입력은 허용)
            if (kb != null && !IsKeyboardLocked)
            {
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    _coverToggle = !_coverToggle;
                }

                // 자율 재장전 — R
                if (kb.rKey.wasPressedThisFrame && weapon != null)
                {
                    weapon.TryManualReload();
                }

                // 슬롯 전환 — Q/E
                if (!slotController.IsSwitching)
                {
                    if (kb.qKey.wasPressedThisFrame) slotController.SwitchToNeighbor(-1);
                    else if (kb.eKey.wasPressedThisFrame) slotController.SwitchToNeighbor(+1);
                }
            }

            slotController.SetHidden(_coverToggle);

            // 방 간 이동 중, 혹은 가만히 엄폐 중(이동 중이 아님)일 때만 전투 잠금
            bool combatLocked = !slotController.FollowEnabled || (_coverToggle && !slotController.IsSwitching);

            // 사격 — 좌클릭 (마우스 입력은 Lock의 영향을 직접 받지 않음)
            if (!combatLocked && weapon != null && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                weapon.TryFire();
            }
        }
    }
}
