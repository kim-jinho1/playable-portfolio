using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 보여 줄 데이터와 탐사선이 내릴 지점을 묶어 씬의 천체 하나를 나타내는 클래스입니다.
    /// 클릭 판정은 같은 오브젝트의 콜라이더가 맡으므로, 레이캐스트로 맞은 콜라이더에서 이 컴포넌트를 얻으면 됩니다.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class CelestialBody : MonoBehaviour
    {
        [field: SerializeField] public AbstractCelestialBodySO Data { get; private set; }  // 이 천체가 보여 줄 포트폴리오 데이터
        [field: SerializeField] public Transform ArrivalPoint { get; private set; }        // 탐사선이 내릴 곳, 공전하면 같이 움직임

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 기본 프리팹은 데이터가 비어 있는 것이 정상이므로, 프리팹 에셋·Prefab Mode는 빼고 씬에 놓인 천체에서만 알린다.
            bool isInScene = gameObject.scene.IsValid()
                && UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) == null;
            if (Data == null && isInScene)
            {
                Debug.LogWarning($"[{nameof(CelestialBody)}] Data 연결 안 됨: {gameObject.name}", this);
            }
        }
#endif
    }
}
