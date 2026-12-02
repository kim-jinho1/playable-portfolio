using System.Linq;
using NUnit.Framework;
using Scripts.Runtime.CelestialBodies;
using Scripts.Runtime.Expedition;
using Scripts.Runtime.Landing;
using Scripts.Runtime.Probes;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// 메인 씬의 탐사 흐름 연결(탐사선 · 감독 · 카메라 · 착륙 행성)을 검사하는 테스트 클래스입니다.
    /// 플레이하지 않고 씬 · 프리팹에 저장된 참조와 배치만 봅니다.
    /// </summary>
    public class ExpeditionSceneTests
    {
        private const string _scenePath = "Assets/Scenes/Main.unity";
        private const string _probePrefabPath = "Assets/Prefabs/Probes/Probe.prefab";
        private const float _landingRadius = 12f;

        private Scene _scene;
        private bool _isOpenedByTest;

        /// <summary> 메인 씬을 엽니다(이미 열려 있으면 그대로 씁니다). </summary>
        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _scene = SceneManager.GetSceneByPath(_scenePath);
            _isOpenedByTest = !_scene.isLoaded;
            if (_isOpenedByTest)
            {
                _scene = EditorSceneManager.OpenScene(_scenePath, OpenSceneMode.Additive);
            }
        }

        /// <summary> 테스트가 연 씬만 닫습니다. </summary>
        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            if (_isOpenedByTest && _scene.isLoaded)
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        /// <summary> 탐사선은 씬에 하나이고 모항에서 시작합니다. </summary>
        [Test]
        public void Scene_HasOneProbe_StartingAtHomePort()
        {
            ProbeMover[] movers = FindInScene<ProbeMover>();
            Assert.AreEqual(1, movers.Length, "씬의 탐사선 수가 1이 아님");

            var startBody = (CelestialBody)new SerializedObject(movers[0]).FindProperty("startBody").objectReferenceValue;
            Assert.IsNotNull(startBody, "시작 천체가 비어 있음");
            Assert.AreEqual(CelestialKindEnum.HomePort, startBody.Data.Kind, "시작 천체가 모항이 아님");
        }

        /// <summary> 이동 컴포넌트는 외형(Visual) 아래 오브젝트를 참조하지 않습니다. </summary>
        [Test]
        public void ProbePrefab_MoverDoesNotReferenceVisual()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_probePrefabPath);
            Assert.IsNotNull(prefab, "탐사선 프리팹이 없음");
            Transform visual = prefab.transform.Find("Visual");
            Assert.IsNotNull(visual, "외형 자리(Visual)가 없음");

            var mover = prefab.GetComponent<ProbeMover>();
            Assert.IsNotNull(mover, "탐사선 루트에 ProbeMover가 없음");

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
                    $"ProbeMover.{property.propertyPath}가 외형 아래 오브젝트를 참조함");
            }
        }

        /// <summary> R8 · R7: 감독이 하나 있고 입력 · 탐사선 · 카메라 · 이펙트 · 버튼이 모두 연결돼 있습니다. </summary>
        [Test]
        public void Director_AllReferencesAssigned()
        {
            ExpeditionDirector[] directors = FindInScene<ExpeditionDirector>();
            Assert.AreEqual(1, directors.Length, "감독 수가 1이 아님");
            AssertAllReferencesAssigned(directors[0]);
            AssertAllReferencesAssigned(FindInScene<ExpeditionCameraRig>().Single());
        }

        /// <summary> R2 · R9 · R11: 착륙 행성은 6개 천체와 1:1이고, 항성계 밖(카메라 먼 평면 너머)에 있으며 천체 컴포넌트가 없습니다. </summary>
        [Test]
        public void LandingSite_MapsEveryBodyOnce_FarFromStarSystem()
        {
            CelestialBody[] bodies = FindInScene<CelestialBody>();
            LandingSite site = FindInScene<LandingSite>().Single();

            SerializedProperty entries = new SerializedObject(site).FindProperty("entries");
            var mappedBodies = new CelestialBody[entries.arraySize];
            var planets = new LandingPlanet[entries.arraySize];
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                mappedBodies[i] = (CelestialBody)entry.FindPropertyRelative("<Body>k__BackingField").objectReferenceValue;
                planets[i] = (LandingPlanet)entry.FindPropertyRelative("<Planet>k__BackingField").objectReferenceValue;
                Assert.IsNotNull(mappedBodies[i], $"표 {i}번 천체가 비어 있음");
                Assert.IsNotNull(planets[i], $"표 {i}번 착륙 행성이 비어 있음");
            }

            CollectionAssert.AreEquivalent(bodies, mappedBodies, "천체와 표의 천체가 1:1이 아님");
            CollectionAssert.AllItemsAreUnique(planets, "같은 착륙 행성을 두 천체가 씀");

            // 테스트 실행기가 따로 여는 빈 씬에도 Main Camera가 있을 수 있어 Camera.main 대신 이 씬의 카메라를 쓴다.
            float farClip = FindInScene<Camera>().Single(cam => cam.CompareTag("MainCamera")).farClipPlane;
            foreach (LandingPlanet planet in planets)
            {
                Assert.IsNull(planet.GetComponentInChildren<CelestialBody>(true), $"{planet.name}에 천체 컴포넌트가 있음");
                Assert.IsFalse(planet.gameObject.activeSelf, $"{planet.name}이 켜진 채로 저장됨");
                Assert.AreEqual(_landingRadius, planet.SurfaceRadius, 0.001f, $"{planet.name} 표면 반지름");
                foreach (CelestialBody body in bodies)
                {
                    float gap = Vector3.Distance(planet.Center, body.transform.position) - planet.SurfaceRadius * 3f;
                    Assert.Greater(gap, farClip, $"{planet.name}이 {body.name}과 같은 화면에 보일 만큼 가까움");
                }
            }
        }

        /// <summary> R1′ · R7′ · R12: 천체마다 표면에 게이트가 하나, 착륙 행성마다 하나 있고, 게이트 바닥이 표면에서 뜨지 않고 우주 보기 도착 지점이 모델 표면에 닿으며 콜라이더가 없습니다(천체 고르기에 안 걸림). </summary>
        [Test]
        public void Gates_OnePerBodyAndLandingPlanet_TouchSurface()
        {
            LandingSite site = FindInScene<LandingSite>().Single();
            SerializedProperty entries = new SerializedObject(site).FindProperty("entries");
            var gates = new System.Collections.Generic.List<WarpGate>();
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                var body = (CelestialBody)entry.FindPropertyRelative("<Body>k__BackingField").objectReferenceValue;
                var spaceGate = (WarpGate)entry.FindPropertyRelative("<SpaceGate>k__BackingField").objectReferenceValue;
                var planet = (LandingPlanet)entry.FindPropertyRelative("<Planet>k__BackingField").objectReferenceValue;

                Assert.IsNotNull(spaceGate, $"{body.name}: 우주 보기 게이트가 비어 있음");
                Assert.IsTrue(spaceGate.transform.IsChildOf(body.transform), $"{body.name}: 게이트가 천체를 따라 공전하지 않음");
                Assert.AreEqual(1, body.GetComponentsInChildren<WarpGate>(true).Length, $"{body.name}: 게이트가 하나가 아님");
                Vector3 center = body.transform.position;
                Assert.LessOrEqual(Vector3.Distance(spaceGate.transform.position, center), MeasureBodySurface(body, spaceGate.transform.position - center) + 0.01f,
                    $"{body.name}: 게이트 바닥이 표면에서 뜸");
                Assert.AreEqual(MeasureBodySurface(body, body.ArrivalPoint.position - center), Vector3.Distance(body.ArrivalPoint.position, center), 0.02f,
                    $"{body.name}: 도착 지점이 표면에서 뜨거나 묻힘");

                Assert.IsNotNull(planet.Gate, $"{planet.name}: 게이트가 비어 있음");
                Assert.IsTrue(planet.Gate.transform.IsChildOf(planet.transform), $"{planet.name}: 게이트가 착륙 행성 밖에 있음");
                Assert.LessOrEqual(Vector3.Distance(planet.Gate.transform.position, planet.Center), MeasureSurfaceDistance(planet, (planet.Gate.transform.position - planet.Center).normalized) + 0.01f,
                    $"{planet.name}: 게이트 바닥이 표면에서 뜸");

                gates.Add(spaceGate);
                gates.Add(planet.Gate);
            }

            CollectionAssert.AllItemsAreUnique(gates, "같은 게이트를 두 곳이 씀");
            foreach (WarpGate gate in gates)
            {
                Assert.IsNull(gate.GetComponentInChildren<Collider>(true), $"{gate.name}에 콜라이더가 있음");
            }
        }

        /// <summary> R3 · R6: 착륙 지점은 표면 반지름 위에 있고, 그 방향의 모델 표면과 맞닿습니다(로버가 뜨거나 묻히지 않음). </summary>
        [Test]
        public void LandingPoints_TouchModelSurface()
        {
            foreach (LandingPlanet planet in FindInScene<LandingPlanet>())
            {
                SurfacePose pose = planet.LandingPose;
                Vector3 landing = planet.GetPosition(pose);
                float surface = MeasureSurfaceDistance(planet, pose.Up);
                Assert.AreEqual(planet.SurfaceRadius, surface, 0.05f, $"{planet.name}: 착륙 지점 표면 높이가 반지름과 다름");
                Assert.AreEqual(planet.SurfaceRadius, Vector3.Distance(landing, planet.Center), 0.001f);
            }
        }

        /// <summary> R11 · R3: 우주 보기 가상 카메라가 04 카메라 자세와 같고, 시작할 때 가장 높은 우선순위입니다. </summary>
        [Test]
        public void SpaceCamera_MatchesStarSystemCamera()
        {
            ExpeditionCameraRig rig = FindInScene<ExpeditionCameraRig>().Single();
            var serialized = new SerializedObject(rig);
            var space = (CinemachineCamera)serialized.FindProperty("spaceCamera").objectReferenceValue;
            var landed = (CinemachineCamera)serialized.FindProperty("landedCamera").objectReferenceValue;

            Assert.AreEqual(new Vector3(0f, 39.09f, -57.80f).ToString("F2"), space.transform.position.ToString("F2"), "우주 보기 위치가 04와 다름");
            Assert.AreEqual(36f, space.transform.eulerAngles.x, 0.01f, "우주 보기 내려다보는 각이 04와 다름");
            Assert.AreEqual(40f, space.Lens.FieldOfView, 0.01f, "우주 보기 시야각이 04와 다름");
            Assert.Greater((int)space.Priority, (int)landed.Priority);
        }

        /// <summary> R4 · R7: 착륙하면 OnArrived가 그 천체로 한 번 나가고, 우주 보기로 돌아오면 그 천체 도착 지점에 섭니다. </summary>
        [Test]
        public void ProbeMover_LandOnceThenSitOnArrivalPoint()
        {
            var bodyObject = new GameObject("TestBody", typeof(SphereCollider));
            var probeObject = new GameObject("TestProbe");
            try
            {
                bodyObject.transform.position = new Vector3(3f, 0f, 4f);
                var arrival = new GameObject("ArrivalPoint").transform;
                arrival.SetParent(bodyObject.transform, false);
                arrival.localPosition = Vector3.up * 2f;
                var body = bodyObject.AddComponent<CelestialBody>();
                var serializedBody = new SerializedObject(body);
                serializedBody.FindProperty("<ArrivalPoint>k__BackingField").objectReferenceValue = arrival;
                serializedBody.ApplyModifiedPropertiesWithoutUndo();

                var mover = probeObject.AddComponent<ProbeMover>();
                int arrivals = 0;
                CelestialBody arrivedBody = null;
                mover.OnArrived += arrived =>
                {
                    arrivals++;
                    arrivedBody = arrived;
                };

                mover.SetFreePose(Vector3.one * 100f, Quaternion.identity, 1f);
                Assert.IsNull(mover.CurrentBody, "워프 중인데 서 있는 천체가 있음");
                Assert.AreEqual(0, arrivals, "워프 중 자세만 바꿨는데 도착을 알림");

                var landing = new Vector3(0f, 12f, 1000f);
                mover.LandOn(body, landing, Quaternion.identity);
                Assert.AreEqual(1, arrivals, "착륙 알림이 한 번이 아님");
                Assert.AreSame(body, arrivedBody, "알린 천체가 착륙한 천체가 아님");
                Assert.AreEqual(landing, probeObject.transform.position);

                mover.SitOn(body);
                Assert.AreEqual(1, arrivals, "우주 보기로 돌아왔는데 도착을 또 알림");
                Assert.AreSame(body, mover.CurrentBody);
                Assert.AreEqual(arrival.position, probeObject.transform.position, "돌아온 탐사선이 도착 지점에 있지 않음");
            }
            finally
            {
                Object.DestroyImmediate(probeObject);
                Object.DestroyImmediate(bodyObject);
            }
        }

        private T[] FindInScene<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true)).ToArray();
        }

        private static void AssertAllReferencesAssigned(Object target)
        {
            SerializedProperty property = new SerializedObject(target).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.propertyPath == "m_Script")
                    continue;

                Assert.IsNotNull(property.objectReferenceValue, $"{target.GetType().Name}.{property.propertyPath} 연결 안 됨");
            }
        }

        // 천체 외형 메시에 잠깐 콜라이더를 붙여 바깥에서 레이를 쏴 그 방향 표면까지 거리를 잰다(게이트 메시는 뺀다. 탐사선은 천체 자식이 아님).
        private static float MeasureBodySurface(CelestialBody body, Vector3 direction)
        {
            Vector3 center = body.transform.position;
            Vector3 dir = direction.normalized;
            float farthest = -1f;
            foreach (MeshFilter filter in body.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.GetComponentInParent<WarpGate>() != null)
                    continue;

                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                if (collider.Raycast(new Ray(center + dir * 100f, -dir), out RaycastHit hit, 200f))
                {
                    farthest = Mathf.Max(farthest, Vector3.Distance(hit.point, center));
                }
                Object.DestroyImmediate(collider);
            }
            return farthest;
        }

        // 착륙 행성은 꺼진 채 저장돼 있으므로, 잠깐 복제해 켜고 모델 메시에 레이를 쏴 표면까지 거리를 잰다.
        private static float MeasureSurfaceDistance(LandingPlanet planet, Vector3 direction)
        {
            GameObject copy = Object.Instantiate(planet.gameObject, planet.Center + Vector3.right * 5000f, planet.transform.rotation);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.SetActive(true);
            try
            {
                foreach (MeshFilter filter in copy.GetComponentsInChildren<MeshFilter>())
                {
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                }
                Physics.SyncTransforms();

                Vector3 center = copy.transform.position;
                float farthest = -1f;
                float reach = planet.SurfaceRadius * 3f;
                foreach (RaycastHit hit in Physics.RaycastAll(center + direction * reach, -direction, reach))
                {
                    if (hit.collider.transform.IsChildOf(copy.transform))
                    {
                        farthest = Mathf.Max(farthest, Vector3.Distance(hit.point, center));
                    }
                }
                return farthest;
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }
    }
}
