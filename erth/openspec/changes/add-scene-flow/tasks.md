## 1. 구현
- [x] 1.1 `GameSession` · `SceneFlow` · 씬 이름 상수 + 테스트
- [x] 1.2 `Main.unity` → `Play.unity`, 빌드 순서 타이틀 · 캐릭터 · 플레이 + 테스트
- [x] 1.3 플레이 씬 시작: 세션대로 새 이야기 / 이어 하기, 바로 열면(에디터) 새 이야기, "타이틀로" = 씬 이동, 옛 타이틀 · 캐릭터 화면 코드 제거
- [x] 1.4 UI 모양 PNG 굽기(`UiAssets`) · 테마에 연결
- [x] 1.5 `FlowScenesStep`: 타이틀 · 캐릭터 씬을 씬 오브젝트로 생성
- [x] 1.6 `TitleScreen` · `CharacterCreator`(6단계 `CreatorSteps`) + 테스트
- [x] 1.7 ▶ 시작 위치 메뉴(타이틀부터 / 지금 씬부터) · 씬 열기 메뉴 + 테스트

## 2. 확인 (Unity)
- [ ] 2.1 컴파일 오류 0 · EditMode 테스트 통과, `Assets/Scenes` 에 Title · Character · Play
- [ ] 2.2 ▶ → 타이틀 → 혼자 하기 → 6단계 → 시작! → 고른 모습으로 플레이 시작
- [ ] 2.3 바로 시작 · 무작위 · 이전/다음 · Esc/Enter, 이름 비우면 "나"
- [ ] 2.4 일시정지 → 저장하고 타이틀로 → 이어 하기 → 이어서 플레이
- [ ] 2.5 erth → ▶ 지금 연 씬부터 → 플레이 씬 열고 ▶ → 바로 새 이야기
- [ ] 2.6 타이틀 · 캐릭터 씬의 버튼 · 그림을 하이어라키에서 옮기면 ▶ 에도 그대로
- [ ] 2.7 확인 끝나면 `openspec archive add-editor-authoring` 다음 `openspec archive add-scene-flow`
