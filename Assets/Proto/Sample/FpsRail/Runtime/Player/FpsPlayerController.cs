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

        private void Update()
        {
            if (playerHealth != null && playerHealth.IsDead) return;

            if (slotController == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            bool spaceHeld = kb.spaceKey.isPressed;
            slotController.SetHidden(spaceHeld);

            // Hidden(엄폐), 슬롯 전환 중(Q/E), 또는 방 간 카메라 이동 중에는 전투 잠금
            bool combatLocked = spaceHeld || slotController.IsSwitching || !slotController.FollowEnabled;

            // 사격 — 좌클릭 (전투 잠금 시 무시)
            if (!combatLocked && weapon != null && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                weapon.TryFire();
            }

            // 자율 재장전 — R (슬롯 전환 중에도 가능, 단 Hidden 중에는 자유)
            if (kb.rKey.wasPressedThisFrame && weapon != null)
            {
                weapon.TryManualReload();
            }

            // 슬롯 전환 — Q/E (전환 중 입력 무시)
            if (!slotController.IsSwitching)
            {
                if (kb.qKey.wasPressedThisFrame) slotController.SwitchToNeighbor(-1);
                else if (kb.eKey.wasPressedThisFrame) slotController.SwitchToNeighbor(+1);
            }
        }
    }
}
