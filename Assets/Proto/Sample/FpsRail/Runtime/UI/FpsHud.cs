using UnityEngine;
using UnityEngine.SceneManagement;

namespace Proto.FpsRail
{
    public class FpsHud : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private FpsWeaponHitscan weapon;
        [SerializeField] private RailFlowController flowController;
        [SerializeField] private RailRoom room;
        [SerializeField] private FpsHealth playerHealth;
        [SerializeField] private FpsPlayerController playerController;
        [SerializeField] private SlowMoController slowMo;

        [Header("Layout")]
        [SerializeField] private int margin = 24;
        [SerializeField] private int boxWidth = 280;
        [SerializeField] private int boxHeight = 50;
        [SerializeField] private int fontSize = 28;
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private Color shadowColor = new(0f, 0f, 0f, 0.6f);

        private GUIStyle _styleRight;
        private GUIStyle _styleShadow;
        private bool _isStageCleared = false;

        private void Awake()
        {
            if (weapon == null) weapon = FindFirstObjectByType<FpsWeaponHitscan>();
            if (flowController == null) flowController = FindFirstObjectByType<RailFlowController>();
            if (room == null && flowController == null) room = FindFirstObjectByType<RailRoom>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<FpsHealth>();
            if (playerController == null) playerController = FindFirstObjectByType<FpsPlayerController>();
            if (slowMo == null) slowMo = FindFirstObjectByType<SlowMoController>();

            if (flowController != null)
            {
                flowController.OnAllRoomsCleared.AddListener(() => 
                {
                    _isStageCleared = true;
                    Time.timeScale = 0f;
                    if (playerController != null) playerController.AddKeyboardLock();
                });
            }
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

            // 좌측 하단 — 플레이어 체력 바 & 게이지
            int barWidth = 300;
            int barHeight = 30;
            int barSpacing = 10;
            
            int slowMoY = Screen.height - barHeight - margin;
            int hpY = slowMoY - barHeight - barSpacing;

            if (playerHealth != null)
            {
                Rect hpBgRect = new Rect(margin, hpY, barWidth, barHeight);
                
                // 체력 바 배경
                Texture2D whiteTex = Texture2D.whiteTexture;
                GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
                GUI.DrawTexture(hpBgRect, whiteTex);

                // 체력 바 (녹색/빨간색)
                float hpRatio = Mathf.Clamp01((float)playerHealth.Current / playerHealth.Max);
                Rect fillRect = new Rect(hpBgRect.x, hpBgRect.y, hpBgRect.width * hpRatio, hpBgRect.height);
                GUI.color = Color.Lerp(Color.red, Color.green, hpRatio);
                if (hpRatio > 0) GUI.DrawTexture(fillRect, whiteTex);

                // 테두리 및 텍스트
                GUI.color = Color.white;
                GUI.Box(hpBgRect, ""); 
                
                GUIStyle hpStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20,
                    fontStyle = FontStyle.Bold
                };
                hpStyle.normal.textColor = Color.white;
                GUI.Label(hpBgRect, $"{playerHealth.Current} / {playerHealth.Max}", hpStyle);
            }

            // 슬로우모션 게이지 바
            if (slowMo != null)
            {
                Rect slowBgRect = new Rect(margin, slowMoY, barWidth, barHeight);
                Texture2D whiteTex = Texture2D.whiteTexture;
                
                GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
                GUI.DrawTexture(slowBgRect, whiteTex);

                float slowRatio = Mathf.Clamp01(slowMo.CurrentGauge / slowMo.MaxGauge);
                Rect slowFillRect = new Rect(slowBgRect.x, slowBgRect.y, slowBgRect.width * slowRatio, slowBgRect.height);
                
                // 파란색 계열
                GUI.color = new Color(0.2f, 0.6f, 1f, 1f);
                if (slowRatio > 0) GUI.DrawTexture(slowFillRect, whiteTex);

                GUI.color = Color.white;
                GUI.Box(slowBgRect, "");
                
                GUIStyle hpStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20,
                    fontStyle = FontStyle.Bold
                };
                hpStyle.normal.textColor = Color.white;
                GUI.Label(slowBgRect, $"{Mathf.CeilToInt(slowMo.CurrentGauge)} / {slowMo.MaxGauge}", hpStyle);
            }

            if (playerHealth != null)
            {

                // 사망 시 (게임 오버) 화면 중앙 팝업
                if (playerHealth.IsDead)
                {
                    // 마우스 커서 잠금 해제 (UI 클릭을 위해)
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;

                    int overWidth = 300;
                    int overHeight = 150;
                    Rect overRect = new Rect((Screen.width - overWidth) / 2, (Screen.height - overHeight) / 2, overWidth, overHeight);
                    
                    GUI.color = new Color(0, 0, 0, 0.8f);
                    GUI.DrawTexture(overRect, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Box(overRect, "");

                    GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 32,
                        fontStyle = FontStyle.Bold
                    };
                    titleStyle.normal.textColor = Color.red;

                    Rect titleRect = new Rect(overRect.x, overRect.y + 20, overRect.width, 50);
                    GUI.Label(titleRect, "GAME OVER", titleStyle);

                    Rect btnRect = new Rect(overRect.x + 50, overRect.y + 90, 200, 40);
                    if (GUI.Button(btnRect, "Restart"))
                    {
                        Time.timeScale = 1f;
                        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    }
                }
            }

            // 스테이지 클리어 팝업
            if (_isStageCleared)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                int overWidth = 400;
                int overHeight = 200;
                Rect overRect = new Rect((Screen.width - overWidth) / 2, (Screen.height - overHeight) / 2, overWidth, overHeight);
                
                GUI.color = new Color(0, 0, 0, 0.8f);
                GUI.DrawTexture(overRect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Box(overRect, "");

                GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 42,
                    fontStyle = FontStyle.Bold
                };
                titleStyle.normal.textColor = Color.yellow;

                Rect titleRect = new Rect(overRect.x, overRect.y + 30, overRect.width, 60);
                GUI.Label(titleRect, "STAGE CLEAR", titleStyle);

                Rect btnRect = new Rect(overRect.x + 100, overRect.y + 120, 200, 50);
                if (GUI.Button(btnRect, "Quit Game"))
                {
                    Time.timeScale = 1f;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            }
        }
    }
}
