# TODO

작업 범위 밖에서 발견해 미뤄 둔 문제. 해당 작업 번호에서 처리한다.

- [ ] **(10 빌드 최적화) 쓰지 않는 패키지 정리** — `Packages/manifest.json`에 `com.unity.ai.assistant`, `com.unity.ai.inference`(Sentis), `com.unity.visualscripting`, `com.unity.collab-proxy`, `com.unity.multiplayer.center`가 들어 있다. 첫 로딩 10초 목표에 비해 빌드 용량·스크립트 정의(`SENTIS_ANALYTICS_ENABLED`)가 늘 수 있다. 실제 빌드 크기를 재 보고 뺄지 정한다. (01 작업 중 발견)
  - 12/1 빈 씬 Web 빌드 측정: 전체 16.4MB(비압축). 이 중 Sentis 셰이더(`ConvGeneric.compute` 6.5MB 등)가 약 7.7MB, Unity 스플래시 로고 텍스처 2.7MB, URP FilmGrain 텍스처가 장당 256KB.
- [ ] **(02 에셋 정리) `Assets/Resources` 폴더** — 안에 Test Framework가 만든 `PerformanceTest*.json`(gitignore 대상)만 있다. `Resources` 폴더 내용은 빌드에 통째로 들어가므로, 쓰지 않으면 폴더째 지운다. (01 작업 중 발견)
  - 12/1 02 작업 때 확인: 폴더가 비어 있어 지금은 빌드에 영향이 없다. 지우려면 Unity 에디터에서 지운다(.meta를 손으로 지우지 않는다).
