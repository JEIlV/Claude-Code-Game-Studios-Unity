using UnityEngine;

namespace Proto.FpsRail
{
    public class FpsHud : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private FpsWeaponHitscan weapon;
        [SerializeField] private RailFlowController flowController;
        [SerializeField] private RailRoom room;

        [Header("Layout")]
        [SerializeField] private int margin = 24;
        [SerializeField] private int boxWidth = 280;
        [SerializeField] private int boxHeight = 50;
        [SerializeField] private int fontSize = 28;
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private Color shadowColor = new(0f, 0f, 0f, 0.6f);

        private GUIStyle _styleRight;
        private GUIStyle _styleShadow;

        private void Awake()
        {
            if (weapon == null) weapon = FindFirstObjectByType<FpsWeaponHitscan>();
            if (flowController == null) flowController = FindFirstObjectByType<RailFlowController>();
            if (room == null && flowController == null) room = FindFirstObjectByType<RailRoom>();
        }

        private void EnsureStyles()
        {
            if (_styleRight == null)
            {
                _styleRight = new GUIStyle(GUI.skin.label)
                {
                    fontSize = fontSize,
                    alignment = TextAnchor.UpperRight,
                    fontStyle = FontStyle.Bold,
                };
                _styleRight.normal.textColor = textColor;

                _styleShadow = new GUIStyle(_styleRight);
                _styleShadow.normal.textColor = shadowColor;
            }
        }

        private void DrawWithShadow(Rect rect, string text)
        {
            Rect shadow = new(rect.x + 2, rect.y + 2, rect.width, rect.height);
            GUI.Label(shadow, text, _styleShadow);
            GUI.Label(rect, text, _styleRight);
        }

        private void OnGUI()
        {
            EnsureStyles();

            // 현재 진행 중인 룸 갱신
            if (flowController != null && flowController.CurrentRoom != null)
            {
                room = flowController.CurrentRoom;
            }

            // 우측 상단 — 남은 적 수
            if (room != null)
            {
                Rect topRight = new(Screen.width - boxWidth - margin, margin, boxWidth, boxHeight);
                DrawWithShadow(topRight, $"남은 적 : {room.RemainingCount}");
            }

            // 우측 하단 — 탄창 N / N
            if (weapon != null)
            {
                Rect bottomRight = new(Screen.width - boxWidth - margin, Screen.height - boxHeight - margin, boxWidth, boxHeight);
                string ammoText = weapon.IsReloading
                    ? $"-- / {weapon.MagazineSize}"
                    : $"{weapon.CurrentAmmo} / {weapon.MagazineSize}";
                DrawWithShadow(bottomRight, ammoText);
            }
        }
    }
}
