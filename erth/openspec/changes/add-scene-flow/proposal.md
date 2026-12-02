## Why

타이틀 · 캐릭터 만들기 · 플레이가 한 씬(Main)에 섞여 있고 메뉴 화면은 ▶ 때 코드로 만들어져, 화면별로 열어 보고 고칠 수 없었다. 캐릭터 만들기는 9줄의 `◀ 1/4 ▶` 가 한 화면에 몰려 무엇을 고르는지 보이지 않았다.

## What Changes

- 씬 3개: `Title` → `Character` → `Play`(예전 Main), 빌드 순서도 이대로. 선택(혼자/둘이 · 이름 · 외형 · 이어 하기)은 `GameSession` 이 넘긴다
- 타이틀 · 캐릭터 화면을 씬 오브젝트로 배치 (배경 · 로고 · 버튼 · 미리보기 칸) — UI 도트 모양을 PNG 에셋으로 구워 씬에 저장 가능하게
- 캐릭터 만들기 6단계: 피부 → 머리(모양 · 색) → 눈 → 옷(윗옷 · 색 · 아래옷) → 꾸미기(모자 · 소품) → 이름. 큰 움직이는 미리보기, 색 동그라미 · 이름 칩, 단계 점, 무작위 · 바로 시작
- ▶ 시작 위치: 기본은 타이틀부터, 메뉴로 "지금 연 씬부터(개발용)" 전환 — 플레이 씬을 바로 열어 ▶ 하면 새 이야기로 곧장 시작
- 메뉴 erth → 씬 열기 (1. 타이틀 · 2. 캐릭터 만들기 · 3. 플레이), 플레이 씬의 "타이틀로"는 타이틀 씬으로 이동

## Impact

- Specs: game-flow(새 기능), editor-authoring(▶ 시작 위치 — 진행 중 변경 `add-editor-authoring` 안에서 고침)
- Code: Presentation(`Bootstrap/GameSession · SceneNames · GameBootstrap · Game`, `UI/TitleScreen · CharacterCreator · CreatorSteps · UiTheme · Overlays`), Editor(`FlowScenesStep · UiAssets · BuildSettingsStep · ProjectSetup · SetupPaths`)
- Scenes: `Assets/Scenes/Title.unity` · `Character.unity` 새로, `Main.unity` → `Play.unity` (GUID 유지)
- Tests: `Flow/SceneFlowTests`, `Setup/ProjectSetupTests` 2개 수정
