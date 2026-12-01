using Unity.Cinemachine;
using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 화면이 기준 비율보다 좁아지면(세로 화면 등) 세로 시야각을 넓혀 기준 화면의 가로 시야를 지키는 Cinemachine 확장입니다.
    /// 기준 비율 이상으로 넓은 화면에서는 렌즈 값을 그대로 둡니다.
    /// </summary>
    public class KeepHorizontalFov : CinemachineExtension
    {
        [SerializeField, Min(0.1f)] private float referenceAspect = 16f / 9f;  // 렌즈 시야각을 맞춘 화면 비율 (가로 ÷ 세로)
        [SerializeField, Range(1f, 179f)] private float maxFieldOfView = 120f;  // 아주 좁은 화면에서도 이보다 넓히지 않음

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize)
                return;

            float aspect = state.Lens.Aspect;
            if (aspect <= 0f || aspect >= referenceAspect)
                return;

            float halfHorizontalTan = Mathf.Tan(state.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad) * referenceAspect;
            float fieldOfView = 2f * Mathf.Atan(halfHorizontalTan / aspect) * Mathf.Rad2Deg;
            state.Lens.FieldOfView = Mathf.Min(fieldOfView, maxFieldOfView);
        }
    }
}
