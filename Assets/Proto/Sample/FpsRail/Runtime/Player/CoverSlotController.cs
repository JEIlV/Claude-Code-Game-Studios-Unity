using UnityEngine;

namespace Proto.FpsRail
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CoverSlotController : MonoBehaviour
    {
        [SerializeField] private CoverSlot currentSlot;
        [SerializeField] private float hiddenDip = 0.6f;
        [SerializeField] private float dipLerpSpeed = 8f;

        private float _dip;
        private bool _hidden;

        public bool IsHidden => _hidden;
        public CoverSlot CurrentSlot => currentSlot;

        public void SetHidden(bool hidden) => _hidden = hidden;

        public void SwitchTo(CoverSlot slot)
        {
            if (slot != null) currentSlot = slot;
        }

        private void LateUpdate()
        {
            if (currentSlot == null) return;

            float target = _hidden ? hiddenDip : 0f;
            _dip = Mathf.Lerp(_dip, target, Time.deltaTime * dipLerpSpeed);

            transform.position = currentSlot.CameraPosition + Vector3.down * _dip;
            transform.rotation = currentSlot.CameraRotation;
        }
    }
}
