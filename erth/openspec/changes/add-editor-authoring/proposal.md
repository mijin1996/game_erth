## Why

맵 · 캐릭터 · 시스템이 모두 ▶ 실행 중에만 코드로 만들어져, 편집 화면(하이어라키 · 씬 뷰 · 인스펙터)에서는 아무것도 보이지 않고 손댈 수 없었다. 빈(Untitled) 씬에서 ▶ 하면 파란 화면만 나왔고, 하이어라키 이름(Fx · Sfx · Hud …)만으로는 어떤 코드인지 알 수 없었다. 첫 조작 안내는 긴 글이라 읽히지 않았고, 기기(PC · 휴대폰 · 태블릿)별 UI 차이도 없었다.

## What Changes

- ▶ 는 어떤 씬에서 눌러도 게임 처음부터 시작 (씬 분리 뒤로는 타이틀부터 — `add-scene-flow`)
- 플레이 씬(예전 Main)에 게임 오브젝트를 미리 배치: `맵 편집 (MapPreview)` · `게임 시작 (GameBootstrap)` · `Main Camera`(CameraRig) · `게임 (Game)` + 시스템 자리 13개 · `1P 주인공` / `2P 하루 (PlayerSlot)` — ▶ 때 게임이 이 오브젝트를 그대로 씀
- 하이어라키 이름 = "하는 일 (클래스)" (`SceneNames`), 역할이 안 보이던 클래스 이름 변경 (`…Gateway`→`…Repository`, `CombatRules`→`CombatService`, `DayNightClock`→`DayNightService`)
- 맵 표식(모닥불 · 폐허 · 동굴 · 균열 · 마을 모서리 · 바위문 · 보스 지역)을 끌면 `erth-data.json` 의 `world` 에 저장, 나무 · 바위는 씬 표식 그대로 게임에 나옴, 맵 아래 도감(모든 그림)
- `GameBootstrap` 인스펙터에서 게임 데이터 전체를 탭으로 수정 · 저장, 기기 설정(자동 · PC · 휴대폰 · 태블릿)과 UI 크기
- 카메라: 씬 카메라 값(위치 · Size · 배경)을 덮어쓰지 않고, 따라가기 · 오프셋 · 흔들림 · 히트스톱을 인스펙터에서 조절
- 첫 조작 안내: 대화 · 긴 글 대신 "조작 익히기" — 반투명 화면 위 큰 키 그림을 하나씩, 해 보면 ✓ 로 다음, 마지막에 나머지 키 모아 보기, H 로 다시 보기
- 메뉴 **erth → 문서 (OpenSpec)**: Assets 밖의 `openspec/` · `docs/` 문서를 Unity 안에서 읽기

## Impact

- Specs: editor-authoring(새 기능), shared-game-data, input-controls, save-and-settings, combat
- Code: Presentation(`Bootstrap/SceneNames · SceneNote · CameraRig · GameBootstrap · Game`, `World/MapLayout · MapMarker · MapPreview · WorldView`, `Player/PlayerSlot`, `UI/ControlsGuide · UiKit`), Editor(`MapPreviewTools · MapPreviewInspector · GameDataPanel · GameBootstrapInspector · DocsWindow`, `ProjectSetup`), Domain/Data 이름 변경
- Tests: `World/MapLayoutTests`, `Setup/ProjectSetupTests` 1개
- 웹 미리보기: 나무 · 바위 위치는 아직 기본 자리(씨앗 7) — 씬에서 옮긴 자리와 다를 수 있음
