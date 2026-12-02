using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 행성 표면에서 게이트 입구로 들어가거나 입구에서 나오는 길 하나를 나타내는 클래스입니다.
    /// 3차 베지어 곡선이며, 행성 속으로 파고드는 점은 그 자리 표면 반지름으로 올립니다. 점은 모두 행성 중심 기준입니다.
    /// 길이 표를 미리 만들어 두어, 걸어간 거리로 점과 진행 방향을 찾습니다.
    /// </summary>
    public class GatePath
    {
        private const int _steps = 48;
        private const float _tangentStep = 0.01f;

        private readonly float[] _lengths = new float[_steps + 1];  // 처음부터 표의 각 점까지 길이 (점은 매개변수 i / _steps)
        private Vector3 _start;                                     // 베지어 시작점
        private Vector3 _control1;                                  // 베지어 첫 조절점
        private Vector3 _control2;                                  // 베지어 둘째 조절점
        private Vector3 _end;                                       // 베지어 끝점
        private float _startGround;                                 // 시작 자리 표면 반지름
        private float _endGround;                                   // 끝 자리 표면 반지름

        /// <summary> 길 전체 길이 </summary>
        public float Length => _lengths[_steps];

        /// <summary> 새 길을 만들고 길이 표를 채웁니다. 표면 반지름은 시작에서 끝까지 고르게 바뀐다고 봅니다. </summary>
        public void Build(Vector3 start, Vector3 control1, Vector3 control2, Vector3 end, float startGround, float endGround)
        {
            _start = start;
            _control1 = control1;
            _control2 = control2;
            _end = end;
            _startGround = startGround;
            _endGround = endGround;

            Vector3 previous = Evaluate(0f);
            _lengths[0] = 0f;
            for (int i = 1; i <= _steps; i++)
            {
                Vector3 point = Evaluate((float)i / _steps);
                _lengths[i] = _lengths[i - 1] + Vector3.Distance(previous, point);
                previous = point;
            }
        }

        /// <summary> 처음부터 distance만큼 간 점과 그 자리 진행 방향(정규화 안 됨). 방향은 곡선 위에서 다시 구해 계단처럼 바뀌지 않습니다. </summary>
        public void Sample(float distance, out Vector3 point, out Vector3 tangent)
        {
            int index = 1;
            while (index < _steps && _lengths[index] < distance)
            {
                index++;
            }
            float segment = Mathf.Max(0.000001f, _lengths[index] - _lengths[index - 1]);
            float u = Mathf.Clamp01((distance - _lengths[index - 1]) / segment);
            float t = (index - 1 + u) / _steps;

            point = Evaluate(t);
            tangent = Evaluate(Mathf.Min(1f, t + _tangentStep)) - Evaluate(Mathf.Max(0f, t - _tangentStep));
        }

        private Vector3 Evaluate(float t)
        {
            float s = 1f - t;
            Vector3 point = s * s * s * _start + 3f * s * s * t * _control1 + 3f * s * t * t * _control2 + t * t * t * _end;
            float ground = Mathf.Lerp(_startGround, _endGround, t);
            return point.magnitude < ground ? point.normalized * ground : point;
        }
    }
}
