using NUnit.Framework;
using Scripts.Runtime.Expedition;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// 게이트 길(GatePath)을 검사하는 테스트 클래스입니다.
    /// 처음 · 끝 점, 표면 아래로 내려가지 않음, 방향이 끊기지 않음을 봅니다.
    /// </summary>
    public class GatePathTests
    {
        private const float _radius = 5f;

        /// <summary> 길이 0에서 시작점, 전체 길이에서 끝점이고, 어디서도 표면 반지름 아래로 내려가지 않습니다. </summary>
        [Test]
        public void Path_StartsAndEndsAtEnds_NeverBelowGround()
        {
            var path = new GatePath();
            Vector3 start = Vector3.up * _radius;
            Vector3 end = Quaternion.Euler(60f, 0f, 0f) * Vector3.up * (_radius + 1f);
            // 조절점이 구 안쪽이어도 길은 표면 위로 올라와야 한다.
            path.Build(start, Vector3.forward * 2f, Vector3.forward * 3f, end, _radius, _radius + 1f);

            path.Sample(0f, out Vector3 first, out _);
            path.Sample(path.Length, out Vector3 last, out _);
            Assert.Less(Vector3.Distance(start, first), 0.001f, "처음 점이 시작점이 아님");
            Assert.Less(Vector3.Distance(end, last), 0.001f, "마지막 점이 끝점이 아님");

            for (int i = 0; i <= 100; i++)
            {
                float t = i / 100f;
                path.Sample(path.Length * t, out Vector3 point, out _);
                Assert.GreaterOrEqual(point.magnitude, _radius - 0.001f, $"{t:F2}에서 표면 아래로 내려감");
            }
        }

        /// <summary> 길이를 1%씩 갈 때 진행 방향이 한 번에 크게 꺾이지 않습니다. </summary>
        [Test]
        public void Tangent_ChangesSmoothly()
        {
            var path = new GatePath();
            Vector3 start = Vector3.up * _radius;
            Vector3 end = Quaternion.Euler(0f, 0f, -40f) * Vector3.up * _radius;
            path.Build(start, start + Vector3.forward * 3f, end + Vector3.up * 2f, end, _radius, _radius);

            path.Sample(0f, out _, out Vector3 previous);
            for (int i = 1; i <= 100; i++)
            {
                path.Sample(path.Length * i / 100f, out _, out Vector3 tangent);
                Assert.Less(Vector3.Angle(previous, tangent), 15f, $"{i}%에서 방향이 크게 꺾임");
                previous = tangent;
            }
        }
    }
}
