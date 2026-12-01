using System;
using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 작업 방식(파이프라인 등)을 소개하는 정거장 데이터 ScriptableObject입니다.
    /// 공통 칸에 더해 단계 도식 / 적용 결과 / 사람이 개입한 지점 세 칸을 가집니다.
    /// </summary>
    [CreateAssetMenu(fileName = "Station", menuName = "Playable Portfolio/Station")]
    public class StationSO : AbstractCelestialBodySO
    {
        public override CelestialKindEnum Kind => CelestialKindEnum.Station;

        [field: Header("정거장: 단계 도식")]
        [field: SerializeField] public Sprite StepDiagram { get; private set; }                         // 단계 흐름 그림
        [field: SerializeField] public string[] Steps { get; private set; } = Array.Empty<string>();    // 도식 옆에 쓰는 단계 이름

        [field: Header("정거장: 적용 결과")]
        [field: SerializeField, TextArea(3, 8)] public string AppliedResult { get; private set; }       // 적용해서 얻은 결과

        [field: Header("정거장: 사람이 개입한 지점")]
        [field: SerializeField, TextArea]
        public string[] HumanInterventions { get; private set; } = Array.Empty<string>();               // 사람이 판단·수정한 지점
    }
}
