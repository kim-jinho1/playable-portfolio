using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 붙은 Transform을 로컬 Y축으로 일정한 속도로 돌리는 컴포넌트입니다.
    /// 천체 외형에 붙이면 자전, 천체를 자식으로 둔 궤도 중심에 붙이면 공전이 됩니다.
    /// </summary>
    public class YAxisRotator : MonoBehaviour
    {
        [field: SerializeField] public float DegreesPerSecond { get; private set; } = 5f;  // 양수면 위에서 볼 때 시계 방향

        private void Update()
        {
            transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
