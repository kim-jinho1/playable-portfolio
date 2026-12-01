using Scripts.Runtime.CelestialBodies;
using Scripts.Runtime.Landing;
using Scripts.Runtime.Probes;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 우주 보기 → 워프 → 착륙 → 워프 → 우주 보기 흐름의 상태를 한 곳에서 관리하는 컴포넌트입니다.
    /// 상태에 따라 입력(천체 고르기 · 돌아가기 버튼)을 켜고 끄며, 워프 동안 탐사선 자세 · 카메라 · 이펙트 · 착륙 행성 교체를 차례로 지시합니다.
    /// </summary>
    public class ExpeditionDirector : MonoBehaviour
    {
        [SerializeField] private CelestialBodyPicker picker;            // 우주 보기에서 천체를 고르는 입력
        [SerializeField] private ProbeMover probe;                      // 탐사선
        [SerializeField] private LandingSite landingSite;               // 천체별 착륙 행성
        [SerializeField] private ExpeditionCameraRig cameraRig;         // 상태별 카메라
        [SerializeField] private WarpEffects warpEffects;               // 줄무늬 · 번쩍임
        [SerializeField] private Button returnButton;                   // "우주로 돌아가기"
        [SerializeField] private WarpSettings settings = new();         // 워프 시간 · 거리

        private WarpSequence _sequence;                                 // 워프 시간 흐름
        private CelestialBody _targetBody;                              // 착륙하러 가거나 다녀온 천체
        private Vector3 _departPosition;                                // 워프를 시작할 때 탐사선 위치
        private Quaternion _departRotation;                             // 워프를 시작할 때 탐사선 회전
        private Vector3 _travelDirection;                               // 들어가기에서 나아가는 수평 방향
        private SurfacePose _landingPose;                               // 착륙 행성 위 착륙 자세
        private Vector3 _landingPosition;                               // 착륙 지점 월드 위치
        private Vector3 _emergeStart;                                   // 착륙 행성 앞에서 빠져나오기 시작하는 위치

        /// <summary> 지금 탐사 상태 </summary>
        public ExpeditionStateEnum State { get; private set; } = ExpeditionStateEnum.InSpace;

        private void Awake()
        {
            Debug.Assert(picker != null, $"[{nameof(ExpeditionDirector)}] picker 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(probe != null, $"[{nameof(ExpeditionDirector)}] probe 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(landingSite != null, $"[{nameof(ExpeditionDirector)}] landingSite 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(cameraRig != null, $"[{nameof(ExpeditionDirector)}] cameraRig 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(warpEffects != null, $"[{nameof(ExpeditionDirector)}] warpEffects 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(returnButton != null, $"[{nameof(ExpeditionDirector)}] returnButton 연결 안 됨: {gameObject.name}", this);

            _sequence = new WarpSequence(settings.FlashFadeRatio);
            SetState(ExpeditionStateEnum.InSpace);
        }

        private void OnEnable()
        {
            if (picker != null)
            {
                picker.OnPicked += HandlePicked;
            }
            if (returnButton != null)
            {
                returnButton.onClick.AddListener(HandleReturnClicked);
            }
        }

        private void OnDisable()
        {
            if (picker != null)
            {
                picker.OnPicked -= HandlePicked;
            }
            if (returnButton != null)
            {
                returnButton.onClick.RemoveListener(HandleReturnClicked);
            }
        }

        private void Update()
        {
            if (_sequence == null || !_sequence.IsRunning)
                return;

            WarpEventsEnum events = _sequence.Tick(Time.deltaTime);
            bool isEntering = State == ExpeditionStateEnum.WarpingIn;

            if ((events & WarpEventsEnum.SwapReached) != 0)
            {
                if (isEntering)
                {
                    SwapToLandingPlanet();
                }
                else
                {
                    SwapToSpace();
                }
                isEntering = State == ExpeditionStateEnum.WarpingIn;
            }

            if ((events & WarpEventsEnum.Finished) != 0)
            {
                FinishWarp(isEntering);
            }
            else if (isEntering)
            {
                MoveProbeEntering();
            }
            else if (_sequence.Phase != WarpPhaseEnum.Emerge)
            {
                MoveProbeExiting();
            }

            warpEffects.Apply(_sequence.StreakAmount, _sequence.FlashAmount);
        }

        private void HandlePicked(CelestialBody body)
        {
            if (State != ExpeditionStateEnum.InSpace || body == null)
                return;

            _targetBody = body;
            Transform probeTransform = probe.transform;
            _departPosition = probeTransform.position;
            _departRotation = probeTransform.rotation;

            // 이미 서 있는 천체를 다시 고르면 갈 방향이 없으므로 탐사선이 보던 수평 방향으로 떠난다.
            Vector3 toBody = Vector3.ProjectOnPlane(body.transform.position - _departPosition, Vector3.up);
            if (toBody.sqrMagnitude < 0.01f)
            {
                toBody = Vector3.ProjectOnPlane(probeTransform.forward, Vector3.up);
            }
            _travelDirection = toBody.sqrMagnitude > 0.0001f ? toBody.normalized : Vector3.forward;

            Vector3 lookPoint = body == probe.CurrentBody
                ? _departPosition + _travelDirection * settings.TunnelDistance * 2f
                : body.transform.position;

            SetState(ExpeditionStateEnum.WarpingIn);
            cameraRig.ShowChase(lookPoint);
            _sequence.Start(settings.Enter);
        }

        private void HandleReturnClicked()
        {
            if (State != ExpeditionStateEnum.Landed)
                return;

            _departPosition = probe.transform.position;
            _departRotation = probe.transform.rotation;
            SetState(ExpeditionStateEnum.WarpingOut);
            _sequence.Start(settings.Exit);
        }

        private void MoveProbeEntering()
        {
            WarpSettings.Timing timing = settings.Enter;
            Vector3 lifted = _departPosition + Vector3.up * settings.LiftHeight;

            switch (_sequence.Phase)
            {
                case WarpPhaseEnum.Rise:
                {
                    float t = Smooth(_sequence.PhaseProgress);
                    Quaternion facing = Quaternion.LookRotation(_travelDirection, Vector3.up);
                    probe.SetFreePose(Vector3.Lerp(_departPosition, lifted, t), Quaternion.Slerp(_departRotation, facing, t));
                    break;
                }
                case WarpPhaseEnum.Tunnel:
                case WarpPhaseEnum.FlashIn:
                {
                    // 등가속으로 멀어지게 해 줄무늬가 세질수록 빨라지는 느낌을 낸다.
                    float t = Mathf.Clamp01((_sequence.Elapsed - timing.Rise) / (timing.Tunnel + timing.FlashIn));
                    Vector3 direction = (_travelDirection + Vector3.up * settings.TunnelClimb).normalized;
                    Vector3 position = lifted + direction * (settings.TunnelDistance * t * t);
                    probe.SetFreePose(position, Quaternion.LookRotation(direction, Vector3.up));
                    break;
                }
                case WarpPhaseEnum.Emerge:
                {
                    float t = 1f - Mathf.Pow(1f - _sequence.PhaseProgress, 3f);
                    probe.SetFreePose(Vector3.Lerp(_emergeStart, _landingPosition, t), _landingPose.Rotation);
                    break;
                }
            }
        }

        private void MoveProbeExiting()
        {
            WarpSettings.Timing timing = settings.Exit;
            float t = Mathf.Clamp01(_sequence.Elapsed / (timing.Rise + timing.Tunnel + timing.FlashIn));
            probe.SetFreePose(_departPosition + _landingPose.Up * (settings.ExitClimb * t * t), _departRotation);
        }

        private void SwapToLandingPlanet()
        {
            LandingPlanet planet = landingSite.Show(_targetBody);
            if (planet == null)
            {
                // 착륙 행성이 없으면 내릴 곳이 없으므로 번쩍임 뒤에서 우주 보기로 되돌린다.
                SwapToSpace();
                State = ExpeditionStateEnum.WarpingOut;
                return;
            }

            _landingPose = planet.LandingPose;
            _landingPosition = planet.GetPosition(_landingPose);
            _emergeStart = _landingPosition + _landingPose.Up * settings.EmergeHeight - _landingPose.Forward * settings.EmergeBack;
            probe.SetFreePose(_emergeStart, _landingPose.Rotation);
            cameraRig.ShowLanded();
        }

        private void SwapToSpace()
        {
            landingSite.HideAll();
            probe.SitOn(_targetBody);
            cameraRig.ShowSpace();
        }

        private void FinishWarp(bool isEntering)
        {
            if (isEntering)
            {
                probe.LandOn(_targetBody, _landingPosition, _landingPose.Rotation);
                SetState(ExpeditionStateEnum.Landed);
            }
            else
            {
                SetState(ExpeditionStateEnum.InSpace);
            }
        }

        private void SetState(ExpeditionStateEnum state)
        {
            State = state;
            if (picker != null)
            {
                picker.enabled = state == ExpeditionStateEnum.InSpace;
            }
            if (returnButton != null)
            {
                returnButton.gameObject.SetActive(state == ExpeditionStateEnum.Landed);
            }
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
