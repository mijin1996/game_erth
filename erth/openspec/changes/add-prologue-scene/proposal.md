## 왜
게임을 시작하면 플레이 씬 안에서 회상 대화가 바로 열려 HUD · 조작 버튼이 함께 보이고, 대화에 집중하기 어렵다. 회상(인트로)을 따로 씬으로 두고 플레이 씬은 할머니에게 말 걸기부터 시작한다.

## 무엇을
- 새 씬 `Prologue`: 캐릭터 만들기 다음, 플레이 앞. 모닥불 · 할머니 · 주인공이 있는 밤 장면에서 데이터의 `intro` 대화만 보여 준다
- 대화가 끝나거나 `Skip` 을 누르면 플레이 씬으로 가고, 플레이는 `TalkToGrandma` 단계부터 시작한다
- 대화창은 `Game` 을 모르고도 쓰도록 호스트(`IDialogueHost`)를 주입받는다

## 달라지지 않는 것
- 이어 하기는 타이틀 → 플레이 (프롤로그를 거치지 않음)
- 플레이 씬을 에디터에서 바로 연 경우는 지금처럼 플레이 씬 안에서 인트로가 나온다 (개발용)
- 인트로 대사 · 꽃씨 선물 등 이야기 규칙은 그대로 (`story-progression`)

## Impact
- 명세: game-flow
- 코드: `SceneFlow` · `GameSession`, `PrologueScreen`(새), `IDialogueHost`(새), `DialogueBox`, `Game.StartNew`, `CharacterCreator`
- 에디터: `FlowScenesStep` (Prologue 씬 만들기), `FlowScenesFill`, `BuildSettingsStep` (타이틀 → 캐릭터 → 프롤로그 → 플레이)
