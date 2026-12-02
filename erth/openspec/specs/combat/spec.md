# combat Specification

## Purpose
슬라임 계열 괴물과 숲의 수호자를 상대로 검 · 망치 · 활, 구르기 · 점프 무적, 아슬아슬하게 피하는 그레이즈를 써서 싸우는 탄막 액션. 쓰러지면 동료가 부활시키고, 맞는 순간의 손맛(히트스톱 · 흔들림 · 피해 숫자)을 준다.

## Requirements

### Requirement: Weapons unlock from buildings
검은 처음부터, 망치는 대장간, 활은 궁수탑을 지으면 쓸 수 있어야 한다(SHALL).

#### Scenario: Swap only unlocked weapons
- **WHEN** 대장간만 지은 상태에서 무기 교체를 누른다
- **THEN** 검 ↔ 망치만 오간다

### Requirement: Dodge and graze
구르기 중·점프 중에는 탄에 맞지 않고, 탄을 아슬아슬하게 피하면 골드를 받아야 한다(SHALL). 밤에는 그레이즈 골드가 데이터 배율만큼 늘어난다.

#### Scenario: Graze at night
- **WHEN** 밤에 탄이 그레이즈 반경 안을 스치고 지나간다
- **THEN** 골드를 2배로 받고 "GRAZE" 연출이 나온다

### Requirement: Down, revive, respawn
체력이 0이 되면 쓰러지고, 동료가 옆에 있으면 부활하며, 버티기 시간이 끝나면 마을에서 골드 일부를 잃고 일어나야 한다(SHALL). 둘 다 쓰러지면 게임오버.

#### Scenario: Partner revives
- **WHEN** 쓰러진 플레이어 옆에 동료가 부활 시간 동안 서 있다
- **THEN** 체력 절반으로 일어난다

### Requirement: Hit feel
공격이 맞으면 히트스톱·흔들림·피해 숫자·넉백이 나와야 한다(SHALL). 설정에서 흔들림·번쩍임을 끌 수 있다.

#### Scenario: 공격이 괴물에 맞음
- **WHEN** 검으로 잿방울을 친다
- **THEN** 아주 잠깐 화면이 멈추고(히트스톱) 흔들리며, 피해 숫자가 뜨고 괴물이 밀려난다

#### Scenario: 흔들림 끄기
- **WHEN** 설정에서 화면 흔들림 · 번쩍임을 끈다
- **THEN** 공격이 맞아도 화면이 흔들리거나 번쩍이지 않는다

