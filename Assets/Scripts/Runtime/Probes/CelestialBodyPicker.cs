using System;
using System.Collections.Generic;
using Scripts.Runtime.CelestialBodies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Scripts.Runtime.Probes
{
    /// <summary>
    /// 화면을 클릭하거나 터치한 곳의 천체를 찾아 알리는 컴포넌트입니다.
    /// 마우스 · 펜 · 터치를 모두 Pointer 입력 하나로 받고, 누른 손을 뗄 때 한 번 판정합니다.
    /// 꺼져 있는 동안 누른 손은 켜진 뒤에 떼도 고르지 않으므로, 다른 화면에서 누른 입력이 넘어오지 않습니다.
    /// </summary>
    public class CelestialBodyPicker : MonoBehaviour
    {
        private const int _maxHits = 8;

        [SerializeField] private Camera pickCamera;                     // 클릭 위치에서 레이를 쏠 카메라
        [SerializeField, Min(1f)] private float maxRayDistance = 500f;  // 레이 최대 거리

        private readonly RaycastHit[] _hits = new RaycastHit[_maxHits];
        private readonly Dictionary<Collider, CelestialBody> _bodiesByCollider = new();
        private InputAction _pressAction;
        private InputAction _positionAction;
        private bool _isPressTracked;                                   // 켜진 동안 눌러서 뗄 때 고를 입력인지

        public event Action<CelestialBody> OnPicked;                    // 천체를 고름

        private void Awake()
        {
            Debug.Assert(pickCamera != null,
                $"[{nameof(CelestialBodyPicker)}] pickCamera 연결 안 됨: {gameObject.name}", this);

            // Pointer는 마우스 · 펜 · 터치스크린의 공통 부모라 바인딩 하나로 세 입력을 같이 받는다.
            _pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            _positionAction = new InputAction(
                "Position", InputActionType.Value, "<Pointer>/position", expectedControlType: "Vector2");

            // 천체는 씬에 고정으로 놓여 있으므로, 클릭할 때마다 컴포넌트를 찾지 않게 시작할 때 한 번 모아 둔다.
            foreach (CelestialBody body in FindObjectsByType<CelestialBody>(FindObjectsSortMode.None))
            {
                _bodiesByCollider[body.GetComponent<SphereCollider>()] = body;
            }
        }

        private void OnEnable()
        {
            _pressAction.Enable();
            _positionAction.Enable();
        }

        private void OnDisable()
        {
            _isPressTracked = false;
            _pressAction?.Disable();
            _positionAction?.Disable();
        }

        private void OnDestroy()
        {
            _pressAction?.Dispose();
            _positionAction?.Dispose();
        }

        private void Update()
        {
            if (_pressAction.WasPressedThisFrame())
            {
                _isPressTracked = true;
            }
            if (!_pressAction.WasReleasedThisFrame())
                return;
            if (!_isPressTracked)
                return;

            _isPressTracked = false;
            if (pickCamera == null)
                return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            CelestialBody body = FindBodyAt(_positionAction.ReadValue<Vector2>());
            if (body != null)
            {
                OnPicked?.Invoke(body);
            }
        }

        // 탐사선 외형 등 천체가 아닌 콜라이더가 앞을 가려도 뒤의 천체를 고를 수 있게, 맞은 것 중 가장 가까운 천체를 쓴다.
        private CelestialBody FindBodyAt(Vector2 screenPosition)
        {
            Ray ray = pickCamera.ScreenPointToRay(screenPosition);
            int hitCount = Physics.RaycastNonAlloc(
                ray, _hits, maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            CelestialBody closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                if (_hits[i].distance >= closestDistance)
                    continue;
                if (!_bodiesByCollider.TryGetValue(_hits[i].collider, out CelestialBody body))
                    continue;

                closest = body;
                closestDistance = _hits[i].distance;
            }
            return closest;
        }
    }
}
