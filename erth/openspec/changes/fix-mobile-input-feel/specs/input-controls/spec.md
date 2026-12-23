## ADDED Requirements

### Requirement: Touch button size
터치 버튼과 일시정지 버튼은 휴대폰 UI 배율을 따르고 48dp(화면 조각 42단위) 이상이며 서로 겹치지 않아야 한다(SHALL).

#### Scenario: 휴대폰에서 작은 버튼
- **WHEN** 휴대폰에서 속성 · 무기 · 건설 버튼을 누른다
- **THEN** 손가락으로 옆 버튼을 건드리지 않고 눌린다

### Requirement: HUD follows device scale
휴대폰 · 태블릿에서 HUD 는 터치 버튼 · 건설 막대와 같은 UI 배율을 따라야 한다(SHALL).

#### Scenario: 휴대폰 HUD
- **WHEN** 휴대폰에서 게임을 시작한다
- **THEN** HUD 아이콘과 글자가 PC 화면 비율보다 1.15배 크게 보인다

### Requirement: Safe area
HUD · 터치 버튼 · 조이스틱 · 건설 막대는 화면의 안전 영역 안에 놓여야 한다(SHALL). 크기를 줄이거나 늘리지 않고 자리만 옮긴다.

#### Scenario: 노치 있는 휴대폰
- **WHEN** 노치가 왼쪽인 가로 화면에서 게임을 한다
- **THEN** 조이스틱과 왼쪽 위 상태창이 노치에 가리지 않고 도트 모양은 그대로다

### Requirement: Hints follow the device
조작 안내는 마지막에 쓴 장치(키보드 · 마우스, 게임패드, 터치)의 이름으로 보여야 한다(SHALL).

#### Scenario: 패드를 잡음
- **WHEN** 키보드로 하다가 게임패드 버튼을 누른다
- **THEN** 조작 안내가 X · A · B 같은 패드 버튼 이름으로 바뀐다

### Requirement: Closing a window does not leak input
창(일시정지 · 잠자기 · 정산 등)을 닫은 입력이 바로 공격 · 점프로 이어지지 않아야 한다(SHALL).

#### Scenario: 패드 A 로 계속하기
- **WHEN** 일시정지 창의 `계속` 을 패드 A 로 누른다
- **THEN** 창만 닫히고 주인공은 점프하지 않는다
