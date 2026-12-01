using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Scripts.Runtime.CelestialBodies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// 메인 씬의 항성계 배치를 확인하는 테스트 클래스입니다.
    /// 천체와 데이터의 연결, 클릭·도착에 필요한 부품, 공전 중에도 한 화면에 다 보이는지를 검사합니다.
    /// </summary>
    public class StarSystemSceneTests
    {
        private const string _scenePath = "Assets/Scenes/Main.unity";
        private const string _catalogPath = "Assets/Data/CelestialCatalog.asset";
        private const float _targetAspect = 16f / 9f;
        private const float _viewportMargin = 0.02f;
        private const int _angleStepDegrees = 10;
        private const float _simulatedSeconds = 3600f;
        private const float _simulationStepSeconds = 1f;

        private Scene _scene;
        private bool _openedByTest;
        private CelestialBody[] _bodies;
        private Transform[] _orbitPivots;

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

            // 공전 = 자식에 천체를 둔 회전기. 천체 외형에 붙은 자전 회전기는 천체 아래에 있어 제외된다.
            _orbitPivots = _scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<YAxisRotator>())
                .Where(rotator => rotator.GetComponentInParent<CelestialBody>() == null
                    && rotator.GetComponentInChildren<CelestialBody>() != null)
                .Select(rotator => rotator.transform)
                .ToArray();
        }

        /// <summary> 테스트가 연 씬만 닫습니다. 사용자가 열어 둔 씬은 그대로 둡니다. </summary>
        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            if (_openedByTest && _scene.isLoaded)
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        /// <summary> R2: 씬의 천체 6개가 서로 다른 데이터를 참조하고, 그 집합이 카탈로그와 같습니다. </summary>
        [Test]
        public void Bodies_ReferenceEveryCatalogEntryOnce()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CelestialCatalogSO>(_catalogPath);
            Assert.IsNotNull(catalog, "카탈로그가 없습니다");

            List<AbstractCelestialBodySO> sceneData = _bodies.Select(body => body.Data).ToList();
            Assert.AreEqual(6, _bodies.Length, "씬의 천체 수가 6이 아닙니다");
            Assert.IsFalse(sceneData.Contains(null), "데이터가 빈 천체가 있습니다");
            Assert.AreEqual(sceneData.Count, sceneData.Distinct().Count(), "같은 데이터를 두 천체가 참조합니다");
            CollectionAssert.AreEquivalent(catalog.Bodies, sceneData, "씬의 천체 데이터와 카탈로그가 다릅니다");
        }

        /// <summary> R4: 모든 천체에 켜진 클릭 콜라이더와 자기 아래의 도착 지점이 있습니다. </summary>
        [Test]
        public void Bodies_HaveColliderAndArrivalPoint()
        {
            foreach (CelestialBody body in _bodies)
            {
                var sphere = body.GetComponent<SphereCollider>();
                Assert.IsTrue(sphere != null && sphere.enabled, $"[{body.name}] 클릭 콜라이더가 없거나 꺼져 있습니다");
                Assert.IsNotNull(body.ArrivalPoint, $"[{body.name}] 도착 지점이 없습니다");
                Assert.IsTrue(body.ArrivalPoint.IsChildOf(body.transform), $"[{body.name}] 도착 지점이 천체 밖에 있습니다");
            }
        }

        /// <summary> R1·R6: 궤도마다 모든 각도에서 6개 천체의 외형이 16:9 메인 카메라 화면 안에 있습니다. </summary>
        [Test]
        public void Bodies_StayOnScreen_AtEveryOrbitAngle()
        {
            Camera camera = _scene.GetRootGameObjects()
                .Select(go => go.GetComponentInChildren<Camera>())
                .FirstOrDefault(cam => cam != null && cam.CompareTag("MainCamera"));
            Assert.IsNotNull(camera, "메인 카메라가 없습니다");
            Assert.Greater(_orbitPivots.Length, 0, "공전 궤도가 없습니다");

            camera.aspect = _targetAspect;
            Quaternion[] startRotations = _orbitPivots.Select(pivot => pivot.localRotation).ToArray();
            try
            {
                for (int angle = 0; angle < 360; angle += _angleStepDegrees)
                {
                    for (int i = 0; i < _orbitPivots.Length; i++)
                    {
                        _orbitPivots[i].localRotation = startRotations[i] * Quaternion.Euler(0f, angle, 0f);
                    }

                    foreach (CelestialBody body in _bodies)
                    {
                        Assert.IsTrue(IsInsideViewport(camera, GetVisualBounds(body)),
                            $"[{body.name}] 궤도 {angle}도에서 화면 밖으로 나갑니다");
                    }
                }
            }
            finally
            {
                for (int i = 0; i < _orbitPivots.Length; i++)
                {
                    _orbitPivots[i].localRotation = startRotations[i];
                }
                camera.ResetAspect();
            }
        }

        /// <summary> R6: 실제 공전 속도로 1시간을 돌려도 천체끼리 클릭 콜라이더가 겹치지 않습니다. </summary>
        [Test]
        public void Bodies_NeverOverlap_WhileOrbiting()
        {
            float[] speeds = _orbitPivots.Select(pivot => pivot.GetComponent<YAxisRotator>().DegreesPerSecond).ToArray();
            Quaternion[] startRotations = _orbitPivots.Select(pivot => pivot.localRotation).ToArray();
            try
            {
                for (float time = 0f; time <= _simulatedSeconds; time += _simulationStepSeconds)
                {
                    for (int i = 0; i < _orbitPivots.Length; i++)
                    {
                        _orbitPivots[i].localRotation = startRotations[i] * Quaternion.Euler(0f, speeds[i] * time, 0f);
                    }

                    for (int a = 0; a < _bodies.Length; a++)
                    {
                        for (int b = a + 1; b < _bodies.Length; b++)
                        {
                            Assert.IsFalse(AreCollidersOverlapping(_bodies[a], _bodies[b]),
                                $"[{_bodies[a].name}·{_bodies[b].name}] {time}초에 겹칩니다");
                        }
                    }
                }
            }
            finally
            {
                for (int i = 0; i < _orbitPivots.Length; i++)
                {
                    _orbitPivots[i].localRotation = startRotations[i];
                }
            }
        }

        private static Bounds GetVisualBounds(CelestialBody body)
        {
            Renderer[] renderers = body.GetComponentsInChildren<Renderer>();
            Assert.Greater(renderers.Length, 0, $"[{body.name}] 외형 렌더러가 없습니다");
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        private static bool IsInsideViewport(Camera camera, Bounds bounds)
        {
            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                Vector3 viewport = camera.WorldToViewportPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                bool isInside = viewport.z > 0f
                    && viewport.x >= _viewportMargin && viewport.x <= 1f - _viewportMargin
                    && viewport.y >= _viewportMargin && viewport.y <= 1f - _viewportMargin;
                if (!isInside)
                    return false;
            }
            return true;
        }

        // 콜라이더 반지름에 균일 스케일을 곱한 3D 구 두 개가 닿으면 겹침으로 본다.
        private static bool AreCollidersOverlapping(CelestialBody first, CelestialBody second)
        {
            float firstRadius = GetWorldRadius(first);
            float secondRadius = GetWorldRadius(second);
            float minDistance = firstRadius + secondRadius;
            Vector3 offset = first.transform.position - second.transform.position;
            return offset.sqrMagnitude < minDistance * minDistance;
        }

        private static float GetWorldRadius(CelestialBody body)
            => body.GetComponent<SphereCollider>().radius * body.transform.lossyScale.x;
    }
}
