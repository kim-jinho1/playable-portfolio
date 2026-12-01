# 천체 데이터 구조 (작업 03) — 리뷰

플러그인: zoe-pipeline 1.1.0   모델: 작성 claude-opus-5-5 / 리뷰 claude-opus-5-5 (zoe-pipeline:reviewer)   모드: build
토큰: 메인 미측정 / 리뷰 에이전트 약 62k

## 지적
| # | 단계 | 심각도 | 규칙 ID | 파일:줄 | 작성자(AI/나) | 증상 → 원인 → 고치는 법 |
|---|---|---|---|---|---|---|
| 1 | 1 | 🟡 SHOULD | C-011 | Assets/Scripts/Runtime/CelestialBodies/AbstractCelestialBodySO.cs | AI | 경고 머리가 에셋 이름, 문구가 정해진 형식 밖 → `[AbstractCelestialBodySO] 핵심 3줄 아님 (N줄): {name}`로 고침 |
| 2 | 2 | 🟡 SHOULD | C-011 | Assets/Scripts/Editor/CelestialBodies/CelestialCatalogCollector.cs | AI | 서술 문장 경고 → `카탈로그 중복 (N개) → 첫 번째만 갱신`으로 고침 |
| 3 | 1 | 🟡 SHOULD | UNMAPPED | AbstractCelestialBodySO.cs · StationSO.cs | AI | 배열 프로퍼티를 그대로 넘겨 받는 쪽이 원소를 바꿀 수 있음 → C-016 형식을 유지하기로 하고 이유를 주석 한 줄로 남김 (UI는 읽기만 함). 고치지 않음 |
| 4 | 4 | 🟡 SHOULD | C-006 | Assets/Tests/EditMode/CelestialDataTests.cs | AI | 테스트 public 메서드에 summary 없음 → R-ID를 담은 한 줄 summary 추가 |
| 5 | 4 | 🟢 NIT | C-001 | CelestialDataTests.cs | AI | private const PascalCase → `_bodyFolder`·`_tempBodyPath`로 고침 |
| 6 | 2,4 | 🟢 NIT | C-002 | CelestialCatalogCollector.cs · CelestialDataTests.cs | AI | 140자 초과 줄 → 줄바꿈으로 고침 (문자 수 기준 재검사 0건) |
| 7 | 2 | 🟢 NIT | C-002 | CelestialCatalogCollector.cs | AI | 한 줄 early return 중괄호 → 중괄호 뺌 |
| 8 | 2,4 | 🟢 NIT | C-002 | CelestialDataTests.cs · CelestialCatalogCollector.cs | AI | 반환문 하나뿐인 메서드 블록 → 표현식 본문으로 고침 |
| 9 | 1 | 🟢 NIT | C-014 | AbstractCelestialBodySO.cs · StationSO.cs | AI | 줄 끝 필드 주석 열 불일치 → 그룹 안에서 열 맞춤 |
| 10 | 4 | 🟢 NIT | UNMAPPED | CelestialDataTests.cs | AI | 종류 확인이 6개 중 3개뿐 → 이름→종류 표로 6개 모두 확인 |
| 11 | 4 | 🟢 NIT | UNMAPPED | Assets/Tests/EditMode/PlayablePortfolio.Tests.EditMode.asmdef | AI | 쓰지 않는 `PlayablePortfolio.Editor` 참조 → 뺌 |

## 확인 필요
- 컴파일·테스트: 고친 뒤 `script recompile` → `compilationFailed: false`, EditMode `CelestialDataTests` 4개 모두 Passed (2026-12-01 확인).
- `Catalog_FollowsAssetCreateAndDelete`가 기대는 동기 후처리 순서: 실제 실행에서 두 번 모두 통과.
- 카탈로그 `LoadAssetAtPath`가 null일 때 NRE 가능성 → null이면 바로 돌아가도록 고침 (C-022 성격).
- 새로 clone해서 Library를 처음 만들 때 카탈로그가 잠시 일부 목록으로 저장되어 git diff가 생길 수 있음 → 이어지는 임포트에서 맞춰짐. 실제로 생기는지는 미확인.
- 정렬 기준: spec 가정 3을 코드에 맞춰 "에셋 경로 순(Ordinal)"으로 고침.
- `.cs` 줄바꿈: C-002는 CRLF인데 새 파일과 기존 `ProjectSetup.cs` 모두 LF. 프로젝트 전체 문제라 이번엔 기존 파일에 맞춤.
- 시연: 인스펙터 사용감(spec 시연 순서 1·2) — 사용자 확인함 (2026-12-01).

## 유지할 설계
- 목록이 같으면 저장하지 않는 `SequenceEqual` 검사 — 저장 → 임포트 → Refresh 고리를 끊는다.
- `.asset` 변화가 있으면 통째로 다시 모으고 `Where(body != null)` — 삭제 시 빈 칸이 남지 않는다.
- `CelestialCatalogSO`는 `IReadOnlyList`로 읽고, 쓰기는 `#if UNITY_EDITOR` 안에만.
- `StringComparer.Ordinal` 정렬 — 환경이 달라도 순서가 같다.
- `Resources` 없이 카탈로그 SO 하나만 참조.

## 범위 이탈
| 파일 | 이유 | 승인 | 작성자 |
|---|---|---|---|
| (없음) | | | |

## 수정 이력
| 회차 | 무엇을 | 결과 |
|---|---|---|
| 1 | 리뷰 지적 #1·2·4~11 반영, #3은 이유 기록, 카탈로그 null 방어 추가 | 컴파일 통과, 테스트 4/4 통과 |

## 파이프라인 메모
- 설계 게이트에서 사용자가 추천(A)이 아닌 B를 골랐다. 페이지의 그림이 추천안만 그려서, 다른 안을 골랐을 때 그림이 낡는다 — 안마다 작은 그림을 두면 좋겠다.
- Unity CLI `script eval` + SerializedObject로 `[field: SerializeField]` 백킹 필드(`<X>k__BackingField`)를 채우는 방식이 SO 일괄 생성에 잘 맞았다.
- awk `length`는 바이트 수라 한글 줄 길이 검사(C-002 140자)에 틀린 결과를 낸다 — 문자 수로 재야 한다.
