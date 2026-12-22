## 1. 규칙 (테스트 먼저)
- [x] 1.1 GameSession: 새 요청은 프롤로그를 안 본 상태, `FinishPrologue` 뒤 본 상태, `Clear` 로 초기화
- [x] 1.2 대화창이 호스트로 열기 · 닫기 · 이름을 얻어 `Game` 없이 끝까지 간다
- [x] 1.3 빌드 순서: 타이틀 → 캐릭터 → 프롤로그 → 플레이
## 2. 구현
- [ ] 2.1 `SceneFlow.ToPrologue`, `CharacterCreator` 끝에서 프롤로그로
- [ ] 2.2 `IDialogueHost` · `GameDialogueHost` · `DialogueBox` 호스트 주입
- [ ] 2.3 `PrologueScreen`
- [ ] 2.4 `Game.StartNew(mode, introDone)`
- [ ] 2.5 에디터: 프롤로그 씬 만들기 · 빌드 순서
## 3. 확인
- [ ] 3.1 erth → Setup Project 로 씬 생성, ▶ Play 타이틀부터 프롤로그 → 플레이, Skip, 이어 하기
- [ ] 3.2 끝나면 `openspec/specs/game-flow` 에 합치고 README 씬 표에 `Prologue` 추가
