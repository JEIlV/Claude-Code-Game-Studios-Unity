using UnityEngine;
using UnityEngine.InputSystem;

namespace Proto.FpsRail
{
    public class FpsAimCursor : MonoBehaviour
    {
        [SerializeField] private float cursorSize = 14f;
        [SerializeField] private Color cursorColor = new(1f, 0.4f, 0.4f, 0.9f);
        [SerializeField] private bool hideHardwareCursor = true;

        private Texture2D _tex;

        public Vector2 ScreenPosition
        {
            get
            {
                if (Mouse.current == null) return Vector2.zero;
                return Mouse.current.position.ReadValue();
            }
        }

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = !hideHardwareCursor;
        }

        private void OnGUI()
        {
            if (_tex == null)
            {
                _tex = new Texture2D(1, 1);
                _tex.SetPixel(0, 0, cursorColor);
                _tex.Apply();
            }

            Vector2 pos = ScreenPosition;
            float x = pos.x - cursorSize * 0.5f;
            float y = (Screen.height - pos.y) - cursorSize * 0.5f;
            GUI.DrawTexture(new Rect(x, y, cursorSize, cursorSize), _tex);
        }
    }
}
