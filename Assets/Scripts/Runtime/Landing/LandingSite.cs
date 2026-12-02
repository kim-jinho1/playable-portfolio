using System;
using Scripts.Runtime.CelestialBodies;
using Scripts.Runtime.Expedition;
using UnityEngine;

namespace Scripts.Runtime.Landing
{
    /// <summary>
    /// 항성계의 천체와 그 착륙 행성을 짝지어, 착륙할 천체의 행성 하나만 켜는 컴포넌트입니다.
    /// 착륙 행성은 항성계에서 멀리 떨어진 이 오브젝트 아래에 모두 두고, 꺼 둔 채로 시작합니다.
    /// 천체 표면에 선 워프 게이트도 이 표에서 찾습니다(04 천체 코드는 게이트를 모름).
    /// </summary>
    public class LandingSite : MonoBehaviour
    {
        /// <summary>
        /// 천체 하나와 그 표면의 게이트, 착륙 행성을 묶는 클래스입니다.
        /// </summary>
        [Serializable]
        public class Entry
        {
            [field: SerializeField] public CelestialBody Body { get; private set; }     // 항성계의 천체
            [field: SerializeField] public WarpGate SpaceGate { get; private set; }      // 우주 보기에서 그 천체 표면에 선 게이트
            [field: SerializeField] public LandingPlanet Planet { get; private set; }   // 그 천체에 내렸을 때 켜는 착륙 행성
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();    // 천체 ↔ 착륙 행성 표

        private void Awake()
        {
            for (int i = 0; i < entries.Length; i++)
            {
                Debug.Assert(entries[i]?.Body != null, $"[{nameof(LandingSite)}] Body 연결 안 됨 ({i}번): {gameObject.name}", this);
                Debug.Assert(entries[i]?.SpaceGate != null, $"[{nameof(LandingSite)}] SpaceGate 연결 안 됨 ({i}번): {gameObject.name}", this);
                Debug.Assert(entries[i]?.Planet != null, $"[{nameof(LandingSite)}] Planet 연결 안 됨 ({i}번): {gameObject.name}", this);
            }
            HideAll();
        }

        /// <summary> 천체의 착륙 행성만 켜고 돌려줍니다. 표에 없으면 모두 끄고 null을 돌려줍니다. </summary>
        public LandingPlanet Show(CelestialBody body)
        {
            LandingPlanet shown = null;
            foreach (Entry entry in entries)
            {
                if (entry?.Planet == null)
                    continue;

                bool isTarget = entry.Body == body;
                entry.Planet.gameObject.SetActive(isTarget);
                if (isTarget)
                {
                    shown = entry.Planet;
                }
            }

            if (shown == null)
            {
                Debug.LogError($"[{nameof(LandingSite)}] 착륙 행성 찾지 못함 ({(body != null ? body.name : "null")}): {gameObject.name}", this);
            }
            return shown;
        }

        /// <summary> 천체 표면에 선 게이트를 돌려줍니다. 표에 없으면 null입니다. </summary>
        public WarpGate FindSpaceGate(CelestialBody body)
        {
            foreach (Entry entry in entries)
            {
                if (entry != null && entry.Body == body)
                    return entry.SpaceGate;
            }
            return null;
        }

        /// <summary> 천체의 착륙 행성을 켜지 않고 돌려줍니다. 표에 없으면 null입니다. </summary>
        public LandingPlanet FindPlanet(CelestialBody body)
        {
            foreach (Entry entry in entries)
            {
                if (entry != null && entry.Body == body)
                    return entry.Planet;
            }
            return null;
        }

        /// <summary> 모든 착륙 행성을 끕니다. </summary>
        public void HideAll()
        {
            foreach (Entry entry in entries)
            {
                if (entry?.Planet == null)
                    continue;

                entry.Planet.gameObject.SetActive(false);
            }
        }
    }
}
