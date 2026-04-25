using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Proto.FpsRail
{
    public class BranchPicker : MonoBehaviour
    {
        private bool _isActive;
        private List<RailRoom> _options;
        private Action<RailRoom> _onSelect;

        private float _previousTimeScale;
        private CursorLockMode _previousLockMode;
        private bool _previousCursorVisible;

        public void Show(List<RailRoom> options, Action<RailRoom> onSelect)
        {
            if (options == null || options.Count < 2) return;
            
            _options = options;
            _onSelect = onSelect;
            _isActive = true;

            // 시간 완전 정지
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            // 커서 잠금 해제
            _previousLockMode = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Debug.Log($"[BranchPicker] 갈림길 {options.Count}개 표시됨");
        }

        private void SelectOption(int index)
        {
            if (!_isActive || index < 0 || index >= _options.Count) return;

            var selected = _options[index];
            _isActive = false;

            // 상태 복구
            Time.timeScale = _previousTimeScale;
            Cursor.lockState = _previousLockMode;
            Cursor.visible = _previousCursorVisible;

            Debug.Log($"[BranchPicker] 경로 선택 완료: {selected.RoomId}");
            _onSelect?.Invoke(selected);
        }

        private void Update()
        {
            if (!_isActive) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // 숫자 키 입력 감지
            if (kb.digit1Key.wasPressedThisFrame) SelectOption(0);
            else if (kb.digit2Key.wasPressedThisFrame) SelectOption(1);
            else if (kb.digit3Key.wasPressedThisFrame) SelectOption(2);
            else if (kb.digit4Key.wasPressedThisFrame) SelectOption(3);
        }

        private void OnGUI()
        {
            if (!_isActive) return;

            int count = _options.Count;
            int btnWidth = 250;
            int btnHeight = 80;
            int spacing = 50;
            
            int totalWidth = (btnWidth * count) + (spacing * (count - 1));
            int startX = (Screen.width - totalWidth) / 2;
            int startY = (Screen.height - btnHeight) / 2;

            // 반투명 배경
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 42,
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(0, startY - 120, Screen.width, 60), "다음 경로를 선택하세요", titleStyle);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold
            };

            for (int i = 0; i < count; i++)
            {
                Rect rect = new Rect(startX + (btnWidth + spacing) * i, startY, btnWidth, btnHeight);
                string btnText = $"[{i + 1}] {_options[i].RoomId}";
                if (GUI.Button(rect, btnText, btnStyle))
                {
                    SelectOption(i);
                }
            }
        }
    }
}
