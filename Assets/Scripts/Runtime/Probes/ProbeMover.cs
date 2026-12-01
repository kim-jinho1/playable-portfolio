using System;
using Scripts.Runtime.CelestialBodies;
using UnityEngine;

namespace Scripts.Runtime.Probes
{
    /// <summary>
    /// 탐사선을 고른 천체로 날려 보내고 도착을 알리는 컴포넌트입니다.
    /// 자기 Transform만 움직이고 외형 자식은 참조하지 않으므로, 외형 프리팹을 바꿔도 그대로 동작합니다.
    /// 외형은 "앞 = +Z, 바닥 = 원점"에 맞춰 둡니다.
    /// </summary>
    public class ProbeMover : MonoBehaviour
    {
        [SerializeField] private CelestialBody startBody;                       // 시작할 때 내려앉아 있는 천체
        [SerializeField] private CelestialBodyPicker picker;                    // 목적지를 고르는 입력, 비면 FlyTo로만 움직임
        [SerializeField] private ProbeFlightSettings settings = new();          // 속도 · 높이 · 회전 값

        private ProbeFlight _flight;

        public event Action<CelestialBody> OnArrived;                           // 천체에 내려앉음 (같은 천체를 다시 골라도 알림)

        /// <summary> 내려앉아 있는 천체. 비행 중이면 null </summary>
        public CelestialBody CurrentBody => _flight?.CurrentBody;

        /// <summary> 비행 중인지 여부 </summary>
        public bool IsFlying => _flight != null && _flight.IsFlying;

        private void Awake()
        {
            Debug.Assert(startBody != null, $"[{nameof(ProbeMover)}] startBody 연결 안 됨: {gameObject.name}", this);
            if (startBody == null)
            {
                enabled = false;
                return;
            }

            _flight = new ProbeFlight(settings, startBody);
            ApplyPose();
        }

        private void OnEnable()
        {
            if (picker != null)
            {
                picker.OnPicked += HandlePicked;
            }
        }

        private void OnDisable()
        {
            if (picker != null)
            {
                picker.OnPicked -= HandlePicked;
            }
        }

        // 공전은 Update에서 돌므로, 그 뒤에 도착 지점을 읽어야 내려앉은 탐사선이 한 프레임 늦지 않는다.
        private void LateUpdate()
        {
            if (_flight == null)
                return;

            if (_flight.Tick(Time.deltaTime))
            {
                OnArrived?.Invoke(_flight.CurrentBody);
            }
            ApplyPose();
        }

        /// <summary> 천체로 출발합니다. 비행 중이면 목적지를 바꾸고, 이미 내려앉은 천체면 바로 도착을 알립니다. </summary>
        public void FlyTo(CelestialBody body)
        {
            if (_flight == null)
                return;

            if (_flight.FlyTo(body))
            {
                OnArrived?.Invoke(body);
            }
        }

        private void HandlePicked(CelestialBody body)
        {
            FlyTo(body);
        }

        private void ApplyPose()
        {
            transform.SetPositionAndRotation(_flight.Position, _flight.Rotation);
        }
    }
}
