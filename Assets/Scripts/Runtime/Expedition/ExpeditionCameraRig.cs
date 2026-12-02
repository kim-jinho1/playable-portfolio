using Unity.Cinemachine;
using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 탐사 상태에 맞는 가상 카메라(우주 보기 · 다이브 · 착륙 로버 시점)를 켜는 컴포넌트입니다.
    /// 따라가기 · 바라보기 · 블렌드는 Cinemachine이 맡고, 여기서는 어느 카메라를 어떤 전환으로 켤지만 정합니다.
    /// 다이브 카메라는 따라갈 대상이 없고, 감독이 넘긴 자세 · 시야각에 그대로 놓입니다(게이트로 가는 장면 · 다이브 · 돌아가기).
    /// </summary>
    public class ExpeditionCameraRig : MonoBehaviour
    {
        private const int _livePriority = 10;
        private const int _idlePriority = 0;

        [SerializeField] private CinemachineBrain brain;                        // 메인 카메라의 브레인
        [SerializeField] private CinemachineCamera spaceCamera;                 // 항성계 전체 보기
        [SerializeField] private CinemachineCamera landedCamera;                // 착륙 행성 위 로버 시점
        [SerializeField] private CinemachineCamera diveCamera;                  // 감독이 자세를 정하는 카메라 (게이트로 가기 · 다이브 · 돌아가기)

        private CinemachineCamera[] _cameras;                                   // 우선순위를 바꿀 가상 카메라 묶음

        private void Awake()
        {
            Debug.Assert(brain != null, $"[{nameof(ExpeditionCameraRig)}] brain 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(spaceCamera != null, $"[{nameof(ExpeditionCameraRig)}] spaceCamera 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(landedCamera != null, $"[{nameof(ExpeditionCameraRig)}] landedCamera 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(diveCamera != null, $"[{nameof(ExpeditionCameraRig)}] diveCamera 연결 안 됨: {gameObject.name}", this);

            _cameras = new[] { spaceCamera, landedCamera, diveCamera };
            ShowSpace();
        }

        /// <summary> 우주 보기 카메라의 자세 </summary>
        public Pose SpacePose => new(spaceCamera.transform.position, spaceCamera.transform.rotation);

        /// <summary> 우주 보기 카메라의 시야각 </summary>
        public float SpaceFieldOfView => spaceCamera.Lens.FieldOfView;

        /// <summary> 항성계 전체 보기로 바꿉니다. 0초면 곧바로 바꿉니다. </summary>
        public void ShowSpace(float blendSeconds = 0f)
        {
            Activate(spaceCamera, blendSeconds);
        }

        /// <summary> 착륙 로버 시점으로 바꿉니다. 0초면 곧바로 바꿉니다. </summary>
        public void ShowLanded(float blendSeconds = 0f)
        {
            // 로버가 착륙 행성으로 막 옮겨 와서, 지난 착륙 때 자세에서 감쇠하며 끌려오지 않게 지난 상태를 버린다.
            landedCamera.PreviousStateIsValid = false;
            Activate(landedCamera, blendSeconds);
        }

        /// <summary> 다이브 카메라를 주어진 자세 · 시야각에 놓고 켭니다. 0초면 곧바로 바꿉니다. </summary>
        public void ShowDive(Vector3 position, Quaternion rotation, float fieldOfView, float blendSeconds = 0f)
        {
            MoveDive(position, rotation, fieldOfView);
            Activate(diveCamera, blendSeconds);
        }

        /// <summary> 켜져 있는 다이브 카메라를 옮깁니다. </summary>
        public void MoveDive(Vector3 position, Quaternion rotation, float fieldOfView)
        {
            diveCamera.transform.SetPositionAndRotation(position, rotation);
            diveCamera.Lens.FieldOfView = fieldOfView;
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
