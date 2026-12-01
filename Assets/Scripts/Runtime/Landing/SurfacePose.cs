using UnityEngine;

namespace Scripts.Runtime.Landing
{
    /// <summary>
    /// 구 표면 위의 한 점과 그 점에서 바라보는 방향을 나타내는 구조체입니다.
    /// 구 중심 · 반지름은 갖지 않고 방향만 가지므로, 같은 값을 크기가 다른 구에도 쓸 수 있습니다.
    /// </summary>
    public readonly struct SurfacePose
    {
        /// <summary> 구 중심에서 이 점으로 향하는 단위 벡터 (표면 법선) </summary>
        public Vector3 Up { get; }

        /// <summary> 표면에 접한 앞 방향 단위 벡터 (Up에 수직) </summary>
        public Vector3 Forward { get; }

        /// <summary> 앞 = Forward, 위 = Up인 회전 </summary>
        public Quaternion Rotation => Quaternion.LookRotation(Forward, Up);

        /// <summary>
        /// 표면 법선과 바라볼 방향으로 만듭니다. 바라볼 방향은 표면에 접하도록 깎고,
        /// 법선과 평행해 접선 방향이 없으면 법선에 수직인 아무 방향을 씁니다.
        /// </summary>
        public SurfacePose(Vector3 up, Vector3 forward)
        {
            Up = up.sqrMagnitude > 0f ? up.normalized : Vector3.up;

            Vector3 tangent = Vector3.ProjectOnPlane(forward, Up);
            if (tangent.sqrMagnitude < 1e-8f)
            {
                tangent = Vector3.ProjectOnPlane(Mathf.Abs(Up.y) < 0.9f ? Vector3.up : Vector3.forward, Up);
            }
            Forward = tangent.normalized;
        }

        /// <summary> 제자리에서 법선을 축으로 돕니다. 양수면 위에서 볼 때 오른쪽(시계 방향). </summary>
        public SurfacePose Turn(float degrees)
        {
            return new SurfacePose(Up, Quaternion.AngleAxis(degrees, Up) * Forward);
        }

        /// <summary> 대원(지나가는 큰 원)을 따라 앞으로 갑니다. 음수 거리면 뒤로 갑니다. </summary>
        public SurfacePose MoveForward(float distance, float radius)
        {
            float angle = distance / radius;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            return new SurfacePose(Up * cos + Forward * sin, Forward * cos - Up * sin);
        }

        /// <summary> 중심 · 반지름이 주어진 구에서 이 점의 월드 위치를 구합니다. </summary>
        public Vector3 GetPosition(Vector3 center, float radius)
        {
            return center + Up * radius;
        }
    }
}
