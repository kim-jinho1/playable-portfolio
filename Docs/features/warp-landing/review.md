# 워프 이동과 행성 착륙 — 리뷰

플러그인: zoe-pipeline 1.1.0   모델: 작성 claude-opus-5-5 / 리뷰 claude-opus-5-5 (zoe-pipeline:reviewer)   모드: build
토큰: 메인 미측정 / 리뷰 에이전트 약 106k

## 지적
게이트: 통과 — 🔴 MUST 1개는 사용자 승인으로 해소(아래 범위 이탈). 나머지는 고쳤고, 고친 뒤 EditMode 테스트 25개 통과. 재리뷰는 하지 않음(고친 것이 Assert · 주석 · 테스트 추가 · 문서라 동작 경로 변경 없음).

| # | 단계 | 심각도 | 규칙 ID | 파일:줄 | 작성자(AI/나) | 증상 → 원인 → 고치는 법 |
|---|---|---|---|---|---|---|
| 1 | 1 | 🔴 MUST | W-006 | Assets/Scripts/Runtime/Expedition/WarpPhaseEnum.cs, WarpEventsEnum.cs | AI | 새 파일 2개가 design.md 수정 파일 표에 없음 → 열거형을 파일로 분리(C-001 `*Enum`) → 사용자에게 보고, "추가 / 합치기" 중 "상관없음" 답 → 추가로 처리하고 표에 넣음. **해소** |
| 2 | 4 | 🟡 SHOULD | UNMAPPED | ExpeditionDirector.cs `HandleReturnClicked`, design.md 카메라 절 | AI | 설계는 돌아가기 때 추적 카메라 · 0.3초 블렌드, 구현은 착륙 카메라 유지 → 플레이 캡처(`preview/play_warp_exit.png`)에서 솟아오르는 로버 뒤로 행성이 멀어지는 모습이 자연스러워 구현을 택함 → design.md 카메라 절을 구현에 맞춤. **고침(문서)** |
| 3 | 5 | 🟡 SHOULD | W-012 | Assets/Tests/EditMode/ | AI | R4 · R7 테스트 없음 → `ExpeditionSceneTests.ProbeMover_LandOnceThenSitOnArrivalPoint` 추가(착륙 알림 1회 · 인자, 돌아온 뒤 도착 지점 위치 · 알림 없음). **고침** |
| 4 | 2 | 🟡 SHOULD | C-011 | LandingSite.cs `Awake` · `Show` · `HideAll` | AI | 표 칸이 비면 NullReferenceException, 어느 칸인지 모름 → 칸마다 Assert, 순회 중 null 건너뜀. **고침** |
| 5 | 1 | 🟡 SHOULD | C-006 | WarpSequence.cs 생성자, WarpSettings.cs `Timing` 생성자 | AI | public 생성자 summary 없음, `flashFadeRatio` 뜻 불명 → summary · `<param>` 추가. **고침** |
| 6 | 1~4 | 🟢 NIT | C-014 | ExpeditionDirector · WarpSequence · ProbeMover · ExpeditionCameraRig · WarpEffects · CelestialBodyPicker | AI | 비직렬화 private 필드에 명사구 주석 없음 → 붙임. **고침** |
| 7 | 1·2 | 🟢 NIT | C-001 | Assets/Scripts/Runtime/Expedition/, Landing/ | AI | 폴더 이름 단수형 → 기능 이름(탐사 흐름, 착륙)이라 복수형이 어색하고, 옮기면 네임스페이스 · 씬 직렬화 타입 이름까지 바뀜 → **예외로 남김** |
| 8 | 5 | 🟢 NIT | C-001 | ExpeditionSceneTests.cs | AI | bool `_openedByTest` → `_isOpenedByTest`. **고침** (04 · 데이터 테스트의 같은 이름은 범위 밖이라 그대로) |

## 범위 이탈
| 파일 | 이유 | 승인 | 작성자 |
|---|---|---|---|
| Assets/Scripts/Runtime/Expedition/WarpEventsEnum.cs | `WarpSequence.Tick` 반환 플래그 열거형, 파일 분리 관례 | 사용자 답 "상관없음"(2026-12-02) → 추가로 처리 | AI |
| Assets/Scripts/Runtime/Expedition/WarpPhaseEnum.cs | `WarpSequence` 단계 열거형, 파일 분리 관례 | 같음 | AI |

## 확인 필요
- R1 · R2 손맛(시연): 들어가기 2.00초 · 돌아가기 1.50초는 플레이 모드로 측정. 줄무늬 세기 · 번쩍임 밝기 · 추적 카메라 거리는 시연으로 판단.
- 들어가기 추적 구간에서 카메라가 경로 근처 행성(예: 모항 → Liege & Rise 때 언리얼 로그라이크)에 크게 가까워 보임. 통과하지는 않지만 거슬리면 `TunnelClimb`을 올림.
- 돌아가기가 끝난 직후 0.5초쯤 줄무늬가 우주 보기에 남아 사라짐(파티클 수명 0.6초). 의도한 여운으로 둠.
- `KeepHorizontalFov`가 창 크기 · 방향을 실행 중에 바꿔도 바로 따라가는지: 고정 비율(`Camera.aspect = 9:16`)로만 확인함. 시연 5번에서 실제 창 크기를 바꿔 볼 것.
- R8: Input System에서 누른 채로 액션을 다시 켤 때 `WasPressedThisFrame`이 거짓 양성을 내지 않는지는 코드 추적만 함. 실제 터치 연타는 시연 4번.
- 버튼 글자가 영어("Back to space") — 한글 폰트 없음. TODO 등록.
- Main.unity diff가 약 1.2만 줄 — 파티클 시스템 2개(줄무늬, 착륙 행성 별 배경)의 직렬화가 대부분.

## 유지할 설계
- `WarpSequence`를 Transform 없는 일반 클래스로 두고 `[Flags]` 알림으로 "교체 · 끝을 한 프레임에 같이 지남"까지 처리 — EditMode로 긴 프레임 · 길이 0 단계까지 검사됨.
- `CelestialBodyPicker`는 "켜진 동안 누른 손만 뗄 때 고름" — 상태가 바뀌어도 이전 입력이 넘어오지 않음(R8).
- 착륙 행성에 `CelestialBody`를 붙이지 않고 항성계에서 1000 떨어뜨려 04 피커 · 테스트가 모르게 함(테스트로 고정).
- `SurfacePose`는 중심 · 반지름을 갖지 않는 readonly struct라 07 주행에 그대로 씀.
- `ProbeMover`는 외형을 모르고 "어디에 서 있나"만 맡음. 착륙 알림은 `LandOn` 한 곳에서만 나감.

## 파이프라인 메모
- 플레이 모드 검증을 `EditorApplication.update`에 붙인 시나리오 구동기로 했다(6개 천체 × 가로 · 세로, 로그 + 캡처). 입력 장치 가상 클릭 없이 감독의 고르기 · 버튼 `onClick`을 직접 불러 상태 흐름을 확인했으므로, 실제 포인터 입력은 시연으로 남음.
- 테스트 실행기는 자체 빈 씬(Main Camera 포함)을 함께 열어 `Camera.main`이 엉뚱한 카메라를 돌려줄 수 있다 — 씬 테스트는 그 씬 안의 카메라를 찾아 쓴다.

---

# 2~10차 보완 (워프 게이트 · 다이브 · 입구 통과) — 리뷰

플러그인: zoe-pipeline 1.2.0   모델: 작성 claude-opus-5-5 / 리뷰 claude-opus-5-5 (zoe-pipeline:reviewer)   모드: build
토큰: 메인 세션 output 308.7k · cache read 50,813.1k · cache write 745.0k (session-stats.py, 이 세션 전체) / 리뷰 에이전트 약 112k
diff 범위: HEAD(780cfc9) 대비 커밋 안 된 변경 전체

## 지적
게이트: 통과 — 🔴 MUST 2개 모두 해소(#1 고침, #2 사용자 승인). 나머지 SHOULD · NIT는 고치거나 TODO로 넘김. 고친 뒤 컴파일 오류 없음 · EditMode 테스트 27개 통과, 씬 설정 값이 그대로인지 확인. 재리뷰는 하지 않음(#1은 분기 하나, 나머지는 문구 · 캐싱 · 값 이동 · 문서).

| # | 단계 | 심각도 | 규칙 ID | 파일:줄 | 작성자(AI/나) | 증상 → 원인 → 고치는 법 |
|---|---|---|---|---|---|---|
| 1 | 3차 | 🔴 MUST | B-001 | ExpeditionDirector.cs `Update` | AI | 돌아가기 첫 프레임이 0.01초보다 짧으면(고주사율) 교체 전 Dive 단계에서 `UpdateDive`가 돌아 착륙 행성이 한 프레임 돌고, 빠지는 동안 로버 · 카메라 자리가 어긋남 → switch가 Emerge만 들어가기/돌아가기로 나눴음 → 돌아가기는 Emerge에서만 `UpdatePullOut`, 그 밖 단계는 아무것도 안 함. **고침** |
| 2 | 4~10차 | 🔴 MUST | W-006 | GatePath.cs, GatePathTests.cs, WarpEffects.cs(삭제) | AI | design.md 수정 파일 표에 없음 → 사용자 답 "셋 다 넣기"(2026-12-02) → design.md "수정 파일 (4차 이후 추가)" · 승인 기록. **해소** |
| 3 | 3차 | 🟡 SHOULD | C-021 | WarpPhaseEnum.cs summary | AI | "돌아가기는 앞 단계 0초"인데 Dive는 0.01초 → summary를 실제 동작(Dive를 아주 짧게, 끝의 교체만 지남)에 맞춤. **고침** |
| 4 | 2차 | 🟡 SHOULD | C-021 | ExpeditionSceneTests.cs `MeasureBodySurface` 주석 | AI | "탐사선 메시는 뺀다"지만 코드는 게이트만 뺌 → 탐사선은 천체 자식이 아니라고 주석을 고침. **고침** |
| 5 | 정리 | 🟡 SHOULD | C-011 | ExpeditionDirector.cs `HandlePicked` | AI | 일곱 조건을 한 메시지로 묶음 → `IsFound`로 대상별 `x 찾지 못함 (천체) → 이동하지 않음`. **고침** |
| 6 | 3차 | 🟡 SHOULD | C-018 | ExpeditionDirector.cs `SetBeamVisible` | AI | 프레임 경로에서 `GetComponentsInChildren` → Awake에서 `_beamParts`로 캐싱. **고침** |
| 7 | 3~10차 | 🟡 SHOULD | C-012 | ExpeditionDirector.cs | AI | 감각 수치가 코드에 박힘 → `RelayPullOutRatio` · `EntrySwingLength` · `EntryCameraLookShift` · `GateGlowRiseRatio` · `BeamHideRatio` · `EmergeBend`를 `WarpSettings`로 옮김(기본값 = 원래 값, 씬 값 확인). 다이브 곡선 모양 상수(0.002 · 1.4)는 알고리즘 모양이라 `InterpolateDive` 안 상수로 둠. **고침** |
| 8 | 전체 | 🟡 SHOULD | C-013 | ExpeditionDirector.cs | AI | 상태 · 길 기하 · 카메라 자세 · 게이트 크기 · 빛줄기가 한 클래스 → 길 기하는 `GatePath`로 뺐고, 나머지 나누기는 TODO.md "(07 전에) ExpeditionDirector 책임 나누기". **TODO** |
| 9 | 8 · 9차 | 🟡 SHOULD | UNMAPPED | spec.md R12 | AI | "떠오름 없음"이 8 · 9차(입구 높이로 떠오름)와 충돌 → R12를 대체됨으로 표시하고 새 내용 적음. **고침(문서)** |
| 10 | 3차 | 🟢 NIT | C-023 | WarpSettings.cs `Timing` | AI | 옛 이름 `FormerlySerializedAs` 셋이 커밋된 에셋에 없던 이름이고 씬은 이미 새 이름 → 지움. **고침** |
| 11 | 전체 | 🟢 NIT | C-002 | 변경한 .cs | AI | LF 줄바꿈 · 140자 넘는 줄 · 빈 줄 두 개 → 모두 CRLF로, 긴 조건은 `IsFound` 줄로 나눔, 빈 줄 정리. **고침** |

## 범위 이탈
| 파일 | 이유 | 승인 | 작성자 |
|---|---|---|---|
| Assets/Scripts/Runtime/Expedition/GatePath.cs (+.meta) | 입구로 들어가고 나오는 베지어 길(8 · 9차), 정리에서 감독에서 분리 | 사용자 "셋 다 넣기"(2026-12-02) | AI |
| Assets/Tests/EditMode/GatePathTests.cs (+.meta) | GatePath 끝점 · 표면 아래로 안 감 · 방향 매끄러움 테스트 | 같음 | AI |
| Assets/Scripts/Runtime/Expedition/WarpEffects.cs (+.meta, 삭제) | 4 · 5차 줄무늬 · 번쩍임 없앰. Unity `AssetDatabase.DeleteAsset`으로 지움(A-004) | 같음 | AI |

## 확인 필요
- 시연: 게이트 입구로 돌아 들어감 → 빛줄기 → 다이브 → 교체 → 입구에서 나와 착륙. 사용자 시연으로 "이 정도면 ok"(2026-12-02, 10차 뒤). 정리 · 리뷰 고침 뒤에는 다시 보지 않았다 — 동작이 같은지는 길 숫자(입구 가운데에서 0.06 안 · 끝 돌기 1°)와 설정 값으로만 확인.
- 서 있는 천체를 다시 고를 때 출발 · 도착 게이트가 같아짐 → TODO.md 등록.
- `PrepareTargetGate`의 전제(우주 보기 게이트가 천체 `Visual` 바로 아래, 회전이 착륙 행성 게이트와 같음)는 씬을 만든 스크립트로 맞췄고 테스트로는 고정하지 않음.
- 아주 긴 프레임(0.7초 넘게)이 Relay · Dive 시작을 건너뛰면 도착 게이트가 중간 크기로 남을 수 있음 — 돌아가기에서 되돌리므로 남는 문제는 없어 보이나 따로 확인 안 함.
- SpaceSurvival · LiegeAndRise · HomePort는 나오는 길이 90° 굽어 커브가 조금 급함.

## 유지할 설계
- 작은 행성과 착륙 행성의 Visual 회전을 맞추고 `ToLocal` / `FromLocal`로 카메라 · 로버 자세를 옮겨 같은 화면에서 바꿔 끼우기.
- 크기 바꾸기는 카메라가 멀 때만(빛줄기 동안 · 돌아가기 70% 뒤).
- `GatePath`: 길이 표로 고르게 진행, 방향은 곡선 위에서 다시 계산, 표면 아래로 안 내려감.
- 게이트로 가는 장면은 로버를 따라 돌지 않는 고정 구도.
- `ShowLanded` · `Activate`에서 `PreviousStateIsValid = false`.

## 파이프라인 메모
- 이 회차들은 화면을 직접 보지 못해 "길이 입구 가운데를 몇 거리로 지나나 · 끝에서 몇 도 도나" 같은 숫자를 에디터 스크립트로 재서 확인했다. 꺾임 · 떨림처럼 카메라 감각 문제는 숫자로 미리 못 잡았고 사용자 시연에서 나왔다.
- 회고 보고서는 새 세션에서 이 기능 폴더와 session-stats 출력으로 쓰기를 권함.
