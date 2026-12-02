using Scripts.Runtime.CelestialBodies;
using Scripts.Runtime.Landing;
using Scripts.Runtime.Probes;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 우주 보기 → 게이트 이동 → 착륙 → 우주 보기 흐름의 상태를 한 곳에서 관리하는 컴포넌트입니다.
    /// 상태에 따라 입력(천체 고르기 · 돌아가기 버튼)을 켜고 끄며, 이동 동안 탐사선 · 카메라 · 게이트 빛 · 빛줄기 · 착륙 행성 교체를 차례로 지시합니다.
    /// 로버는 서 있는 행성의 게이트 입구로 들어가고, 우주 보기에서 빛줄기가 도착 게이트로 간 뒤 카메라가 도착 행성으로 다이브합니다.
    /// 도착 게이트는 카메라가 멀 때만 착륙 행성 비율로 줄여, 바꿔 끼울 때 크기가 튀지 않게 합니다.
    /// 작은 천체와 큰 착륙 행성은 같은 모델이므로, 두 Visual의 회전을 맞추고 카메라 자세를 Visual 로컬 좌표로 옮겨 같은 화면에서 바꿔 끼웁니다.
    /// 돌아가기는 이동이 없으므로 게이트를 타지 않고 카메라만 우주 보기로 빠집니다.
    /// </summary>
    public class ExpeditionDirector : MonoBehaviour
    {
        private const string _visualName = "Visual";

        [SerializeField] private CelestialBodyPicker picker;            // 우주 보기에서 천체를 고르는 입력
        [SerializeField] private ProbeMover probe;                      // 탐사선
        [SerializeField] private LandingSite landingSite;               // 천체별 게이트 · 착륙 행성
        [SerializeField] private ExpeditionCameraRig cameraRig;         // 상태별 카메라
        [SerializeField] private TrailRenderer relayBeam;               // 게이트 사이를 날아가는 빛줄기
        [SerializeField] private Button returnButton;                   // "우주로 돌아가기"
        [SerializeField] private WarpSettings settings = new();         // 이동 시간 · 거리

        private readonly GatePath _path = new();                        // 지금 따라가는 길 (들어가기: 출발 외형 회전 기준, 나오기: 착륙 행성 중심 기준)

        private WarpSequence _sequence;                                 // 이동 시간 흐름
        private WarpPhaseEnum _lastPhase;                               // 지난 프레임 단계 (단계 시작을 알아채기 위함)
        private CelestialBody _targetBody;                              // 가는 · 다녀온 천체
        private WarpGate _sourceGate;                                   // 출발 행성 게이트
        private WarpGate _targetGate;                                   // 도착 행성 게이트 (우주 보기)
        private WarpGate _activeGate;                                   // 지금 빛나는 게이트
        private bool _isBeamVisible = true;                             // 빛줄기가 보이는지 (같은 값이면 다시 바꾸지 않음)
        private Renderer[] _beamParts;                                  // 빛줄기 머리 외형 (꼬리 TrailRenderer 말고)

        // 도착 게이트 크기 바꾸기 (카메라가 멀 때만 착륙 행성 비율로 줄였다 되돌림)
        private Vector3 _gateRestPosition;                              // 도착 게이트의 평소 로컬 위치
        private float _gateRestScale;                                   // 도착 게이트의 평소 로컬 크기
        private Vector3 _gateMiniPosition;                              // 착륙 행성 게이트를 줄인 로컬 위치
        private float _gateMiniScale;                                   // 착륙 행성 게이트를 줄인 로컬 크기

        // 출발 행성에서 게이트로 가기. 천체는 공전 · 자전하므로 외형 회전 기준(크기는 월드)으로 저장하고 매 프레임 월드로 바꾼다.
        private Transform _driveFrame;                                  // 길의 기준 (출발 천체 외형)
        private float _driveScale;                                      // 굴러가는 로버 크기
        private Vector3 _entryCameraLocal;                              // 이 장면 카메라 자리 (기준 로컬)
        private Vector3 _entryLookLocal;                                // 이 장면 카메라가 보는 점 (기준 로컬)

        // 도착 쪽 (착륙 행성, 멈춰 있음)
        private LandingPlanet _landingPlanet;                           // 도착 천체의 착륙 행성
        private Transform _bodyVisual;                                  // 도착 천체의 외형 (작은 행성)
        private Transform _landingVisual;                               // 착륙 행성의 외형 (같은 모델을 키운 것)
        private SurfacePose _landingPose;                               // 착륙 지점 자세
        private Vector3 _landingCenter;                                 // 착륙 행성 중심
        private float _landingRadius;                                   // 착륙 행성 표면 반지름
        private Quaternion _emergeArrivedRotation;                      // 입구에서 나와 착륙 지점에 닿았을 때 방향

        // 다이브 · 돌아가기 카메라
        private Pose _diveFrom;                                         // 다이브를 시작한 자세 (우주 보기)
        private Pose _returnCameraLocal;                                // 돌아가기: 착륙 Visual 로컬 기준 카메라 자세
        private Pose _returnProbeLocal;                                 // 돌아가기: 착륙 Visual 로컬 기준 로버 자세

        /// <summary> 지금 탐사 상태 </summary>
        public ExpeditionStateEnum State { get; private set; } = ExpeditionStateEnum.InSpace;

        private void Awake()
        {
            Debug.Assert(picker != null, $"[{nameof(ExpeditionDirector)}] picker 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(probe != null, $"[{nameof(ExpeditionDirector)}] probe 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(landingSite != null, $"[{nameof(ExpeditionDirector)}] landingSite 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(cameraRig != null, $"[{nameof(ExpeditionDirector)}] cameraRig 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(relayBeam != null, $"[{nameof(ExpeditionDirector)}] relayBeam 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(returnButton != null, $"[{nameof(ExpeditionDirector)}] returnButton 연결 안 됨: {gameObject.name}", this);

            _sequence = new WarpSequence();
            _beamParts = relayBeam != null ? relayBeam.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
            SetBeamVisible(false);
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
                    SwapToBody();
                }
            }

            if ((events & WarpEventsEnum.Finished) != 0)
            {
                FinishWarp(isEntering);
                return;
            }

            if (_sequence.Phase != _lastPhase)
            {
                _lastPhase = _sequence.Phase;
                BeginPhase(_lastPhase, isEntering);
            }

            // 돌아가기는 교체(SwapToBody) 뒤 카메라만 빠진다. 교체 전 짧은 단계에서는 아무것도 움직이지 않는다.
            if (!isEntering)
            {
                if (_sequence.Phase == WarpPhaseEnum.Emerge)
                {
                    UpdatePullOut();
                }
                return;
            }

            switch (_sequence.Phase)
            {
                case WarpPhaseEnum.EnterGate:
                    UpdateDrive();
                    break;
                case WarpPhaseEnum.Relay:
                    UpdateRelay();
                    break;
                case WarpPhaseEnum.Dive:
                    UpdateDive();
                    break;
                case WarpPhaseEnum.Emerge:
                    UpdateEmerge();
                    break;
            }
        }

        private void HandlePicked(CelestialBody body)
        {
            if (State != ExpeditionStateEnum.InSpace || body == null)
                return;

            CelestialBody standingOn = probe.CurrentBody != null ? probe.CurrentBody : body;
            LandingPlanet planet = landingSite.FindPlanet(body);
            WarpGate sourceGate = landingSite.FindSpaceGate(standingOn);
            WarpGate targetGate = landingSite.FindSpaceGate(body);
            Transform bodyVisual = body.transform.Find(_visualName);
            Transform standingVisual = standingOn.transform.Find(_visualName);
            Transform landingVisual = planet != null ? planet.transform.Find(_visualName) : null;
            if (!IsFound(planet, "착륙 행성", body)
                || !IsFound(planet.Gate, "착륙 행성 게이트", body)
                || !IsFound(landingVisual, "착륙 행성 Visual", body)
                || !IsFound(targetGate, "도착 게이트", body)
                || !IsFound(bodyVisual, "Visual", body)
                || !IsFound(sourceGate, "출발 게이트", standingOn)
                || !IsFound(standingVisual, "Visual", standingOn))
                return;

            _targetBody = body;
            _landingPlanet = planet;
            _sourceGate = sourceGate;
            _targetGate = targetGate;
            _bodyVisual = bodyVisual;
            _landingVisual = landingVisual;
            _activeGate = _sourceGate;
            PrepareTargetGate();
            BeginDrive(standingVisual);

            SetState(ExpeditionStateEnum.WarpingIn);
            _lastPhase = WarpPhaseEnum.Idle;
            probe.SetVisible(true);
            Pose entryCamera = GetEntryCameraPose();
            cameraRig.ShowDive(entryCamera.position, entryCamera.rotation, settings.LandedFieldOfView, settings.EntryCameraBlendSeconds);
            _sequence.Start(settings.Enter);
        }

        private void HandleReturnClicked()
        {
            if (State != ExpeditionStateEnum.Landed)
                return;

            SetState(ExpeditionStateEnum.WarpingOut);
            _lastPhase = WarpPhaseEnum.Idle;
            _sequence.Start(settings.Exit);
        }

        private void BeginPhase(WarpPhaseEnum phase, bool isEntering)
        {
            if (!isEntering)
                return;

            switch (phase)
            {
                case WarpPhaseEnum.Relay:
                    // 로버는 게이트 안으로 사라지고, 카메라가 항성계 전체로 빠지며 빛줄기가 출발한다.
                    probe.SetVisible(false);
                    cameraRig.ShowSpace(settings.Enter.Relay * settings.RelayPullOutRatio);
                    relayBeam.transform.position = _sourceGate.OpeningCenter;
                    relayBeam.Clear();
                    SetBeamVisible(true);
                    break;
                case WarpPhaseEnum.Dive:
                    // 빛줄기가 닿은 도착 게이트가 켜진 채로 다이브해, 교체 뒤 착륙 행성 게이트 빛으로 그대로 이어진다.
                    SetActiveGateGlow(0f);
                    SetTargetGateSize(1f);
                    _activeGate = _targetGate;
                    SetActiveGateGlow(1f);
                    _diveFrom = cameraRig.SpacePose;
                    cameraRig.ShowDive(_diveFrom.position, _diveFrom.rotation, cameraRig.SpaceFieldOfView);
                    break;
            }
        }

        // 로버의 지금 자리에서 옆으로 크게 돌아 입구 앞 축에 맞춘 뒤, 떠올라 입구 가운데를 지나 너머까지 가는 길을 정한다.
        // 마지막 구간은 입구 축 위라 몸이 틀을 뚫지 않는다. 이 장면 카메라 자리도 함께 정한다.
        private void BeginDrive(Transform frame)
        {
            _driveFrame = frame;
            Transform probeTransform = probe.transform;
            _driveScale = probeTransform.localScale.x;
            Quaternion toLocal = Quaternion.Inverse(frame.rotation);
            Vector3 start = toLocal * (probeTransform.position - frame.position);
            Vector3 startForward = toLocal * probeTransform.forward;
            Vector3 startUp = start.normalized;
            float startRadius = start.magnitude;

            Transform gateTransform = _sourceGate.transform;
            float gateScale = gateTransform.lossyScale.x;
            Vector3 gateUp = toLocal * gateTransform.up;
            Vector3 opening = toLocal * (_sourceGate.OpeningCenter - frame.position);
            Vector3 bodyCenter = opening - gateUp * (settings.RoverHalfHeight * _driveScale);
            float gateRadius = (toLocal * (gateTransform.position - frame.position)).magnitude;

            // 로버가 게이트 앞쪽에 있으면 앞 → 뒤로, 뒤쪽에 있으면 뒤 → 앞으로 지난다.
            Vector3 axis = toLocal * gateTransform.forward;
            Vector3 entry = Vector3.Dot(start - bodyCenter, axis) >= 0f ? -axis : axis;
            Vector3 end = bodyCenter + entry * (settings.GateDepth * _driveScale);
            Vector3 runUpPoint = bodyCenter - entry * (settings.EntryRunUp * gateScale);

            // 입구 축에서 로버가 치우친 쪽으로 틀어 크게 돈다(치우침이 없으면 오른쪽).
            Vector3 side = Vector3.Cross(startUp, entry);
            float sign = Vector3.Dot(start - bodyCenter, side) >= 0f ? 1f : -1f;
            Vector3 swing = Quaternion.AngleAxis(settings.EntrySwingAngle * sign, startUp) * startForward;
            float swingLength = Mathf.Max(Vector3.Distance(start, end) * settings.EntrySwingLength, settings.EntryRunUp * _driveScale);
            _path.Build(start, start + swing * swingLength, runUpPoint, end, startRadius, gateRadius);

            // 로버가 도는 쪽 위에서 비스듬히 입구를 본다.
            Vector3 offset = settings.EntryCameraOffset * gateScale;
            _entryCameraLocal = bodyCenter + side * (offset.x * sign) + gateUp * offset.y + entry * offset.z;
            _entryLookLocal = Vector3.Lerp(bodyCenter, start, settings.EntryCameraLookShift);
        }

        private void UpdateDrive()
        {
            // 정지에서 출발해 입구를 지날 때 가장 빠르도록 등가속으로 민다.
            float t = _sequence.PhaseProgress;
            _path.Sample(_path.Length * t * t, out Vector3 local, out Vector3 tangent);

            Quaternion frameRotation = _driveFrame.rotation;
            Vector3 up = frameRotation * local.normalized;
            Vector3 forward = tangent.sqrMagnitude > 0.0000001f ? frameRotation * tangent : probe.transform.forward;
            probe.SetFreePose(_driveFrame.position + frameRotation * local, Quaternion.LookRotation(forward, up), _driveScale);
            SetActiveGateGlow(Mathf.Clamp01(t / settings.GateGlowRiseRatio));
            Pose entryCamera = GetEntryCameraPose();
            cameraRig.MoveDive(entryCamera.position, entryCamera.rotation, settings.LandedFieldOfView);
        }

        private void UpdateRelay()
        {
            float t = Smooth(_sequence.PhaseProgress);
            Vector3 from = _sourceGate.OpeningCenter;
            Vector3 to = _targetGate.OpeningCenter;
            relayBeam.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * settings.RelayArcHeight);
            SetActiveGateGlow(1f - _sequence.PhaseProgress);

            // 카메라가 항성계 전체를 보는 동안(행성이 몇 픽셀) 도착 게이트를 착륙 행성과 같은 비율로 줄인다 → 다이브 끝 교체 때 크기가 튀지 않는다.
            SetTargetGateSize(t);
        }

        private void UpdateDive()
        {
            if (_sequence.PhaseProgress > settings.BeamHideRatio)
            {
                SetBeamVisible(false);
            }

            AlignLandingPlanetToBody();
            Pose target = ToBody(GetLandedCameraPose(ComputeEmergeStart()));
            Pose pose = InterpolateDive(_diveFrom, target, _sequence.PhaseProgress);
            float fov = Mathf.Lerp(cameraRig.SpaceFieldOfView, settings.LandedFieldOfView, Smooth(_sequence.PhaseProgress));
            cameraRig.MoveDive(pose.position, pose.rotation, fov);
        }

        private void SwapToLandingPlanet()
        {
            SetBeamVisible(false);
            SetActiveGateGlow(0f);
            AlignLandingPlanetToBody();
            landingSite.Show(_targetBody);

            _landingCenter = _landingPlanet.Center;
            _landingRadius = _landingPlanet.SurfaceRadius;
            _landingPose = _landingPlanet.LandingPose;
            Pose emergeStart = ComputeEmergeStart();
            BuildEmergePath();

            // 다이브 끝 자세를 착륙 행성 쪽으로 옮기면 같은 화면이 된다. 그 뒤 착륙 카메라로 부드럽게 넘긴다.
            Pose landed = GetLandedCameraPose(emergeStart);
            cameraRig.MoveDive(landed.position, landed.rotation, settings.LandedFieldOfView);

            probe.SetVisible(true);
            probe.SetFreePose(emergeStart.position, emergeStart.rotation, 1f);
            _activeGate = _landingPlanet.Gate;
            SetActiveGateGlow(1f);
            cameraRig.ShowLanded(settings.LandedBlendSeconds);
        }

        private void UpdateEmerge()
        {
            float progress = _sequence.PhaseProgress;
            SetActiveGateGlow(1f - progress);

            // 앞부분은 입구 가운데로 떠서 나와 내려앉으며 착륙 지점에 멈추고, 끝부분은 제자리에서 착륙 방향으로 돈다.
            float drivePortion = 1f - settings.LandingTurnRatio;
            Vector3 position;
            Quaternion rotation;
            if (progress < drivePortion)
            {
                // 다이브 카메라가 멈춘 자리에서 이어지도록 정지에서 출발해 정지로 끝난다.
                float eased = Smooth(progress / drivePortion);
                _path.Sample(_path.Length * eased, out Vector3 local, out Vector3 tangent);
                position = _landingCenter + local;
                rotation = LevelRotation(tangent, local);
            }
            else
            {
                float u = (progress - drivePortion) / Mathf.Max(0.0001f, settings.LandingTurnRatio);
                position = _landingPose.GetPosition(_landingCenter, _landingRadius);
                rotation = Quaternion.Slerp(_emergeArrivedRotation, _landingPose.Rotation, Smooth(u));
            }
            probe.SetFreePose(position, rotation, 1f);
        }

        // 돌아가기 시작: 작은 천체 외형을 착륙 행성 외형과 같은 회전으로 맞추고, 카메라 · 로버를 작은 천체 쪽 같은 자리로 옮긴다.
        private void SwapToBody()
        {
            _bodyVisual.rotation = _landingVisual.rotation;

            Transform probeTransform = probe.transform;
            _returnProbeLocal = ToLocal(_landingVisual, new Pose(probeTransform.position, probeTransform.rotation));
            Pose landedCamera = GetLandedCameraPose(new Pose(probeTransform.position, probeTransform.rotation));
            _returnCameraLocal = ToLocal(_landingVisual, landedCamera);

            landingSite.HideAll();
            Pose camera = FromLocal(_bodyVisual, _returnCameraLocal);
            cameraRig.ShowDive(camera.position, camera.rotation, settings.LandedFieldOfView);
            UpdatePullOut();
        }

        private void UpdatePullOut()
        {
            float progress = _sequence.Phase == WarpPhaseEnum.Emerge ? _sequence.PhaseProgress : 0f;

            // 카메라가 충분히 멀어진 뒤에만 게이트 · 로버를 평소 크기 · 도착 지점으로 되돌린다.
            float restore = Smooth(Mathf.Clamp01((progress - settings.RestoreSizeFrom) / (1f - settings.RestoreSizeFrom)));
            SetTargetGateSize(1f - restore);
            float bodyToLanding = _landingVisual.lossyScale.x / Mathf.Max(0.0001f, _bodyVisual.lossyScale.x);
            Pose rover = FromLocal(_bodyVisual, _returnProbeLocal);
            Transform arrival = _targetBody.ArrivalPoint;
            probe.SetFreePose(
                Vector3.Lerp(rover.position, arrival.position, restore),
                Quaternion.Slerp(rover.rotation, arrival.rotation, restore),
                Mathf.Lerp(1f / bodyToLanding, arrival.lossyScale.x, restore));

            Pose start = FromLocal(_bodyVisual, _returnCameraLocal);
            Pose pose = InterpolateDive(cameraRig.SpacePose, start, 1f - progress);
            float fov = Mathf.Lerp(settings.LandedFieldOfView, cameraRig.SpaceFieldOfView, Smooth(progress));
            cameraRig.MoveDive(pose.position, pose.rotation, fov);
        }

        private void FinishWarp(bool isEntering)
        {
            SetActiveGateGlow(0f);
            _activeGate = null;
            SetBeamVisible(false);
            if (isEntering)
            {
                probe.LandOn(_targetBody, _landingPose.GetPosition(_landingCenter, _landingRadius), _landingPose.Rotation);
                SetState(ExpeditionStateEnum.Landed);
            }
            else
            {
                SetTargetGateSize(0f);
                probe.SitOn(_targetBody);
                cameraRig.ShowSpace();
                SetState(ExpeditionStateEnum.InSpace);
            }
        }

        // 착륙 행성 루트를 돌려 두 외형의 월드 회전을 같게 만든다 → 크기 · 위치만 다르고 빛 방향도 같다.
        private void AlignLandingPlanetToBody()
        {
            _landingPlanet.transform.rotation = _bodyVisual.rotation * Quaternion.Inverse(_landingVisual.localRotation);
        }

        // 착륙 행성 게이트 입구 뒤(몸 가운데가 입구 가운데 높이)에서 입구 축을 따라 나와, 내려앉으며 착륙 지점까지 가는 길의 조절점. 착륙 행성 중심 기준.
        private void GetEmergeControls(out Vector3 start, out Vector3 control1, out Vector3 control2, out Vector3 end, out float gateRadius)
        {
            Vector3 center = _landingPlanet.Center;
            SurfacePose landing = _landingPlanet.LandingPose;
            end = landing.Up * _landingPlanet.SurfaceRadius;
            WarpGate gate = _landingPlanet.Gate;
            Transform gateTransform = gate.transform;
            Vector3 bodyCenter = gate.OpeningCenter - center - gateTransform.up * settings.RoverHalfHeight;
            // 착륙 지점 쪽으로 나간다.
            Vector3 exit = Vector3.Dot(end - bodyCenter, gateTransform.forward) >= 0f ? gateTransform.forward : -gateTransform.forward;
            start = bodyCenter - exit * settings.GateDepth;
            control1 = bodyCenter + exit * (settings.EntryRunUp * gateTransform.lossyScale.x);
            // 착륙 방향을 보며 착륙 지점에 들어오도록 굽어, 끝에서 제자리로 크게 돌지 않는다(착륙 카메라가 확 꺾이지 않음).
            control2 = end - landing.Forward * (Vector3.Distance(end, control1) * settings.EmergeBend);
            gateRadius = (gateTransform.position - center).magnitude;
        }

        // 나오기 시작 자세(월드). 착륙 행성을 맞춘 뒤 부르며, 다이브 끝 카메라 자세를 정하는 데도 쓴다.
        private Pose ComputeEmergeStart()
        {
            GetEmergeControls(out Vector3 start, out Vector3 control1, out _, out _, out _);
            return new Pose(_landingPlanet.Center + start, LevelRotation(control1 - start, start));
        }

        private void BuildEmergePath()
        {
            GetEmergeControls(out Vector3 start, out Vector3 control1, out Vector3 control2, out Vector3 end, out float gateRadius);
            _path.Build(start, control1, control2, end, gateRadius, _landingPlanet.SurfaceRadius);
            _path.Sample(_path.Length, out Vector3 arrived, out Vector3 tangent);
            _emergeArrivedRotation = LevelRotation(tangent, arrived);
        }

        // 구 중심에서 본 자리의 위를 위로, 진행 방향을 수평으로 눌러 앞으로 삼는다 → 떠 있어도 몸이 기울지 않는다.
        private static Quaternion LevelRotation(Vector3 travel, Vector3 fromCenter)
        {
            Vector3 up = fromCenter.normalized;
            Vector3 forward = Vector3.ProjectOnPlane(travel, up);
            return forward.sqrMagnitude > 0.0000001f ? Quaternion.LookRotation(forward, up) : Quaternion.FromToRotation(Vector3.up, up);
        }

        // 착륙 카메라(로버 뒤 · 위에서 로버 앞을 봄)와 같은 규칙으로 구한 자세. 다이브 끝을 착륙 카메라 첫 화면에 맞추는 데 쓴다.
        private Pose GetLandedCameraPose(Pose rover)
        {
            Vector3 up = rover.rotation * Vector3.up;
            Vector3 position = rover.position + rover.rotation * settings.LandedCameraOffset;
            Vector3 look = rover.position + rover.rotation * Vector3.forward * settings.LandedLookAhead;
            return new Pose(position, Quaternion.LookRotation(look - position, up));
        }

        private Pose ToBody(Pose landingPose)
        {
            return FromLocal(_bodyVisual, ToLocal(_landingVisual, landingPose));
        }

        // 멀리서는 거리 비율이 일정하게 줄어(화면에서 행성이 일정한 빠르기로 커짐) 다가가고, 방향은 조금 먼저 돌린다.
        private static Pose InterpolateDive(Pose from, Pose to, float progress)
        {
            const float nearRatio = 0.002f;
            float eased = Smooth(progress);
            float remaining = (Mathf.Pow(nearRatio, eased) - nearRatio) / (1f - nearRatio);
            Vector3 position = to.position + (from.position - to.position) * remaining;
            Quaternion rotation = Quaternion.Slerp(from.rotation, to.rotation, Smooth(Mathf.Clamp01(progress * 1.4f)));
            return new Pose(position, rotation);
        }

        private static Pose ToLocal(Transform frame, Pose world)
        {
            return new Pose(frame.InverseTransformPoint(world.position), Quaternion.Inverse(frame.rotation) * world.rotation);
        }

        private static Pose FromLocal(Transform frame, Pose local)
        {
            return new Pose(frame.TransformPoint(local.position), frame.rotation * local.rotation);
        }

        private bool IsFound(Object target, string what, CelestialBody body)
        {
            if (target != null)
                return true;

            Debug.LogError($"[{nameof(ExpeditionDirector)}] {what} 찾지 못함 ({body.name}) → 이동하지 않음: {gameObject.name}", this);
            return false;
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

        // 도착 게이트의 평소 자세와, 착륙 행성 게이트를 작은 행성 외형 로컬로 옮긴 자세(축소판)를 구한다.
        private void PrepareTargetGate()
        {
            Transform gate = _targetGate.transform;
            Transform landingGate = _landingPlanet.Gate.transform;
            _gateRestPosition = gate.localPosition;
            _gateRestScale = gate.localScale.x;
            _gateMiniPosition = _landingVisual.InverseTransformPoint(landingGate.position);
            _gateMiniScale = landingGate.lossyScale.x / _landingVisual.lossyScale.x;
        }

        // 0 = 평소 자세, 1 = 착륙 행성 게이트의 축소판
        private void SetTargetGateSize(float mini)
        {
            Transform gate = _targetGate.transform;
            gate.localPosition = Vector3.Lerp(_gateRestPosition, _gateMiniPosition, mini);
            gate.localScale = Vector3.one * Mathf.Lerp(_gateRestScale, _gateMiniScale, mini);
        }

        private void SetActiveGateGlow(float amount)
        {
            if (_activeGate != null)
            {
                _activeGate.SetGlow(amount);
            }
        }

        private void SetBeamVisible(bool isVisible)
        {
            if (relayBeam == null || _isBeamVisible == isVisible)
                return;

            _isBeamVisible = isVisible;
            relayBeam.emitting = isVisible;
            foreach (Renderer part in _beamParts)
            {
                if (part != relayBeam)
                {
                    part.enabled = isVisible;
                }
            }
        }

        // 게이트로 가는 장면 카메라: 입구 축 앞쪽 멀리 · 위에서 입구를 내려다보며, 출발 천체 외형과 함께 돈다. 로버를 따라 돌지 않아 화면이 꺾이지 않는다.
        private Pose GetEntryCameraPose()
        {
            Quaternion frameRotation = _driveFrame.rotation;
            Vector3 position = _driveFrame.position + frameRotation * _entryCameraLocal;
            Vector3 look = _driveFrame.position + frameRotation * _entryLookLocal;
            Vector3 up = (position - _driveFrame.position).normalized;
            return new Pose(position, Quaternion.LookRotation(look - position, up));
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
