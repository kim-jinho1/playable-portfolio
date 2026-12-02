using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 행성 표면에 서 있는 워프 게이트 하나를 나타내는 컴포넌트입니다.
    /// 위치 = 게이트 바닥 가운데(표면), 위 = 표면 법선, 앞 = 게이트에서 나온 로버가 굴러가는 방향입니다.
    /// 입구(빛 면)는 바닥에서 떠 있는 육각 구멍이며, 로버는 앞뒤 축을 따라 이 구멍을 지나갑니다.
    /// 안쪽 빛 면의 세기만 바꾸며, 콜라이더가 없어 천체 고르기 입력에 걸리지 않습니다.
    /// </summary>
    public class WarpGate : MonoBehaviour
    {
        private static readonly int _baseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] glowRenderers = System.Array.Empty<Renderer>();  // 게이트 안쪽 빛 면
        [SerializeField] private Color glowColor = new(0.45f, 0.85f, 1f, 0.85f);              // 빛이 가장 셀 때 색 · 불투명도
        [SerializeField, Min(0f)] private float openingHeight = 1.51f;                         // 바닥에서 입구 가운데까지 높이 (크기 1 기준)

        private MaterialPropertyBlock _block;   // 빛 면 재질을 복제하지 않고 색만 바꿈

        private void Awake()
        {
            Debug.Assert(glowRenderers.Length > 0, $"[{nameof(WarpGate)}] glowRenderers 연결 안 됨: {gameObject.name}", this);
            SetGlow(0f);
        }

        /// <summary> 입구 가운데의 월드 위치 </summary>
        public Vector3 OpeningCenter => transform.position + transform.up * (transform.lossyScale.y * openingHeight);

        /// <summary> 안쪽 빛 세기(0~1)를 정합니다. 0이면 빛 면을 끕니다. </summary>
        public void SetGlow(float amount)
        {
            _block ??= new MaterialPropertyBlock();
            Color color = glowColor;
            color.a *= Mathf.Clamp01(amount);
            _block.SetColor(_baseColorId, color);

            foreach (Renderer glow in glowRenderers)
            {
                if (glow == null)
                    continue;

                glow.enabled = amount > 0f;
                glow.SetPropertyBlock(_block);
            }
        }
    }
}
