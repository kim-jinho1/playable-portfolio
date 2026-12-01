# 탐사선 이동 — 설계
보는 페이지: 해당 없음 — 비행 모습은 구현 후 캡처 띠(`preview/`)로 확인.

## 문제 · 제약 · 영향 범위
- 문제: 클릭한 천체로 탐사선을 날려 보내고, 도착을 다른 시스템에 알려야 한다. 목적지(궤도 천체)는 천천히 움직이고, 비행 중 목적지가 바뀔 수 있다.
- 제약:
  - 물리 없이 이동 (Rigidbody · 힘 없음). 클릭 판정에 레이캐스트(물리 질의)는 쓴다 — 04가 천체마다 SphereCollider를 둔 이유.
  - 입력은 새 Input System만 켜져 있다(`activeInputHandler: 1`). Web 빌드라 마우스 · 터치 둘 다.
  - 외형과 이동 분리 — 이동 코드는 외형 자식을 참조하지 않는다.
  - 카메라 · UI · 시작 연출은 만들지 않는다. 04 코드(`CelestialBody`, `YAxisRotator`)는 고치지 않는다.
  - 천체는 모두 XZ 평면(y=0). 가장 큰 행성 반지름 4, 궤도 사이 여유 0.1~1.7 — 평면 위를 낮게 날면 천체 사이를 빠져나갈 틈이 거의 없다.
- 영향 범위: 신규 코드 4개 + 테스트 1개 + 프리팹 2개 + 메인 씬. 기존 코드는 바꾸지 않는다.

## 대안 — 구조 (입력 · 이동 · 외형)
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| A | **컴포넌트 셋 + 순수 경로 클래스.** `CelestialBodyPicker`(입력 → 천체, `OnPicked` 이벤트) / `ProbeMover`(비행 상태 · `OnArrived` 이벤트, MonoBehaviour는 얇게) / `ProbeFlight`(경로 계산 · 진행, 일반 C# 클래스) / 외형은 `Probe` 프리팹의 `Visual` 자식에 넣은 외형 프리팹 | 경로를 플레이 없이 EditMode 테스트로 30쌍 · 방향 전환 · 공전까지 시뮬레이션 가능. 06은 `OnPicked`·`OnArrived`만 구독 | 파일 4개 |
| B | **컴포넌트 하나** (`ProbeController`가 입력 · 이동 · 도착을 다 함) | 파일 1개, 가장 빠름 | 입력과 이동이 섞여 06에서 "UI가 대신 목적지를 정함" 등을 붙이기 어려움. 경로 테스트에 Update가 필요해 PlayMode 테스트를 새로 깔아야 함 |
| C | **A + ScriptableObject 이벤트 채널** (`OnPicked`·`OnArrived`를 SO 에셋으로) | 씬 참조 없이 시스템끼리 연결 | 6개 천체 · 탐사선 1대 규모에 비해 에셋 · 개념이 늘어남. 지금 구독자는 06 하나 |

**추천: A** — 이유: 작업 지시의 핵심 검증(R7 "다른 천체를 통과하지 않는다")은 모든 쌍 · 방향 전환 · 공전을 돌려 봐야 증명되는데, 경로를 일반 클래스로 빼야 EditMode에서 빠르게 돌릴 수 있다. 06이 이벤트를 받는 방식은 C# 이벤트로 충분하고, 구독자가 늘면 그때 C로 옮겨도 공개 이벤트 이름은 그대로다.

## 대안 — 비행 경로 (R7)
| 안 | 요약 | 장점 | 단점 |
|---|---|---|---|
| ① 위로 넘는 호 (추천) | 3차 베지어: 출발점 → 위로 떠오름 → 목적지 위 → 내려앉음. 꼭대기 높이 = 수평 거리 × 0.3 (6~12) | 모든 천체가 y=0 평면이고 반지름 ≤ 4라, 높이만 넘으면 통과하지 않음이 구조적으로 보장. 계산 단순, 도착 지점이 천체 꼭대기라 위에서 내려앉는 모양이 자연스러움 | 위에서 내려다보는 카메라에선 높이가 잘 안 느껴짐 (그림자 없음) |
| ② 평면 비행 + 장애물 우회점 | 직선 경로가 천체 구와 만나면 옆으로 비켜 가는 점을 추가 | "우주를 가로지르는" 낮은 비행 | 궤도 사이 틈이 0.1~1.7이라 우회점이 다른 궤도 천체에 닿기 쉬움. 공전으로 장애물이 움직여 매 프레임 다시 계산 필요 |
| ③ NavMesh / 경로 탐색 | 3D 비행용이 아니라 맞지 않음 | — | 제외 |

### 구조 (A안)
```
Probe (프리팹, 씬에 1개)            ← ProbeMover
 └ Visual                          ← 외형 자리. 여기 아래만 바꾸면 외형 교체
     └ ProbeVisual_Rover1 (외형 프리팹) ← Rover_1.fbx, 앞(+Z) · 바닥(y=0) · 길이 1.4로 맞춤
CelestialBodyPicker (씬, 메인 카메라와 같은 오브젝트 또는 별도)
```
- `CelestialBodyPicker` (MonoBehaviour): 컴포넌트 안에 `InputAction` 두 개 — `<Pointer>/press`(뗄 때), `<Pointer>/position`. Pointer는 마우스 · 펜 · 터치 공통 부모라 바인딩 하나로 R9. OnEnable에서 켜고 구독, OnDisable에서 끄고 해제(C-004). Update에서 `WasReleasedThisFrame`을 읽는다(EventSystem의 UI 위 판정을 입력 콜백 안에서 부르면 경고가 나므로). 카메라 레이 → `Physics.RaycastNonAlloc` → 맞은 것 중 `CelestialBody`가 있는 가장 가까운 것 → `event Action<CelestialBody> OnPicked`. 외형에 콜라이더가 있어도 뒤의 천체가 골라진다. EventSystem이 있으면 UI 위 클릭은 무시.
- `ProbeMover` (MonoBehaviour): 인스펙터 — 시작 천체, 피커 참조, 비행 설정 값. `FlyTo(CelestialBody)` 공개, `event Action<CelestialBody> OnArrived`, `CurrentBody`, `IsFlying`. LateUpdate(공전이 Update에서 끝난 뒤)에서 `ProbeFlight.Tick(dt)` 호출 후 자기 Transform에 위치 · 회전을 쓴다. 도착해 있으면 도착 지점 Transform을 매 프레임 따라감(R6). 외형 자식은 건드리지 않는다(R8).
- `ProbeFlight` (일반 C# 클래스): 상태(내려앉음 / 비행), 경로 4점, 현재 속도 · 진행 거리. `FlyTo`는 "이미 내려앉은 천체라 바로 도착"이면 true, `Tick`은 "이번에 내려앉음"이면 true를 돌려주고, 이벤트는 `ProbeMover`가 낸다.
  - 경로: P0 = 출발 위치, P1 = P0 + 출발 방향 × h, P2 = 목적지 + 위 × h, P3 = 도착 지점(매 Tick 다시 읽음 — 공전 대응). 출발 방향은 내려앉아 있으면 위, 비행 중 방향 전환이면 현재 진행 방향의 수평 성분 + 위(R4 — 속도는 그대로 이어받음. 내려가던 방향을 그대로 쓰면 곡선이 천체 쪽으로 처지므로 위로 띄움).
  - 진행: 가속 → 최고 속도 → 남은 거리가 제동 거리 이하이면 감속. 경로 길이는 16구간 길이 표로 근사하고, 같은 표로 "온 거리 → 곡선 위치"를 바꿔 속도를 고르게 한다(할당 없음, C-019).
  - 회전: 진행 방향(경로 접선)의 수평 방향을 바라보고 기수는 ±30도까지만 들고 내림, 초당 240도 제한. 남은 거리 3 안에서 도착 지점 회전으로 섞어 맞춰 내려앉는 순간 튀지 않음.
- `ProbeFlightSettings` (직렬화 클래스, `ProbeMover` 인스펙터에 표시): 최고 속도, 가속, 높이 비율 · 최소 · 최대, 회전 속도, 도착 판정 거리 (C-012).
- 외형 프리팹 `ProbeVisual_Rover1.prefab`: 모델 FBX의 임포트 회전 · 크기를 여기서 맞춰, `Probe` 쪽은 "앞 = +Z, 바닥 = 원점"만 가정한다. 다른 외형도 이 약속만 지키면 된다.
- 탐사선에는 콜라이더를 두지 않는다 → 클릭 레이가 탐사선에 막히지 않는다.

### 검증 (테스트 `ProbeFlightTests`)
- 메인 씬을 열고 천체 · 궤도를 모아, `ProbeFlight`를 고정 간격(1/60초)으로 돌린다. 매 단계 궤도도 실제 공전 속도만큼 돌린다.
- 30쌍 각각, 그리고 방향 전환(진행 25/50/75%에서 다른 천체 4곳): 제한 시간 안 도착, 도착 이벤트 1회, 매 단계 충돌 여유(R7).
- 외형 교체(R8): EditMode에선 `Awake`·`Update`가 돌지 않으므로, 테스트는 "이동 컴포넌트가 외형 아래를 참조하지 않음"을 보고, Cube로 바꾼 비행은 플레이 모드에서 직접 확인한다.

## 가정 목록
(spec.md 1~8 이어받음)
| # | 항목 | 가정한 값 | 근거 | 되돌리기 비용 |
|---|---|---|---|---|
| 9 | 이벤트 방식 | C# `event Action<CelestialBody>` | 구독자 하나(06). 필요해지면 SO 채널로 | 중간 (06 구독 코드) |
| 10 | 피커 위치 | 씬의 별도 오브젝트 `ProbeInput`, 카메라는 `Camera.main` 대신 인스펙터 참조 | 프레임마다 조회하지 않음(C-018) | 낮음 |

## 구현 단계
- [x] [AI] 1. `ProbeFlightSettings`, `ProbeFlight` + 테스트(30쌍 · 방향 전환 · 공전 · 충돌 여유) 먼저
- [x] [AI] 2. `ProbeMover`, `CelestialBodyPicker`
- [x] [AI] 3. 외형 프리팹 `ProbeVisual_Rover1` · `Probe` 프리팹 조립, 메인 씬에 배치 · 연결
- [x] [AI] 4. 외형 교체 테스트, 컴파일 · 테스트 실행, 비행 캡처 띠
- [ ] [AI] 5. 리뷰(zoe-pipeline:reviewer) → review.md

## 수정 파일 (범위 검사 기준)
| 구분 | 경로 |
|---|---|
| 신규 | Assets/Scripts/Runtime/Probes/CelestialBodyPicker.cs |
| 신규 | Assets/Scripts/Runtime/Probes/ProbeMover.cs |
| 신규 | Assets/Scripts/Runtime/Probes/ProbeFlight.cs |
| 신규 | Assets/Scripts/Runtime/Probes/ProbeFlightSettings.cs |
| 신규 | Assets/Tests/EditMode/ProbeFlightTests.cs |
| 신규 | Docs/features/probe-movement/ (spec, design, review, preview/) |
| 에셋 | Assets/Prefabs/Probes/Probe.prefab, Assets/Prefabs/Probes/ProbeVisual_Rover1.prefab |
| 수정 | Assets/Scenes/Main.unity |
| 수정 | TODO.md (범위 밖 발견 시) |

## 승인
- [x] 승인 (날짜: 2026-12-01)  A안 + 위로 넘는 호(①). 담당 변경: 없음 (전부 [AI])
