using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 프로젝트의 모든 천체 데이터를 모아 두는 목록 ScriptableObject입니다.
    /// 목록은 에디터가 천체 에셋 생성·삭제·이동 때 자동으로 다시 채우므로 손으로 고치지 않습니다.
    /// </summary>
    [CreateAssetMenu(fileName = "CelestialCatalog", menuName = "Playable Portfolio/Celestial Catalog")]
    public class CelestialCatalogSO : ScriptableObject
    {
        [SerializeField] private AbstractCelestialBodySO[] bodies = Array.Empty<AbstractCelestialBodySO>(); // 에셋 경로 순

        /// <summary> 등록된 모든 천체 </summary>
        public IReadOnlyList<AbstractCelestialBodySO> Bodies => bodies;

#if UNITY_EDITOR
        /// <summary> 에디터 자동 수집이 목록을 통째로 바꿉니다. 런타임에서는 쓰지 않습니다. </summary>
        public void EditorReplaceBodies(AbstractCelestialBodySO[] newBodies)
        {
            bodies = newBodies;
        }
#endif
    }
}
