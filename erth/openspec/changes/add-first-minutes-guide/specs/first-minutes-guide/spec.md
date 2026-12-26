## ADDED Requirements

### Requirement: Prologue is three lines and skippable
프롤로그(`intro` 대화)는 세 줄이어야 하고(SHALL), 화면에 `건너뛰기`가 늘 보여야 한다(SHALL). 건너뛰기(탭 · 클릭 · Esc · Start)는 대화를 끝까지 본 것과 같이 플레이 씬으로 가며 이야기는 `TalkToGrandma` 부터다(SHALL).

#### Scenario: 건너뛰기
- **WHEN** 프롤로그 중 `건너뛰기`를 누르거나 Esc 를 누른다
- **THEN** 플레이 씬이 열리고 목표는 "할머니에게 말 걸기"다
- **AND** 인트로 대화는 다시 나오지 않는다

### Requirement: Movement hint on first play
새 게임 첫 플레이에서(`HelpSeen` 이 아닐 때) 이동 키 그림이 깜빡여야 하고(SHALL), 플레이어가 움직이면 사라져야 한다(SHALL). 터치는 스틱 그림, 패드는 왼쪽 스틱을 보인다. 한 번 본 뒤에는 다시 나오지 않는다(SHALL NOT). 예전 저장 · 이어 하기에는 나오지 않는다.

#### Scenario: 첫 이동
- **WHEN** 새 게임에서 프롤로그를 마친 뒤 처음 움직인다
- **THEN** 이동 그림이 사라지고 `HelpSeen` 이 켜진다

### Requirement: One-line goal with dots
안내 중 HUD 목표는 12자 안팎 한 줄이어야 하고(SHALL) 진행은 글자 대신 점(●○)으로 보여야 한다(SHALL).

#### Scenario: 단계 진행
- **WHEN** 안내가 3/13 단계다
- **THEN** 제목은 점 13개(●●○○…)이고 한 줄 목표가 보인다

### Requirement: Arrow to the next place
갈 곳이 있는 안내 단계(할머니 · 숲 폐허 · 집 앞 · 모닥불)는 그 위에 노란 화살표가 위아래로 까딱여야 하고(SHALL), 화면 밖이면 가장자리에서 그쪽을 가리켜야 하며(SHALL), 단계를 마치면 사라져야 한다(SHALL).

### Requirement: Reward word
안내 단계를 마칠 때마다 큰 두 단어(예: `꽃밭 +1`)와 보상 효과음이 나와야 한다(SHALL). 대화 · 메뉴가 열려 있으면 닫힌 뒤에 보인다.

### Requirement: First night
잠자기 단계는 한 줄(`집 앞에서 잠자기`)과 키 그림 하나로 보인다. 키 그림은 집 앞에 있을 때만 나온다.

## MODIFIED Requirements

### Requirement: Intro dialogue
`intro` 대화는 세 줄이다 (할머니 회상 · 모모 · 할머니의 부탁). 게임 데이터와 웹 미리보기가 같다.
