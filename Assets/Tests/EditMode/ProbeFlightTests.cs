using System.Linq;
using NUnit.Framework;
using Scripts.Runtime.CelestialBodies;
using Scripts.Runtime.Probes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// 메인 씬의 천체 배치에서 탐사선 비행을 시뮬레이션하는 테스트 클래스입니다.
    /// 모든 출발 · 도착 쌍과 비행 중 목적지 변경을 실제 공전 속도와 함께 돌려, 도착 · 이벤트 · 천체 통과 여부를 검사합니다.
    /// </summary>
    public class ProbeFlightTests
    {
        private const string _scenePath = "Assets/Scenes/Main.unity";
        private const string _probePrefabPath = "Assets/Prefabs/Probes/Probe.prefab";
        private const float _step = 1f / 60f;
        private const float _maxFlightSeconds = 12f;
        private const float _probeRadius = 0.7f;
        private const float _insideTolerance = 0.01f;
        private static readonly float[] _retargetFractions = { 0.05f, 0.25f, 0.5f, 0.75f, 0.95f };

        private Scene _scene;
        private bool _openedByTest;
        private CelestialBody[] _bodies;
        private Transform[] _orbitPivots;
        private float[] _orbitSpeeds;
        private Quaternion[] _startRotations;

        /// <summary> 메인 씬을 열고(이미 열려 있으면 그대로 쓰고) 천체와 궤도 중심을 모읍니다. </summary>
        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _scene = SceneManager.GetSceneByPath(_scenePath);
            _openedByTest = !_scene.isLoaded;
            if (_openedByTest)
            {
                _scene = EditorSceneManager.OpenScene(_scenePath, OpenSceneMode.Additive);
            }

            _bodies = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CelestialBody>()).ToArray();
            YAxisRotator[] orbits = _scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<YAxisRotator>())
                .Where(rotator => rotator.GetComponentInParent<CelestialBody>() == null
                    && rotator.GetComponentInChildren<CelestialBody>() != null)
                .ToArray();
            _orbitPivots = orbits.Select(rotator => rotator.transform).ToArray();
            _orbitSpeeds = orbits.Select(rotator => rotator.DegreesPerSecond).ToArray();
            _startRotations = _orbitPivots.Select(pivot => pivot.localRotation).ToArray();
        }

        /// <summary> 궤도를 처음 각도로 되돌리고, 테스트가 연 씬만 닫습니다. </summary>
        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            ResetOrbits();
            if (_openedByTest && _scene.isLoaded)
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        /// <summary> 각 테스트 전에 궤도를 처음 각도로 되돌립니다. </summary>
        [SetUp]
        public void SetUp()
        {
            ResetOrbits();
        }

        /// <summary> R1: 씬에 탐사선이 하나 있고, 시작 천체가 모항입니다. </summary>
        [Test]
        public void Scene_HasOneProbe_StartingAtHomePort()
        {
            ProbeMover[] movers = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<ProbeMover>()).ToArray();
            Assert.AreEqual(1, movers.Length, "씬의 탐사선 수가 1이 아닙니다");

            var startBody = (CelestialBody)new SerializedObject(movers[0]).FindProperty("startBody").objectReferenceValue;
            Assert.IsNotNull(startBody, "시작 천체가 비어 있습니다");
            Assert.AreEqual(CelestialKindEnum.HomePort, startBody.Data.Kind, "시작 천체가 모항이 아닙니다");
        }

        /// <summary> R2·R5·R7: 모든 천체 쌍에서 제한 시간 안에 도착하고, 도착이 한 번만 알려지며, 다른 천체를 통과하지 않습니다. </summary>
        [Test]
        public void EveryPair_Arrives_WithoutPassingThroughBodies()
        {
            foreach (CelestialBody from in _bodies)
            {
                foreach (CelestialBody to in _bodies.Where(body => body != from))
                {
                    ResetOrbits();
                    var flight = new ProbeFlight(new ProbeFlightSettings(), from);
                    Assert.IsFalse(flight.FlyTo(to), $"[{from.name}→{to.name}] 출발하지 않고 바로 도착했습니다");

                    float seconds = Simulate(flight, from, to, $"{from.name}→{to.name}");
                    Assert.Less(seconds, _maxFlightSeconds, $"[{from.name}→{to.name}] 제한 시간 안에 도착하지 않았습니다");
                }
            }
        }

        /// <summary> R4·R7: 비행 5/25/50/75/95% 지점에서 다른 천체로 바꿔도 위치가 튀지 않고 새 목적지에 도착하며, 천체를 통과하지 않습니다. </summary>
        [Test]
        public void Retarget_MidFlight_ArrivesAtNewDestination()
        {
            foreach (CelestialBody from in _bodies)
            {
                foreach (CelestialBody to in _bodies.Where(body => body != from))
                {
                    ResetOrbits();
                    var measure = new ProbeFlight(new ProbeFlightSettings(), from);
                    measure.FlyTo(to);
                    float totalSeconds = Simulate(measure, from, to, $"{from.name}→{to.name}");

                    foreach (float fraction in _retargetFractions)
                    {
                        foreach (CelestialBody next in _bodies.Where(body => body != to))
                        {
                            string label = $"{from.name}→{to.name}({fraction:P0})→{next.name}";
                            ResetOrbits();
                            var flight = new ProbeFlight(new ProbeFlightSettings(), from);
                            flight.FlyTo(to);
                            int retargetStep = Mathf.FloorToInt(totalSeconds * fraction / _step);
                            for (int i = 0; i < retargetStep; i++)
                            {
                                AdvanceOrbits(_step);
                                Assert.IsFalse(flight.Tick(_step), $"[{label}] 바꾸기 전에 도착했습니다");
                            }

                            Vector3 before = flight.Position;
                            Assert.IsFalse(flight.FlyTo(next), $"[{label}] 비행 중인데 바로 도착했습니다");
                            Assert.AreEqual(before, flight.Position, $"[{label}] 목적지를 바꾸는 순간 위치가 바뀌었습니다");

                            // 착지 직전에 바꾸면 버린 목적지 표면 바로 위에서 떠나므로, 그 천체도 안으로 들어가지 않는지만 본다.
                            float seconds = Simulate(flight, from, next, label, to);
                            Assert.Less(seconds, _maxFlightSeconds, $"[{label}] 제한 시간 안에 도착하지 않았습니다");
                        }
                    }
                }
            }
        }

        /// <summary> 예외: 내려앉은 천체를 다시 고르면 날지 않고 도착으로, 비행 중 지금 목적지를 다시 고르면 무시합니다. </summary>
        [Test]
        public void SameBody_Reselected_IsHandled()
        {
            CelestialBody first = _bodies[0];
            CelestialBody second = _bodies[1];
            var flight = new ProbeFlight(new ProbeFlightSettings(), first);

            Assert.IsTrue(flight.FlyTo(first), "내려앉은 천체를 다시 골랐는데 도착으로 다루지 않았습니다");
            Assert.IsFalse(flight.IsFlying, "내려앉은 천체를 다시 골랐는데 날기 시작했습니다");

            flight.FlyTo(second);
            for (int i = 0; i < 30; i++)
            {
                flight.Tick(_step);
            }
            Vector3 before = flight.Position;
            Assert.IsFalse(flight.FlyTo(second), "비행 중 같은 목적지를 골랐는데 도착으로 다뤘습니다");
            Assert.AreSame(second, flight.Destination, "비행 중 같은 목적지를 골랐는데 목적지가 바뀌었습니다");
            Assert.AreEqual(before, flight.Position, "비행 중 같은 목적지를 골랐는데 위치가 바뀌었습니다");
        }

        /// <summary> R6: 내려앉은 뒤 천체가 공전하면 탐사선이 도착 지점을 따라갑니다. </summary>
        [Test]
        public void Landed_FollowsOrbitingBody()
        {
            Assert.Greater(_orbitPivots.Length, 0, "공전 궤도가 없습니다");
            CelestialBody orbiting = _orbitPivots[0].GetComponentInChildren<CelestialBody>();
            var flight = new ProbeFlight(new ProbeFlightSettings(), orbiting);

            _orbitPivots[0].localRotation = _startRotations[0] * Quaternion.Euler(0f, 90f, 0f);
            flight.Tick(_step);

            Assert.That(Vector3.Distance(flight.Position, orbiting.ArrivalPoint.position), Is.LessThan(0.0001f),
                "내려앉은 탐사선이 공전하는 도착 지점을 따라가지 않았습니다");
        }

        /// <summary> R8: 탐사선 프리팹의 이동 컴포넌트가 외형 아래 오브젝트를 참조하지 않습니다(외형을 바꿔도 끊기는 참조가 없음). </summary>
        [Test]
        public void ProbePrefab_MoverDoesNotReferenceVisual()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_probePrefabPath);
            Assert.IsNotNull(prefab, "탐사선 프리팹이 없습니다");
            Transform visual = prefab.transform.Find("Visual");
            Assert.IsNotNull(visual, "외형 자리(Visual)가 없습니다");

            var mover = prefab.GetComponent<ProbeMover>();
            Assert.IsNotNull(mover, "탐사선 루트에 ProbeMover가 없습니다");

            SerializedProperty property = new SerializedObject(mover).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null)
                    continue;

                Transform referenced = property.objectReferenceValue switch
                {
                    GameObject go => go.transform,
                    Component component => component.transform,
                    _ => null,
                };
                Assert.IsFalse(referenced != null && referenced.IsChildOf(visual),
                    $"ProbeMover.{property.propertyPath}가 외형 아래 오브젝트를 참조합니다");
            }
        }

        // 도착할 때까지 돌리며 매 단계 천체와의 거리를 검사하고, 걸린 시간을 돌려준다.
        private float Simulate(ProbeFlight flight, CelestialBody from, CelestialBody to, string label, CelestialBody abandoned = null)
        {
            int arrivals = 0;
            float seconds = 0f;
            while (seconds < _maxFlightSeconds && arrivals == 0)
            {
                Vector3 before = flight.Position;
                AdvanceOrbits(_step);
                if (flight.Tick(_step))
                {
                    arrivals++;
                }
                seconds += _step;

                if (arrivals == 0)
                {
                    float maxStep = new ProbeFlightSettings().MaxSpeed * _step * 1.5f + 0.05f;
                    Assert.LessOrEqual(Vector3.Distance(before, flight.Position), maxStep, $"[{label}] {seconds:F2}초에 위치가 튑니다");
                }
                AssertClearance(flight.Position, from, to, abandoned, $"[{label}] {seconds:F2}초");
            }

            Assert.AreEqual(1, arrivals, $"[{label}] 도착 횟수가 1이 아닙니다");
            Assert.AreSame(to, flight.CurrentBody, $"[{label}] 다른 천체에 내려앉았습니다");
            Assert.That(Vector3.Distance(flight.Position, to.ArrivalPoint.position), Is.LessThan(0.0001f),
                $"[{label}] 도착 지점에 내려앉지 않았습니다");

            // 도착한 뒤 한 번 더 돌려도 도착을 다시 알리지 않아야 한다.
            AdvanceOrbits(_step);
            Assert.IsFalse(flight.Tick(_step), $"[{label}] 도착을 두 번 알렸습니다");
            return seconds;
        }

        // 출발 · 도착 · 버린 목적지는 표면 가까이 있을 수 있으므로 안으로 들어가지 않는지만, 나머지는 탐사선 크기만큼 떨어졌는지 본다.
        private void AssertClearance(Vector3 position, CelestialBody from, CelestialBody to, CelestialBody abandoned, string label)
        {
            foreach (CelestialBody body in _bodies)
            {
                float radius = GetWorldRadius(body);
                bool isEndpoint = body == from || body == to || body == abandoned;
                float minDistance = isEndpoint ? radius - _insideTolerance : radius + _probeRadius;
                float distance = Vector3.Distance(position, body.transform.position);
                Assert.GreaterOrEqual(distance, minDistance, $"{label}: {body.name}에 닿습니다 (거리 {distance:F2})");
            }
        }

        private void AdvanceOrbits(float deltaTime)
        {
            for (int i = 0; i < _orbitPivots.Length; i++)
            {
                _orbitPivots[i].Rotate(0f, _orbitSpeeds[i] * deltaTime, 0f, Space.Self);
            }
        }

        private void ResetOrbits()
        {
            for (int i = 0; i < _orbitPivots.Length; i++)
            {
                _orbitPivots[i].localRotation = _startRotations[i];
            }
        }

        private static float GetWorldRadius(CelestialBody body)
            => body.GetComponent<SphereCollider>().radius * body.transform.lossyScale.x;
    }
}
