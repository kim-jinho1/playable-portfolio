using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 워프의 별 줄무늬 · 화면 번쩍임 · 시야각 넓힘을 세기 값 두 개로 보여 주는 컴포넌트입니다.
    /// 줄무늬는 카메라에 붙은 파티클(Stretched Billboard), 번쩍임은 화면을 덮는 UI 이미지 한 장이라 후처리가 필요 없습니다.
    /// </summary>
    public class WarpEffects : MonoBehaviour
    {
        [SerializeField] private ParticleSystem streaks;                        // 카메라 앞에서 카메라 쪽으로 쏘는 줄무늬
        [SerializeField] private Image flashImage;                              // 화면을 덮는 번쩍임
        [SerializeField] private CinemachineCamera chaseCamera;                 // 시야각을 넓힐 추적 카메라
        [SerializeField, Min(0f)] private float maxStreakRate = 600f;           // 줄무늬가 가장 셀 때 초당 개수
        [SerializeField, Range(1f, 120f)] private float tunnelFieldOfView = 75f; // 줄무늬가 가장 셀 때 추적 카메라 시야각

        private float _baseFieldOfView;         // 추적 카메라의 원래 시야각
        private float _baseFlashAlpha;          // 번쩍임 이미지의 원래 불투명도

        private void Awake()
        {
            Debug.Assert(streaks != null, $"[{nameof(WarpEffects)}] streaks 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(flashImage != null, $"[{nameof(WarpEffects)}] flashImage 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(chaseCamera != null, $"[{nameof(WarpEffects)}] chaseCamera 연결 안 됨: {gameObject.name}", this);

            _baseFieldOfView = chaseCamera != null ? chaseCamera.Lens.FieldOfView : 0f;
            _baseFlashAlpha = flashImage != null ? flashImage.color.a : 1f;
            Apply(0f, 0f);
        }

        /// <summary> 줄무늬 세기와 번쩍임 세기(각 0~1)를 화면에 적용합니다. </summary>
        public void Apply(float streakAmount, float flashAmount)
        {
            if (streaks != null)
            {
                ParticleSystem.EmissionModule emission = streaks.emission;
                emission.rateOverTimeMultiplier = maxStreakRate * streakAmount;
            }

            if (flashImage != null)
            {
                Color color = flashImage.color;
                color.a = _baseFlashAlpha * flashAmount;
                flashImage.color = color;
                flashImage.enabled = flashAmount > 0f;
            }

            if (chaseCamera != null)
            {
                chaseCamera.Lens.FieldOfView = Mathf.Lerp(_baseFieldOfView, tunnelFieldOfView, streakAmount);
            }
        }
    }
}
