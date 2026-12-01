# 워프 이동과 행성 착륙 — 설계
보는 페이지: https://claude.ai/artifact/9tK659MaGmSNMudxTxBQyA (원본 `decision.html`) — 미리보기는 `preview/`

## 문제 · 제약 · 영향 범위
- 문제: 우주 보기(항성계 한 화면)에서 고른 행성으로 넘어가 그 표면에 로버를 세우고, 다시 돌아와야 한다. 지금 행성(지름 3.6~8)은 로버(길이 1.4)가 돌아다니기에 너무 작다.
- 제약:
  - 04 배치 · 카메라(내려다보는 각 36°, 시야각 40°, 거리 65)와 테스트(한 화면 · 겹침 없음)는 깨지 않는다.
  - Web 빌드 — 후처리 · 새 셰이더 · 큰 텍스처 없이. 06까지 씬엔 UI(Canvas · EventSystem)가 없다.
  - 입력은 새 Input System만. 05 피커는 `<Pointer>` 하나로 마우스 · 터치를 받는다.
  - 행성 모델이 고르게 둥글지 않다(모델 크기 1 기준 꼭짓점 반지름 측정):

    | 천체 (모델) | 최소 / 평균 / 최대 | 메모 |
    |---|---|---|
    | 모험가 RPG (Planet_1) | 0.459 / 0.488 / 0.530 | 산 · 바다 높이 차 ±7% |
    | 언리얼 로그라이크 (Planet_11) | 0.244 / 0.470 / 0.511 | 용암 골짜기 |
    | Liege & Rise (Planet_8) | 0.445 / 0.487 / 0.504 | |
    | 스페이스 서바이벌 (Planet_6) | 0.497 / 0.499 / 0.501 | 거의 매끈 |
    | AI 정거장 (Planet_10) | 0.194 / 0.334 / 0.578 | **고리 행성.** 몸통 반지름 약 0.215, 고리 0.45~0.58 |
    | 모항 (Planet_9 + 기지) | 0.486 / 0.494 / 0.510 | 꼭대기에 돔 기지 |
- 영향 범위: 05의 이동 코드(`ProbeMover`, `ProbeFlight*`), 메인 카메라, 메인 씬. 04 코드는 바꾸지 않는다.

## 결정 1 — 워프 방식 (미리보기 `preview/warp_A_replace.png`, `warp_B_overlay.png`, `return.png`)
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| **A 워프가 비행을 대신** (추천) | 클릭 → 카메라가 탐사선 뒤로 붙으며 목표 행성 쪽을 봄(0.4초) → 별 줄무늬 · 시야각 넓힘(0.7초) → 번쩍(0.2초, 이때 착륙 행성으로 교체) → 행성 앞에서 빠져나와 내려앉음(0.7초). 약 2초 | 항상 2초로 일정. 연출이 화면 가득이라 "워프"로 읽힘. 우주 보기에서 탐사선 경로가 천체를 통과할 걱정이 없어짐 | 05 곡선 비행(`ProbeFlight`)과 그 테스트를 지움. 우주 보기에서 탐사선이 날아가는 모습은 안 보임 |
| B 곡선 비행 위에 연출 | 05 곡선 비행을 속도 약 2배(최고 30)로 그대로 날고, 꼬리 줄무늬를 붙임. 도착 순간 번쩍 → 착륙 행성으로 교체 → 내려앉음 | 05 코드 · 통과 검사 테스트 유지. 우주에서 어디로 가는지 경로가 보임 | 거리마다 시간이 다름(가장 먼 쌍 약 2.3초 + 착륙 0.9초 ≈ 3초). 고정 넓은 카메라에서 탐사선이 작아 "워프"보다는 "빠른 비행"으로 보임 |

돌아가기(두 안 공통): 로버가 위로 솟음 + 줄무늬(0.5초) → 번쩍(0.2초, 이때 우주 보기로 교체) → 우주 보기에서 탐사선이 다녀온 행성 위에 서 있음(0.8초). 약 1.5초.

**추천: A** — 이유: "2초 안팎"을 모든 천체에서 지키고, 행성 앞에서 빠져나오는 장면을 화면 가득 보여 줄 수 있다. 큰 착륙 행성으로 바꿔 넣는 이상(결정 2) 작은 행성까지 실제로 날아가는 비행은 번쩍임 뒤에 버려지므로 의미가 줄어든다.

## 결정 2 — 착륙 행성 크기 (미리보기 `preview/landing_sizes.png`, `landing_sizes_portrait.png`, `landing_all_bodies.png`)
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| **A 큰 착륙 행성으로 바꿔 넣기** (추천, 반지름 12) | 천체마다 같은 모델을 키운 "착륙 행성"을 항성계에서 멀리(원점에서 1000) 따로 둔다. 번쩍이는 사이 그 행성만 켜고 카메라 · 로버를 옮긴다. 착륙 행성 근처엔 별 배경을 따로 둔다 | 항성계 배치 · 공전 · 피커를 건드리지 않음 (04 테스트 그대로). 08에서 행성마다 전시물을 프리팹 안에 배치하기 쉬움. 공전 중이 아니라 표면 계산이 단순 | 프리팹 6개. 모델을 키워 저폴리 면이 크게 보임. 우주 보기의 다른 행성은 착륙 중 하늘에 안 보임 |
| B 로버 · 카메라 줄이기 | 로버를 0.1배로 줄여 실제 행성 위에 세우고 카메라도 그만큼 가까이 | 같은 행성 위에 그대로 내림. 프리팹 추가 없음 | 착륙 중 공전을 멈춰야 함, 전시물도 0.1배로 만들어야 함, 행성 콜라이더(피커)와 전시물 탭이 겹침, 카메라 근평면 0.02로 깊이 정밀도 손해. 화면은 A와 거의 같음 |
| C 그 자리에서 행성 키우기 | 번쩍이는 사이 실제 천체를 키우고 다른 천체를 숨김 | 프리팹 추가 없음 | 콜라이더 · 도착 지점 · 공전이 같이 커지고 되돌리기 복잡. 04 배치를 실행 중에 깸 — 제외 |

반지름 비교(Liege & Rise, 로버 1.4): 8은 휘어짐이 강하고 한 바퀴 50(전시물 4~5개), **12는 휘어짐이 보이면서 한 바퀴 75(전시물 6~8개)**, 18은 거의 평평해 보임.

**추천: A, 반지름 12** — 이유: 04를 하나도 건드리지 않고, 07 · 08이 "멈춰 있는 큰 구" 하나만 다루면 된다. B는 화면 결과가 같은데 공전 정지 · 입력 충돌 · 작은 크기 문제를 계속 안고 간다.

## 결정 3 — 카메라 · 상태 관리
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| **A 직접 만든 카메라 컴포넌트** (추천) | 메인 카메라 하나에 `ExpeditionCamera`. 자세 3가지(우주 고정 / 탐사선 뒤 추적 / 착륙 로버 시점)를 상태 관리자가 고르고 섞는 비율을 넘김 | 패키지 추가 없음. 구 표면 위에서 "위 = 표면 법선"으로 따라가는 계산을 그대로 씀 | 섞기 · 따라가기 코드를 직접 씀(짧음) |
| B Cinemachine 3 | 가상 카메라 3개 + 블렌드 | 블렌드 · 흔들림 기능이 많음 | 패키지 추가(빌드 용량). 전환이 번쩍임 뒤에서 일어나 블렌드가 거의 안 보임. 구 표면 "위" 방향은 결국 직접 계산 |

**추천: A** — 이유: 전환 대부분이 번쩍임에 가려져 Cinemachine의 장점이 드러나지 않는다.
**선택: B (Cinemachine)** — 사용자 결정(2026-12-01). 08 이후 전시물 보기 등 카메라 전환이 늘어날 것을 고려.

상태는 씬의 `ExpeditionDirector` 한 곳에서 관리한다: `InSpace → WarpingIn → Landed → WarpingOut → InSpace`.

### 카메라 (Cinemachine 3)
- 패키지 `com.unity.cinemachine` 3.x 추가. 메인 카메라에 `CinemachineBrain`, 가상 카메라 3개를 우선순위로 바꿈:
  - `CM_Space`: 04 자세 그대로(내려다보는 각 36°, 시야각 40°, 위치 (0, 39.09, −57.80)). 따라가지 않음.
  - `CM_Chase`: 워프 들어가기 중 탐사선을 따라감 — Follow = 탐사선(뒤 7 · 위 3.5), LookAt = 워프 목표 쪽 표시점. 시야각 넓힘은 `WarpEffects`가 이 카메라 렌즈에 줌.
  - `CM_Landed`: 착륙 로버 시점 — Follow = 탐사선, 바인딩 "Lock To Target"(로버 기준 뒤 7 · 위 6.5 → 표면 법선이 위), LookAt = 로버 앞 2.5 표시점. Brain의 World Up Override = 탐사선 → 구 위에서 화면이 기울지 않음.
- 블렌드: 우주 → 추적은 0.4초 Ease, 번쩍임 꼭대기에서의 교체는 Cut(가려짐). 돌아가기 동안은 `CM_Landed`를 그대로 두어 솟아오르는 로버 뒤에서 행성이 멀어지는 모습을 보임(구현 중 결정 — 플레이 캡처 `preview/play_warp_exit.png`). 돌아가기에는 시야각 넓힘이 없음.
- 세로 화면(R10): 작은 `CinemachineExtension` `KeepHorizontalFov`가 가로 시야각을 기준으로 세로 시야각을 넓힘. 가상 카메라 3개 모두에 붙임 — 우주 보기도 세로에서 항성계 전체가 보이게(가정 8, 16:9에선 04와 같음).

### 구조 (워프 A · 행성 A 반지름 12 · 카메라 B)
```
Main Camera            ← Camera, CinemachineBrain
 └ WarpStreaks         ← 파티클(Stretched Billboard, 기존 ParticlesUnlit 재질)
CM_Space / CM_Chase / CM_Landed ← CinemachineCamera (+ KeepHorizontalFov)
ExpeditionCameraRig    ← 상태에 맞춰 가상 카메라 우선순위 · 추적 대상을 고름
ExpeditionUI (Canvas)  ← "우주로 돌아가기" 버튼(임시 모양), 번쩍임 Image
EventSystem            ← InputSystemUIInputModule
Expedition             ← ExpeditionDirector (상태 · 순서), WarpEffects
ProbeInput             ← CelestialBodyPicker (05)
Probe                  ← ProbeMover (05, 역할 축소)
LandingSite (0,0,1000) ← LandingSite (천체 ↔ 착륙 행성 표)
 ├ Starfield (복제)
 └ LandingPlanet_<천체> ×6 (프리팹, 하나만 켜짐) ← LandingPlanet (표면 반지름, 착륙 지점)
     ├ Visual (모델, 크기 = 12 / 측정 반지름)
     └ LandingPoint  (위 = 표면 법선, 앞 = 로버 방향)
```
- `ExpeditionDirector` (MonoBehaviour): 피커 `OnPicked`, 버튼 `onClick` 구독(C-004 대칭 해제). 상태가 `InSpace`일 때만 피커를 켜고, `Landed`일 때만 버튼을 보이고 누를 수 있게 한다(R7, R8). 워프 순서는 `WarpSequence`로 시간을 흘려 단계 · 진행률을 받아 카메라 · 이펙트 · 탐사선에 넘긴다. 번쩍임 꼭대기에서 무대를 바꾼다.
- `WarpSequence` (일반 C# 클래스): 단계(붙기 / 터널 / 번쩍 / 빠져나옴)와 각 단계 진행률, "교체 시점을 지남", "끝남"을 `Tick`의 반환값으로 알림 → 플레이 없이 EditMode 테스트.
- `WarpSettings` (직렬화 클래스): 단계별 시간, 시야각, 솟는 높이 (C-012).
- `SurfacePose` (구조체, R6): 표면 법선(위)과 앞 방향. `Turn(도)`, `MoveForward(거리, 반지름)`(대원을 따라 이동), `GetPosition(중심, 반지름)`, `GetRotation()`. 07에서 로버 주행에 쓴다.
- `LandingSite` / `LandingPlanet` (MonoBehaviour): 천체 → 착륙 행성 표(인스펙터 배열), `Show(천체)` / `HideAll()`. 착륙 행성은 표면 반지름(측정값 기준 12)과 착륙 지점(모항은 기지 옆으로 40° 기울임)을 가진다. 착륙 행성에는 `CelestialBody`를 붙이지 않는다 → 04 테스트 · 피커가 모르는 물체.
- `ExpeditionCameraRig` (MonoBehaviour): `ShowSpace()` / `ShowChase(목표점)` / `ShowLanded()` — 가상 카메라 우선순위와 LookAt 표시점 위치만 바꾼다. 실제 따라가기 · 블렌드는 Cinemachine.
- `KeepHorizontalFov` (CinemachineExtension): 화면 비율이 기준(16:9)보다 좁으면 기준 가로 시야각이 유지되게 세로 시야각을 넓힘(R10).
- `WarpEffects` (MonoBehaviour): 줄무늬 세기(0~1), 번쩍임(0~1), `CM_Chase` 렌즈 시야각 넓힘. 파티클은 카메라 앞 원뿔에서 카메라 쪽으로 쏘는 Stretched Billboard — 기본 셰이더, 텍스처 없음.
- `ProbeMover` (05 수정): 곡선 비행 · 피커 참조를 빼고 "탐사선이 어디에 서 있나"만 맡는다. `SitOn(천체)`(우주 보기, 도착 지점을 매 프레임 따라감 — 05 R6 유지), `SetFreePose(위치, 회전)`(워프 중), `LandOn(천체, 착륙 행성, SurfacePose)` → **`OnArrived(천체)`를 한 번 알림(R4, 05와 같은 이벤트 · 인자)**. 외형 자식을 모르는 것도 유지.
- `CelestialBodyPicker` (05 수정, 작음): 켜져 있는 동안 **누른** 손을 뗄 때만 고름 → 워프 중에 누르고 우주 보기로 돌아온 뒤 뗀 손이 이동으로 넘어가지 않음(R8).

### 05에서 바뀌는 것 (할 것 4)
| 05 | 06 이후 |
|---|---|
| `ProbeFlight`(곡선 비행), `ProbeFlightSettings` | **삭제** (A안). B안이면 유지하고 속도만 올림 |
| `ProbeFlightTests` (30쌍 · 방향 전환 통과 검사) | 삭제. 남길 두 검사(씬에 탐사선 1개 · 시작 = 모항, 이동 컴포넌트가 외형을 모름)는 새 테스트로 옮김 |
| `ProbeMover.FlyTo` · 비행 중 목적지 바꾸기(05 R4) | 없어짐 — 워프 중엔 다른 천체를 고를 수 없음(R8) |
| `ProbeMover.OnArrived(CelestialBody)` | **유지** — 착륙 순간 한 번 |
| `CelestialBodyPicker`, `OnPicked` | 유지. 구독자가 `ProbeMover` → `ExpeditionDirector`로 바뀜 |
| 도착 후 공전하는 천체를 따라감(05 R6) | 유지 — 우주로 돌아온 뒤 다녀온 천체 위에 섬 |

### 검증
- `SurfacePoseTests`: 여러 방향 · 거리로 `MoveForward` / `Turn` 후 위치가 반지름 위, 앞이 법선에 수직, 반지름 × 2π 만큼 가면 제자리.
- `WarpSequenceTests`: 고정 간격으로 돌렸을 때 교체 시점 1회 · 끝 1회, 전체 시간 = 설정 합.
- `ExpeditionSceneTests`: 씬 연결(감독 · 카메라 · 버튼 · 착륙 행성 6개가 6개 천체와 1:1), 착륙 행성에 `CelestialBody` 없음, 탐사선 1개 · 시작 = 모항.
- 04 `StarSystemSceneTests` 그대로 통과.
- 플레이 모드에서 6개 천체 다녀오기(AI) + 실제 연출 프레임 띠 · 6개 착륙 × 가로 · 세로 캡처.

## 가정 목록
(spec.md 1~8 이어받음)
| # | 항목 | 가정한 값 | 근거 | 되돌리기 비용 |
|---|---|---|---|---|
| 9 | 착륙 행성 위치 | 원점에서 (0, 0, 1000), 카메라 먼 평면 600이라 서로 안 보임 | 레이어 · 컬링 설정 없이 분리 | 낮음 |
| 10 | 착륙 지점 | 행성 꼭대기에서 15° 기울인 곳, 모항은 40°(기지 옆) | 캡처로 확인 | 낮음 |
| 11 | 착륙 중 공전 | 항성계는 계속 돎(안 보이므로 상관없음). 돌아오면 탐사선은 다녀온 천체 위 | 04 · 05 동작 유지 | 낮음 |
| 12 | 버튼 위치 · 모양 | 화면 왼쪽 위, 기본 uGUI 버튼 | 작업 지시 "임시" | 낮음 |
| 13 | Cinemachine 버전 | 이 에디터(6000.5)에서 패키지 관리자가 주는 3.x 최신 검증판 | 3.x부터 `CinemachineCamera` 구조 | 낮음 |

## 구현 단계
- [x] [AI] 1. `SurfacePose`, `WarpSettings`, `WarpSequence` + 테스트
- [x] [AI] 2. `LandingPlanet` · `LandingSite`, 착륙 행성 프리팹 6개(측정 반지름으로 크기 맞춤), 씬 배치
- [x] [AI] 3. `ProbeMover` 축소 · `CelestialBodyPicker` 수정, 05 곡선 비행 코드 · 테스트 삭제(Unity로)
- [x] [AI] 4. Cinemachine 패키지 추가, `ExpeditionCameraRig` · `KeepHorizontalFov`, 가상 카메라 3개, `WarpEffects`, `ExpeditionDirector`, UI(Canvas · EventSystem · 버튼 · 번쩍임) 조립
- [x] [AI] 5. 컴파일 · 테스트, 플레이 모드로 6개 천체 다녀오기, 연출 프레임 띠 · 가로/세로 캡처
- [x] [AI] 6. 리뷰(zoe-pipeline:reviewer) → review.md

## 수정 파일 (범위 검사 기준)
| 구분 | 경로 |
|---|---|
| 신규 | Assets/Scripts/Runtime/Expedition/ExpeditionDirector.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/ExpeditionStateEnum.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/ExpeditionCameraRig.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/KeepHorizontalFov.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/WarpSequence.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/WarpSettings.cs |
| 신규 | Assets/Scripts/Runtime/Expedition/WarpPhaseEnum.cs (구현 중 추가, 승인 12/2) |
| 신규 | Assets/Scripts/Runtime/Expedition/WarpEventsEnum.cs (구현 중 추가, 승인 12/2) |
| 신규 | Assets/Scripts/Runtime/Expedition/WarpEffects.cs |
| 신규 | Assets/Scripts/Runtime/Landing/LandingSite.cs |
| 신규 | Assets/Scripts/Runtime/Landing/LandingPlanet.cs |
| 신규 | Assets/Scripts/Runtime/Landing/SurfacePose.cs |
| 신규 | Assets/Tests/EditMode/SurfacePoseTests.cs, WarpSequenceTests.cs, ExpeditionSceneTests.cs |
| 수정 | Assets/Scripts/Runtime/Probes/ProbeMover.cs, CelestialBodyPicker.cs |
| 삭제 | Assets/Scripts/Runtime/Probes/ProbeFlight.cs, ProbeFlightSettings.cs, Assets/Tests/EditMode/ProbeFlightTests.cs |
| 에셋 | Assets/Prefabs/Landing/LandingPlanet_*.prefab (6개) |
| 수정 | Assets/Scenes/Main.unity, Assets/Prefabs/Probes/Probe.prefab |
| 수정 | Packages/manifest.json, Packages/packages-lock.json (Cinemachine 추가) |
| 수정 | Assets/Scripts/Runtime/*.asmdef · Assets/Tests/EditMode/*.asmdef (Cinemachine · UI 참조가 필요하면), TODO.md |
| 신규 | Docs/features/warp-landing/ (spec, design, review, preview/) |

## 승인
- [x] 승인 (날짜: 2026-12-01)  워프 A(비행 대신) · 착륙 행성 A 반지름 12 · 카메라 B(Cinemachine, 추천 A에서 변경). 담당 변경: 없음 (전부 [AI]). 구현은 사용자가 05를 커밋한 뒤 시작
