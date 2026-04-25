using UnityEngine;
using UnityEngine.InputSystem;

namespace Proto.FpsRail
{
    public class FpsPlayerController : MonoBehaviour
    {
        [SerializeField] private CoverSlotController slotController;

        private void Reset()
        {
            slotController = GetComponent<CoverSlotController>();
        }

        private void Update()
        {
            if (slotController == null || Keyboard.current == null) return;

            bool spaceHeld = Keyboard.current.spaceKey.isPressed;
            slotController.SetHidden(spaceHeld);
        }
    }
}
