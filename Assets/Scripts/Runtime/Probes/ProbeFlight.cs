using Scripts.Runtime.CelestialBodies;
using UnityEngine;

namespace Scripts.Runtime.Probes
{
    /// <summary>
    /// 탐사선이 천체 사이를 나는 경로와 진행 상태를 계산하는 클래스입니다.
    /// 천체 평면 위로 떠올라 넘어간 뒤 도착 지점에 내려앉는 3차 베지어 곡선을 따라가며,
    /// Transform을 직접 움직이지 않고 위치 · 회전만 내놓으므로 외형과 무관하게 플레이 없이도 돌려 볼 수 있습니다.
    /// </summary>
    public class ProbeFlight
    {
        private const int _lengthSamples = 16;

        private readonly ProbeFlightSettings _settings;
        private readonly float[] _cumulativeLengths = new float[_lengthSamples + 1];

        private Vector3 _start;             // 곡선 시작점, 출발하거나 목적지를 바꾼 순간의 위치
        private Vector3 _startHandle;       // 시작점에서 떠오르는 방향의 손잡이
        private float _arcHeight;           // 도착 지점 위 손잡이 높이
        private float _speed;               // 지금 속도, 목적지를 바꿔도 이어짐
        private float _travelled;           // 지금 곡선 위에서 온 거리
        private float _parameter;           // 마지막으로 계산한 곡선 위치 (0~1)

        /// <summary> 내려앉아 있는 천체. 비행 중이면 null </summary>
        public CelestialBody CurrentBody { get; private set; }

        /// <summary> 가고 있는 천체. 내려앉아 있으면 null </summary>
        public CelestialBody Destination { get; private set; }

        /// <summary> 비행 중인지 여부 </summary>
        public bool IsFlying => Destination != null;

        /// <summary> 탐사선 위치 (외형 바닥 기준) </summary>
        public Vector3 Position { get; private set; }

        /// <summary> 탐사선 회전 (앞 = +Z) </summary>
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        public ProbeFlight(ProbeFlightSettings settings, CelestialBody startBody)
        {
            _settings = settings;
            Land(startBody);
        }

        /// <summary>
        /// 천체로 출발합니다. 비행 중이면 지금 속도와 진행 방향을 이어받아 새 곡선을 만듭니다.
        /// </summary>
        /// <returns> 이미 그 천체에 내려앉아 있어 날지 않고 바로 도착으로 다룰 때 true </returns>
        public bool FlyTo(CelestialBody body)
        {
            if (body == null || body == Destination)
                return false;
            if (!IsFlying && body == CurrentBody)
                return true;

            // 비행 중 방향을 바꿀 때 아래로 향하던 진행 방향을 그대로 쓰면 곡선이 천체 쪽으로 처지므로, 수평 성분만 남기고 위로 띄운다.
            Vector3 departDirection = Vector3.up;
            if (IsFlying)
            {
                Vector3 flatDirection = Vector3.ProjectOnPlane(GetTangent(_parameter), Vector3.up).normalized;
                departDirection = (flatDirection + Vector3.up).normalized;
            }

            Vector3 end = body.ArrivalPoint.position;
            _start = Position;
            _arcHeight = _settings.GetArcHeight(_start, end);
            _startHandle = _start + departDirection * _arcHeight;
            _travelled = 0f;
            _parameter = 0f;
            CurrentBody = null;
            Destination = body;
            return false;
        }

        /// <summary> 시간을 흘려 위치 · 회전을 갱신합니다. 내려앉아 있으면 도착 지점을 따라갑니다. </summary>
        /// <returns> 이번 호출에서 목적지에 내려앉았으면 true </returns>
        public bool Tick(float deltaTime)
        {
            if (!IsFlying)
            {
                if (CurrentBody != null)
                {
                    SnapTo(CurrentBody.ArrivalPoint);
                }
                return false;
            }

            float length = MeasureLength();
            float remaining = length - _travelled;
            float brakingDistance = _speed * _speed / (2f * _settings.Acceleration);
            _speed = remaining <= brakingDistance
                ? Mathf.Max(_speed - _settings.Acceleration * deltaTime, _settings.MinSpeed)
                : Mathf.Min(_speed + _settings.Acceleration * deltaTime, _settings.MaxSpeed);
            _travelled += _speed * deltaTime;

            if (_travelled >= length)
            {
                Land(Destination);
                return true;
            }

            _parameter = DistanceToParameter(_travelled);
            Position = Evaluate(_parameter);
            Rotation = GetFlightRotation(deltaTime, length - _travelled);
            return false;
        }

        private void Land(CelestialBody body)
        {
            CurrentBody = body;
            Destination = null;
            _speed = 0f;
            if (body != null)
            {
                SnapTo(body.ArrivalPoint);
            }
        }

        private void SnapTo(Transform point)
        {
            Position = point.position;
            Rotation = point.rotation;
        }

        private Quaternion GetFlightRotation(float deltaTime, float remaining)
        {
            Quaternion rotation = Rotation;
            Vector3 tangent = GetTangent(_parameter);
            Vector3 flatTangent = Vector3.ProjectOnPlane(tangent, Vector3.up);

            // 수직으로 떠오르는 순간엔 수평 방향이 없어 바라볼 곳이 정해지지 않으므로 지금 방향을 유지한다.
            if (flatTangent.sqrMagnitude > 0.0001f)
            {
                float pitch = Mathf.Atan2(tangent.y, flatTangent.magnitude) * Mathf.Rad2Deg;
                pitch = Mathf.Clamp(pitch, -_settings.MaxPitchDegrees, _settings.MaxPitchDegrees);
                Quaternion desired = Quaternion.LookRotation(flatTangent) * Quaternion.Euler(-pitch, 0f, 0f);
                rotation = Quaternion.RotateTowards(rotation, desired, _settings.TurnDegreesPerSecond * deltaTime);
            }

            float landingWeight = 1f - Mathf.Clamp01(remaining / _settings.LandingAlignDistance);
            return Quaternion.Slerp(rotation, Destination.ArrivalPoint.rotation, landingWeight);
        }

        // 도착 지점은 공전으로 움직이므로 끝점 두 개는 매번 다시 읽는다.
        private Vector3 Evaluate(float t)
        {
            Vector3 end = Destination.ArrivalPoint.position;
            Vector3 endHandle = end + Vector3.up * _arcHeight;
            float u = 1f - t;
            return u * u * u * _start
                + 3f * u * u * t * _startHandle
                + 3f * u * t * t * endHandle
                + t * t * t * end;
        }

        private Vector3 GetTangent(float t)
        {
            Vector3 end = Destination.ArrivalPoint.position;
            Vector3 endHandle = end + Vector3.up * _arcHeight;
            float u = 1f - t;
            return 3f * u * u * (_startHandle - _start)
                + 6f * u * t * (endHandle - _startHandle)
                + 3f * t * t * (end - endHandle);
        }

        private float MeasureLength()
        {
            Vector3 previous = _start;
            _cumulativeLengths[0] = 0f;
            for (int i = 1; i <= _lengthSamples; i++)
            {
                Vector3 point = Evaluate((float)i / _lengthSamples);
                _cumulativeLengths[i] = _cumulativeLengths[i - 1] + Vector3.Distance(previous, point);
                previous = point;
            }
            return _cumulativeLengths[_lengthSamples];
        }

        // 베지어 매개변수는 거리에 비례하지 않으므로, 구간 길이 표로 "온 거리"를 매개변수로 바꿔 속도를 일정하게 한다.
        private float DistanceToParameter(float distance)
        {
            for (int i = 1; i <= _lengthSamples; i++)
            {
                if (_cumulativeLengths[i] < distance)
                    continue;

                float segment = _cumulativeLengths[i] - _cumulativeLengths[i - 1];
                float fraction = segment > 0f ? (distance - _cumulativeLengths[i - 1]) / segment : 0f;
                return (i - 1 + fraction) / _lengthSamples;
            }
            return 1f;
        }
    }
}
