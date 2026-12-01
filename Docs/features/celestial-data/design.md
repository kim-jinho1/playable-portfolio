# 천체 데이터 구조 — 설계
보는 페이지: Docs/features/celestial-data/explainer.html

## 문제 · 제약 · 영향 범위
- 문제: 천체마다 보여 줄 포트폴리오 내용을 데이터로 관리해야 한다. 정거장은 일반 행성보다 세 칸(단계 도식 / 적용 결과 / 사람이 개입한 지점)이 더 있다.
- 제약:
  - 천체 추가 = 데이터 에셋 하나 만들기. 코드나 목록을 손으로 고치지 않는다.
  - Web 빌드. Unity는 GIF를 재생하지 못한다. `Resources` 폴더는 쓰지 않는다(TODO.md — 빌드에 통째로 들어감).
  - UI·씬 배치·실제 문구는 범위 밖.
- 영향 범위: 신규 코드만. 기존 파일은 바꾸지 않는다.

## 대안 (build 모드)
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| A | **SO 하나** `CelestialBodySO` + 종류 열거형. 정거장 세 칸은 중첩 클래스 `StationDetail` 필드로 두고, 종류가 정거장일 때만 인스펙터에 보인다 | 타입 하나라 UI·카탈로그가 단순. 종류를 바꿔도 에셋을 다시 만들 필요 없음 | 일반 행성 에셋에도 빈 정거장 칸이 데이터로 존재. 인스펙터 숨김에 작은 에디터 코드 필요 |
| B | **상속** `AbstractCelestialBodySO` ← `PlanetSO` / `StationSO` / `HomePortSO`. 정거장 칸은 `StationSO`에만 | 칸이 필요한 타입에만 있음. 에디터 코드 없음 | 종류 = 클래스라 종류 바꾸면 에셋 재생성. UI가 `is StationSO`로 분기. 차이 없는 클래스 2개(행성·모항)가 생김 |
| C | **블록 목록** SO 하나에 `[SerializeReference]` 내용 블록(텍스트·이미지·링크·단계…)을 자유 순서로 | 천체마다 구성이 달라도 됨. 앞으로 어떤 칸이든 추가 가능 | 기본 인스펙터에서 블록 추가 UI가 없어 에디터 코드가 큼. 이번 요구(고정 항목)에 비해 과함 |

**추천: A** — 이유: 요구 항목이 고정이고 정거장만 세 칸이 더 있는 정도라 상속으로 나눌 만큼 차이가 크지 않다.

**확정: B (사용자 선택, 2026-12-01)** — 정거장 칸은 정거장 SO에만 둔다. 천체 종류는 클래스가 정하고, 공통 부모의 읽기 전용 `Kind` 프로퍼티로도 읽을 수 있다.

### 정거장 세 칸 — 같은 구조로 되는가 (작업 지시 3번)
일반 행성 구조(이름·소개·이미지·핵심 3줄·링크)만으로는 안 된다. "단계 도식"은 이미지 + 단계 목록, "사람이 개입한 지점"은 여러 줄 목록이라 핵심 3줄 칸에 섞으면 UI가 구분하지 못한다. → **확장 필요.** 공통 칸은 부모에 두고, 세 칸은 `StationSO`에만 추가한다.

### 대표 GIF (질문 2 답: 영상 URL)
Unity Web 빌드는 GIF를 재생하지 못한다. 정지 이미지 `Sprite` 1장(포스터·영상 로딩 전 표시) + 선택 `heroVideoUrl`(mp4 주소, 외부 호스팅). URL이 비면 정지 이미지만 보인다.

### 데이터 모양 (B안)
```
AbstractCelestialBodySO (abstract)
  Kind              : CelestialKindEnum   (abstract 프로퍼티, 하위 클래스가 고정값 반환)
  ProjectName       : string
  Info              : ProjectInfo { Genre, Engine, TeamSize, Period }   (모두 string)
  HeroImage         : Sprite
  HeroVideoUrl      : string (빈 값 허용)
  Highlights        : string[]  (3줄)
  Links             : LinkEntry[] { Label, Url }
PlanetSO   : AbstractCelestialBodySO   (Kind = Planet)
HomePortSO : AbstractCelestialBodySO   (Kind = HomePort)
StationSO  : AbstractCelestialBodySO   (Kind = Station)
  StepDiagram         : Sprite
  Steps               : string[]
  AppliedResult       : string (TextArea)
  HumanInterventions  : string[]

CelestialCatalogSO
  Bodies            : AbstractCelestialBodySO[]   (에디터가 자동으로 채움)
```
- `ProjectInfo`·`LinkEntry`는 공통 부모의 중첩 클래스 (C-003).
- 카탈로그 자동 수집: 에디터 전용 `AssetPostprocessor`가 에셋 생성·삭제·이동 시 모든 `AbstractCelestialBodySO`를 찾아 목록을 다시 만든다. 런타임은 카탈로그 하나만 참조 (`Resources` 불필요).
- 직렬화 노출: `[field: SerializeField] public X { get; private set; }` (C-016).

## 가정 목록
(spec.md 1~5 이어받음)
| # | 항목 | 가정한 값 | 근거 | 되돌리기 비용 |
|---|---|---|---|---|
| 6 | 영상 URL 검사 | 비었거나 http(s)로 시작 | 외부 호스팅 주소 | 낮음 |
| 7 | 카탈로그 개수 | 프로젝트에 하나. 둘 이상이면 첫 번째만 갱신하고 경고 | 단순화 | 낮음 |
| 8 | 테스트 | EditMode 테스트 어셈블리 `PlayablePortfolio.Tests.EditMode` 신규 | 6개 에셋 필수값·카탈로그 누락을 자동 확인 | 낮음 |

## 구현 단계
- [x] [AI] 1. `CelestialKindEnum`, `AbstractCelestialBodySO`(중첩 `ProjectInfo`·`LinkEntry`), `PlanetSO`·`StationSO`·`HomePortSO`, `CelestialCatalogSO`
- [x] [AI] 2. 에디터: 카탈로그 자동 수집
- [x] [AI] 3. 에셋: 카탈로그 1개 + 임시 천체 6개 (A-002: 1개 먼저 보여 주고 나머지)
- [x] [AI] 4. EditMode 테스트, 컴파일·테스트 실행
- [x] [AI] 5. 리뷰(zoe-pipeline:reviewer) → review.md

## 수정 파일 (범위 검사 기준)
| 구분 | 경로 |
|---|---|
| 신규 | Assets/Scripts/Runtime/CelestialBodies/CelestialKindEnum.cs |
| 신규 | Assets/Scripts/Runtime/CelestialBodies/AbstractCelestialBodySO.cs |
| 신규 | Assets/Scripts/Runtime/CelestialBodies/PlanetSO.cs |
| 신규 | Assets/Scripts/Runtime/CelestialBodies/StationSO.cs |
| 신규 | Assets/Scripts/Runtime/CelestialBodies/HomePortSO.cs |
| 신규 | Assets/Scripts/Runtime/CelestialBodies/CelestialCatalogSO.cs |
| 신규 | Assets/Scripts/Editor/CelestialBodies/CelestialCatalogCollector.cs |
| 신규 | Assets/Tests/EditMode/PlayablePortfolio.Tests.EditMode.asmdef |
| 신규 | Assets/Tests/EditMode/CelestialDataTests.cs |
| 신규 | Docs/features/celestial-data/ (spec, design, explainer.html, review) |
| 에셋 | Assets/Data/CelestialBodies/*.asset (천체 6개) |
| 에셋 | Assets/Data/CelestialCatalog.asset |

## 승인
- [x] 승인 (날짜: 2026-12-01)  B안 + 영상 URL로 확정. 담당 변경: 없음 (전부 [AI])
