# input-controls Specification

## Purpose
PC(키보드·마우스·게임패드)와 모바일(터치)에서 같은 게임을 편하게 조작한다. 로컬 2인을 위해 한 키보드를 둘이 나눠 쓸 수 있다.

## Requirements

### Requirement: PC keyboard layout
동작마다 키는 하나여야 한다(SHALL). 1P는 WASD 이동 · F 공격 · Space 점프 · C 구르기 · V 마법 · E 속성 · Q 무기 · Z 건설 · Esc 일시정지다. 보조 키는 두지 않는다.

#### Scenario: Attack with F
- **WHEN** 1P가 F를 누른다
- **THEN** 공격하고, 주민 옆이면 말을 건다

#### Scenario: Jump with Space
- **WHEN** 1P가 Space를 누른다
- **THEN** 점프한다

### Requirement: Mouse aim on PC
1P는 마우스 왼쪽 클릭으로 공격, 오른쪽 클릭으로 마법을 쓰고, 커서 쪽으로 조준해야 한다(SHALL). UI 위 클릭은 게임 입력이 되지 않는다.

#### Scenario: 커서 쪽으로 공격
- **WHEN** 1P가 커서를 왼쪽 위 괴물에 두고 왼쪽 클릭한다
- **THEN** 주인공이 그쪽을 보고 공격한다

#### Scenario: UI 클릭은 게임 입력이 아님
- **WHEN** 일시정지 버튼을 마우스로 누른다
- **THEN** 메뉴만 열리고 공격은 나가지 않는다

### Requirement: Gamepad layout
게임패드는 X 공격 · A 점프 · B 구르기 · Y 무기 · RT 마법 · LB 속성 · Select 건설 · Start 일시정지 · 왼쪽 스틱 이동 · 오른쪽 스틱 조준이어야 한다(SHALL).

#### Scenario: 패드로 구르기
- **WHEN** 게임패드의 B 버튼을 누른다
- **THEN** 바라보는 방향으로 구르고 구르는 동안 무적이다

### Requirement: Local 2P on one keyboard
같은 기기 2인은 지금 타이틀에서 숨겨 둔다(SHALL). 켰을 때 2P는 방향키 · Enter 공격 · ' 마법 · ; 속성 · / 점프 · 오른쪽 Shift 구르기 · . 무기를 쓰고, 1P는 혼자든 둘이든 방향키에 반응하지 않는다.

#### Scenario: 한 키보드 두 사람
- **WHEN** 같은 기기 2인을 켜고 2P가 방향키로 움직이고 Enter를 누른다
- **THEN** 2P(하루)만 움직이고 공격한다

### Requirement: Mobile touch controls
모바일에서는 왼쪽 가상 스틱과 오른쪽 버튼(공격·점프·구르기·마법·속성·무기·건설)과 일시정지 버튼이 보여야 하고(SHALL), PC에서는 보이지 않는다.

#### Scenario: Phone play
- **WHEN** 안드로이드 폰에서 게임을 시작한다
- **THEN** 터치 버튼으로 모든 행동을 할 수 있고 대화는 `Next` · `Skip` 으로 넘긴다

### Requirement: Dialogue buttons
대화창은 PC · 모바일 모두 `Next` · `Skip` 버튼으로만 넘어가고(SHALL), 키보드나 버튼 밖 터치로는 넘어가지 않는다. 게임패드는 A 가 `Next` 다.

#### Scenario: 키로는 넘어가지 않음
- **WHEN** 대화 중 F 나 Enter 를 누른다
- **THEN** 대화는 그대로다

### Requirement: Dialogue does not leak input
대화를 넘긴 입력이 바로 공격이나 다시 말 걸기로 이어지지 않아야 한다(SHALL).

#### Scenario: 대화 넘기기 뒤 공격 안 나감
- **WHEN** 마지막 대사를 `Next` 로 넘긴다
- **THEN** 대화만 닫히고 같은 입력으로 공격하거나 다시 말을 걸지 않는다

### Requirement: 기록 창
기록 창은 탭 `이야기` / `목표` / `마법` / `수집` / `재능` 을 이 순서로 가져야 한다(SHALL). `목표` 탭은 갈래별 지금 목표 · 진행 막대 · 갈래 고르기를 보여 준다. 하루가 합류하면 탭 줄 오른쪽에 `하루와 함께` 작은 단추가 있다. 일시정지 창의 '기록' 카드(계속하기 바로 아래) 또는 키 B 로 열고, Esc · X · B 로 닫으면 연 화면(일시정지 창 또는 게임)으로 돌아간다.

#### Scenario: 탭 이동
- GIVEN 기록 창이 열려 있다
- WHEN 마우스로 탭을 누르거나 ← → · 패드 LB / RB 를 누른다
- THEN 옆 탭으로 바뀌고 양 끝에서는 반대편으로 이어진다

#### Scenario: 재능 집중 고르기
- GIVEN 재능 탭이 열려 있다
- WHEN '집중 없음' 또는 재능 칸을 누른다
- THEN 그 재능이 집중으로 저장되고 고른 칸에 ✓ 가 붙는다
