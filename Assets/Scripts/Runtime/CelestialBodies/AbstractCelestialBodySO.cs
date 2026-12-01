using System;
using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 천체 하나에 보여 줄 포트폴리오 내용의 공통 부분을 담는 추상 ScriptableObject입니다.
    /// 천체 종류는 하위 클래스가 정하고, 종류별 추가 칸은 하위 클래스에 둡니다.
    /// </summary>
    public abstract class AbstractCelestialBodySO : ScriptableObject
    {
        /// <summary>
        /// 한 줄 소개를 이루는 프로젝트 기본 정보 클래스입니다.
        /// 표시 문장은 UI가 조합합니다.
        /// </summary>
        [Serializable]
        public class ProjectInfo
        {
            [field: SerializeField] public string Genre { get; private set; }       // 장르
            [field: SerializeField] public string Engine { get; private set; }      // 엔진
            [field: SerializeField] public string TeamSize { get; private set; }    // 인원 ("1인", "4인" 등)
            [field: SerializeField] public string Period { get; private set; }      // 기간 ("4개월" 등)
        }

        /// <summary>
        /// 외부 링크 하나(표시 이름 + 주소)를 담는 클래스입니다.
        /// </summary>
        [Serializable]
        public class LinkEntry
        {
            [field: SerializeField] public string Label { get; private set; }       // 표시 이름 (플레이 영상, GitHub 등)
            [field: SerializeField] public string Url { get; private set; }         // http(s) 주소
        }

        /// <summary> 천체 종류. 하위 클래스가 고정값을 돌려줍니다. </summary>
        public abstract CelestialKindEnum Kind { get; }

        // 배열은 받는 쪽이 원소를 바꿀 수 있지만, 이 데이터는 UI가 읽기만 하므로 C-016 형식을 그대로 쓴다.
        [field: Header("소개")]
        [field: SerializeField] public string ProjectName { get; private set; }                         // 프로젝트 이름
        [field: SerializeField] public ProjectInfo Info { get; private set; } = new();                  // 한 줄 소개 재료

        [field: Header("대표 이미지")]
        [field: SerializeField] public Sprite HeroImage { get; private set; }                           // 정지 이미지, 영상 로딩 전에도 표시
        [field: SerializeField] public string HeroVideoUrl { get; private set; }                        // 외부 호스팅 mp4 주소, 비면 정지 이미지만

        [field: Header("핵심")]
        [field: SerializeField, TextArea] public string[] Highlights { get; private set; } = new string[3];   // 핵심 3줄

        [field: Header("링크")]
        [field: SerializeField] public LinkEntry[] Links { get; private set; } = Array.Empty<LinkEntry>();    // 있는 것만

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            // 문구 작업 중 잠시 줄 수가 다를 수 있어 막지 않고 알리기만 한다.
            if (Highlights == null || Highlights.Length != 3)
            {
                Debug.LogWarning(
                    $"[{nameof(AbstractCelestialBodySO)}] 핵심 3줄 아님 ({Highlights?.Length ?? 0}줄): {name}", this);
            }
        }
#endif
    }
}
