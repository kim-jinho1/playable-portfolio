using Unity.Cinemachine;
using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 탐사 상태에 맞는 가상 카메라(우주 보기 · 워프 추적 · 착륙 로버 시점)를 켜는 컴포넌트입니다.
    /// 따라가기 · 바라보기 · 블렌드는 Cinemachine이 맡고, 여기서는 어느 카메라를 어떤 전환으로 켤지만 정합니다.
    /// </summary>
    public class ExpeditionCameraRig : MonoBehaviour
    {
        private const int _livePriority = 10;
        private const int _idlePriority = 0;

        [SerializeField] private CinemachineBrain brain;                        // 메인 카메라의 브레인
        [SerializeField] private CinemachineCamera spaceCamera;                 // 항성계 전체 보기
        [SerializeField] private CinemachineCamera chaseCamera;                 // 워프 들어가기 중 탐사선 뒤
        [SerializeField] private CinemachineCamera landedCamera;                // 착륙 행성 위 로버 시점
        [SerializeField] private Transform chaseLookTarget;                     // 추적 카메라가 바라볼 점
        [SerializeField, Min(0f)] private float spaceToChaseSeconds = 0.4f;     // 우주 보기 → 추적 블렌드 시간

        private CinemachineCamera[] _cameras;                                   // 우선순위를 바꿀 가상 카메라 묶음

        private void Awake()
        {
            Debug.Assert(brain != null, $"[{nameof(ExpeditionCameraRig)}] brain 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(spaceCamera != null, $"[{nameof(ExpeditionCameraRig)}] spaceCamera 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(chaseCamera != null, $"[{nameof(ExpeditionCameraRig)}] chaseCamera 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(landedCamera != null, $"[{nameof(ExpeditionCameraRig)}] landedCamera 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(chaseLookTarget != null, $"[{nameof(ExpeditionCameraRig)}] chaseLookTarget 연결 안 됨: {gameObject.name}", this);

            _cameras = new[] { spaceCamera, chaseCamera, landedCamera };
            ShowSpace();
        }

        /// <summary> 항성계 전체 보기로 곧바로 바꿉니다. </summary>
        public void ShowSpace()
        {
            Activate(spaceCamera, 0f);
        }

        /// <summary> 탐사선 뒤에서 주어진 점을 바라보는 추적 카메라로 부드럽게 바꿉니다. </summary>
        public void ShowChase(Vector3 lookPoint)
        {
            chaseLookTarget.position = lookPoint;
            Activate(chaseCamera, spaceToChaseSeconds);
        }

        /// <summary> 착륙 로버 시점으로 곧바로 바꿉니다. </summary>
        public void ShowLanded()
        {
            Activate(landedCamera, 0f);
        }

        private void Activate(CinemachineCamera live, float blendSeconds)
        {
            brain.DefaultBlend = blendSeconds > 0f
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSeconds)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            foreach (CinemachineCamera cam in _cameras)
            {
                cam.Priority = cam == live ? _livePriority : _idlePriority;
            }

            // 곧바로 바꿀 땐 대상이 멀리 순간 이동한 직후라, 이전 자세에서 감쇠하며 날아오지 않게 지난 상태를 버린다.
            if (blendSeconds <= 0f)
            {
                live.PreviousStateIsValid = false;
            }
            live.Prioritize();
        }
    }
}
