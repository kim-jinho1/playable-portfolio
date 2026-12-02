using System;
using Scripts.Runtime.CelestialBodies;
using UnityEngine;

namespace Scripts.Runtime.Probes
{
    /// <summary>
    /// 탐사선이 지금 어디에 서 있는지 정하고, 천체에 착륙하면 알리는 컴포넌트입니다.
    /// 우주 보기에선 천체의 도착 지점을 따라가고, 워프 중엔 받은 자세 그대로 두며, 착륙하면 받은 표면 자세에 섭니다.
    /// 우주 보기의 작은 행성에선 도착 지점의 월드 크기로, 착륙 행성에선 원래 크기(1)로 섭니다.
    /// 자기 Transform만 움직이고 외형 자식은 참조하지 않으므로, 외형은 "앞 = +Z, 바닥 = 원점"에만 맞추면 됩니다.
    /// </summary>
    public class ProbeMover : MonoBehaviour
    {
        [SerializeField] private CelestialBody startBody;      // 시작할 때 서 있는 천체

        private Transform _followPoint;                         // 우주 보기에서 따라가는 도착 지점, 없으면 받은 자세 그대로
        private Renderer[] _renderers;                          // 게이트 안을 지나는 동안 숨길 외형 (참조를 저장하지 않고 시작할 때 찾음)

        public event Action<CelestialBody> OnArrived;           // 천체에 착륙함

        /// <summary> 서 있는 천체 (우주 보기의 도착 지점 또는 그 천체의 착륙 행성). 워프 중이면 null </summary>
        public CelestialBody CurrentBody { get; private set; }

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            Debug.Assert(startBody != null, $"[{nameof(ProbeMover)}] startBody 연결 안 됨: {gameObject.name}", this);
            if (startBody != null)
            {
                SitOn(startBody);
            }
        }

        // 공전은 Update에서 돌므로, 그 뒤에 도착 지점을 읽어야 한 프레임 늦지 않는다.
        private void LateUpdate()
        {
            if (_followPoint == null)
                return;

            transform.SetPositionAndRotation(_followPoint.position, _followPoint.rotation);
        }

        /// <summary> 우주 보기에서 천체의 도착 지점에 서서 공전 · 자전을 따라갑니다. 크기는 도착 지점의 월드 크기입니다. 착륙이 아니므로 알리지 않습니다. </summary>
        public void SitOn(CelestialBody body)
        {
            CurrentBody = body;
            _followPoint = body.ArrivalPoint;
            transform.SetPositionAndRotation(_followPoint.position, _followPoint.rotation);
            transform.localScale = Vector3.one * _followPoint.lossyScale.x;
        }

        /// <summary> 워프 중 자세 · 크기를 그대로 둡니다. 어느 천체에도 서 있지 않은 상태가 됩니다. </summary>
        public void SetFreePose(Vector3 position, Quaternion rotation, float scale)
        {
            CurrentBody = null;
            _followPoint = null;
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one * scale;
        }

        /// <summary> 외형을 보이거나 숨깁니다. 게이트 사이를 지나는 동안 숨깁니다. </summary>
        public void SetVisible(bool isVisible)
        {
            _renderers ??= GetComponentsInChildren<Renderer>(true);
            foreach (Renderer part in _renderers)
            {
                if (part != null)
                {
                    part.enabled = isVisible;
                }
            }
        }

        /// <summary> 천체의 착륙 행성 위 자세에 서고 OnArrived를 한 번 알립니다. </summary>
        public void LandOn(CelestialBody body, Vector3 position, Quaternion rotation)
        {
            CurrentBody = body;
            _followPoint = null;
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one;
            OnArrived?.Invoke(body);
        }
    }
}
