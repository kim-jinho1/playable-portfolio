# TODO

작업 범위 밖에서 발견해 미뤄 둔 문제. 해당 작업 번호에서 처리한다.

- [ ] **(10 빌드 최적화) 쓰지 않는 패키지 정리** — `Packages/manifest.json`에 `com.unity.ai.assistant`, `com.unity.ai.inference`(Sentis), `com.unity.visualscripting`, `com.unity.collab-proxy`, `com.unity.multiplayer.center`가 들어 있다. 첫 로딩 10초 목표에 비해 빌드 용량·스크립트 정의(`SENTIS_ANALYTICS_ENABLED`)가 늘 수 있다. 실제 빌드 크기를 재 보고 뺄지 정한다. (01 작업 중 발견)
  - 12/1 빈 씬 Web 빌드 측정: 전체 16.4MB(비압축). 이 중 Sentis 셰이더(`ConvGeneric.compute` 6.5MB 등)가 약 7.7MB, Unity 스플래시 로고 텍스처 2.7MB, URP FilmGrain 텍스처가 장당 256KB.
- [ ] **(02 에셋 정리) `Assets/Resources` 폴더** — 안에 Test Framework가 만든 `PerformanceTest*.json`(gitignore 대상)만 있다. `Resources` 폴더 내용은 빌드에 통째로 들어가므로, 쓰지 않으면 폴더째 지운다. (01 작업 중 발견)
  - 12/1 02 작업 때 확인: 폴더가 비어 있어 지금은 빌드에 영향이 없다. 지우려면 Unity 에디터에서 지운다(.meta를 손으로 지우지 않는다).
- [ ] **(02 에셋 정리) 에셋 문서의 텍스처 설명이 틀림** — `Docs/assets/에셋_후보.md`는 "FBX 임포터가 `Textures` 폴더를 찾아 Atlas.png를 붙인다"고 적었지만, Quaternius FBX에는 텍스처 연결이 아예 없어 모델이 흰색으로 나왔다. 04에서 `Assets/Materials/QuaterniusAtlas.mat`를 만들고 FBX 90개의 `Atlas` 재질을 여기에 연결해 고쳤다. 문서의 해당 줄을 고친다. (04 작업 중 발견)
- [ ] **(05 탐사선 또는 필요할 때) 재질 이름이 다른 Quaternius FBX 2개** — 재질 이름이 `Glub_Main`, `Atlas.001`인 모델(캐릭터 쪽으로 보임)은 04의 재질 연결에서 빠졌다. 그 모델을 쓸 때 흰색이면 같은 방식으로 연결한다. (04 작업 중 발견)
  - 12/1 05 작업 때 확인: 탐사선 `Rover_1`은 `QuaterniusAtlas.mat`가 제대로 붙어 있어 해당 없음. 두 모델은 아직 쓰는 곳이 없다.
- [ ] **(06 클릭/UI) 공전 중 화면 가림** — 천체끼리 3D로 겹치지는 않지만(테스트로 확인), 공전하다 보면 궤도 천체가 카메라에서 볼 때 중앙 행성 뒤로 지나가 일부가 가려진다(`Docs/features/star-system-scene/preview/orbit_strip.png`의 t=360s). 클릭 대상이 가려지면 어떻게 할지(마우스를 올리면 공전 멈춤, 강조 표시 등) 06에서 정한다. (04 작업 중 발견)
- [ ] **(06 클릭/UI) 모항 강조** — 모항이 작은 기지를 얹은 행성이라 첫 화면에서 '출발점'으로 눈에 띄지 않는다. 외곽선, 빛나는 효과, 라벨, 마우스를 올렸을 때 반응 등을 06에서 정한다. 05에서 탐사선이 모항에 서 있는 것도 표시가 된다. (04 작업 중 사용자 의견)
