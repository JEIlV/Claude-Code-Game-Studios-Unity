using UnityEngine;
using System.Collections;

namespace Proto.FpsRail
{
    /// <summary>
    /// 적 피격 시 매테리얼 색상을 일시적으로 붉게 변경하는 시각적 피드백 컴포넌트.
    /// RailEnemy와 완전히 분리되어 있어 컴포넌트를 삭제하거나 비활성화하여 언제든 제거할 수 있습니다.
    /// </summary>
    [RequireComponent(typeof(RailEnemy))]
    public class RailEnemyHitFlash : MonoBehaviour
    {
        [SerializeField] private Color flashColor = Color.red;
        [SerializeField] private float flashDuration = 0.1f;
        
        private RailEnemy _enemy;
        private Renderer[] _renderers;
        private Color[] _originalColors;
        private Coroutine _flashCoroutine;

        private void Awake()
        {
            _enemy = GetComponent<RailEnemy>();
            _renderers = GetComponentsInChildren<Renderer>();
            
            // 각 렌더러의 원래 색상 저장
            _originalColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].material.HasProperty("_Color"))
                {
                    _originalColors[i] = _renderers[i].material.color;
                }
                else
                {
                    _originalColors[i] = Color.white;
                }
            }

            // 적의 체력이 변경될 때(피격 이벤트) OnHitFlash 실행
            _enemy.OnHpChanged.AddListener(OnHpChanged);
        }

        private void OnHpChanged(int current, int max)
        {
            // 살아있는 상태에서 맞았을 때만
            if (current < max && current >= 0 && enabled) 
            {
                if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
                _flashCoroutine = StartCoroutine(FlashRoutine());
            }
        }

        private IEnumerator FlashRoutine()
        {
            // 빨간색으로 변경
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material.HasProperty("_Color"))
                {
                    _renderers[i].material.color = flashColor;
                }
            }

            // 지정된 시간 대기 (0.1초)
            yield return new WaitForSeconds(flashDuration);

            // 원래 색상으로 복구
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material.HasProperty("_Color"))
                {
                    _renderers[i].material.color = _originalColors[i];
                }
            }
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.OnHpChanged.RemoveListener(OnHpChanged);
            }
        }
    }
}
