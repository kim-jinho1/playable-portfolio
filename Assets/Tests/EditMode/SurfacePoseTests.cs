using NUnit.Framework;
using Scripts.Runtime.Landing;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// 구 표면 위치 · 방향 계산(SurfacePose)을 검사하는 테스트 클래스입니다.
    /// 여러 출발 방향에서 돌고 나아간 뒤에도 표면 위에 있고, 앞 방향이 법선에 수직인지 봅니다.
    /// </summary>
    public class SurfacePoseTests
    {
        private const float _radius = 12f;
        private const float _tolerance = 1e-3f;

        private static readonly Vector3[] _ups =
        {
            Vector3.up, Vector3.down, Vector3.right, new(0.3f, 0.9f, -0.2f), new(-0.7f, -0.1f, 0.7f),
        };

        /// <summary> 생성: 법선과 평행한 앞 방향을 주어도 단위 길이이고 서로 수직입니다. </summary>
        [Test]
        public void Constructor_ForwardParallelToUp_StillOrthonormal()
        {
            foreach (Vector3 up in _ups)
            {
                var pose = new SurfacePose(up * 3f, up);
                AssertOrthonormal(pose, $"up={up}");
            }
        }

        /// <summary> R6: 돌기 · 나아가기를 섞어도 위치는 반지름 위, 앞은 법선에 수직입니다. </summary>
        [Test]
        public void TurnAndMove_StaysOnSurface_Orthonormal()
        {
            var center = new Vector3(0f, 0f, 1000f);
            foreach (Vector3 up in _ups)
            {
                var pose = new SurfacePose(up, Vector3.forward + Vector3.right * 0.3f);
                for (int i = 0; i < 200; i++)
                {
                    pose = pose.Turn(17f).MoveForward(0.9f, _radius);
                    Vector3 position = pose.GetPosition(center, _radius);
                    Assert.AreEqual(_radius, (position - center).magnitude, _tolerance, $"up={up} 단계 {i}: 표면에서 벗어남");
                    AssertOrthonormal(pose, $"up={up} 단계 {i}");
                }
            }
        }

        /// <summary> R6: 한 둘레(2πr)만큼 곧장 나아가면 제자리 · 같은 방향으로 돌아옵니다. </summary>
        [Test]
        public void MoveFullCircumference_ReturnsToStart()
        {
            foreach (Vector3 up in _ups)
            {
                var start = new SurfacePose(up, Vector3.forward);
                SurfacePose pose = start;
                for (int i = 0; i < 100; i++)
                {
                    pose = pose.MoveForward(2f * Mathf.PI * _radius / 100f, _radius);
                }
                Assert.Less(Vector3.Distance(start.Up, pose.Up), _tolerance, $"up={up}: 제자리가 아님");
                Assert.Less(Vector3.Distance(start.Forward, pose.Forward), _tolerance, $"up={up}: 방향이 다름");
            }
        }

        /// <summary> 나아가기: 표면을 따라 간 거리(호 길이)가 요청한 거리와 같고, 앞 방향 쪽으로 갑니다. </summary>
        [Test]
        public void MoveForward_ArcLengthAndDirection()
        {
            var start = new SurfacePose(Vector3.up, Vector3.forward);
            SurfacePose moved = start.MoveForward(3f, _radius);

            float arc = Vector3.Angle(start.Up, moved.Up) * Mathf.Deg2Rad * _radius;
            Assert.AreEqual(3f, arc, _tolerance, "호 길이가 다름");
            Assert.Greater(moved.Up.z, 0f, "앞(+Z) 쪽으로 가지 않음");

            SurfacePose back = moved.MoveForward(-3f, _radius);
            Assert.Less(Vector3.Distance(start.Up, back.Up), _tolerance, "뒤로 같은 거리를 가도 제자리가 아님");
        }

        /// <summary> 돌기: 양수는 위에서 볼 때 오른쪽, 360도면 제자리 방향입니다. </summary>
        [Test]
        public void Turn_PositiveIsRight_FullTurnReturns()
        {
            var start = new SurfacePose(Vector3.up, Vector3.forward);
            Assert.Less(Vector3.Distance(Vector3.right, start.Turn(90f).Forward), _tolerance, "90도 돌아도 오른쪽이 아님");
            Assert.Less(Vector3.Distance(start.Forward, start.Turn(360f).Forward), _tolerance, "360도 돌아도 제자리 방향이 아님");
        }

        /// <summary> 회전: 회전의 앞 · 위가 Forward · Up과 같습니다. </summary>
        [Test]
        public void Rotation_MatchesForwardAndUp()
        {
            var pose = new SurfacePose(new Vector3(0.3f, 0.9f, -0.2f), Vector3.right);
            Assert.Less(Vector3.Distance(pose.Forward, pose.Rotation * Vector3.forward), _tolerance);
            Assert.Less(Vector3.Distance(pose.Up, pose.Rotation * Vector3.up), _tolerance);
        }

        private static void AssertOrthonormal(SurfacePose pose, string label)
        {
            Assert.AreEqual(1f, pose.Up.magnitude, _tolerance, $"{label}: Up 길이");
            Assert.AreEqual(1f, pose.Forward.magnitude, _tolerance, $"{label}: Forward 길이");
            Assert.AreEqual(0f, Vector3.Dot(pose.Up, pose.Forward), _tolerance, $"{label}: 수직 아님");
        }
    }
}
