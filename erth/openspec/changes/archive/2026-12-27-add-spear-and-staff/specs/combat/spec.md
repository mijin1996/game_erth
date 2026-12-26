## ADDED Requirements

### Requirement: Spear
창은 공격 간격 0.40초, 공격력 보정 +1이며 앞쪽 사거리 32px · 폭 10px 선 위의 괴물과 자원을 모두 맞혀야 한다(SHALL). 이야기(숲의 이야기)를 끝내면 무기 교체 목록에 나타난다.

#### Scenario: 일렬 관통
- **WHEN** 창으로 앞 30px 안에 일렬로 선 괴물 두 마리를 찌른다
- **THEN** 두 마리 모두 같은 피해를 입는다

#### Scenario: 옆이나 뒤는 맞지 않음
- **WHEN** 괴물이 폭 절반(5px)보다 옆에 있거나 뒤에 있다
- **THEN** 맞지 않는다

#### Scenario: 이야기 전에는 없음
- **WHEN** 이야기를 아직 끝내지 않았다
- **THEN** 무기 교체 목록에 창이 없다

### Requirement: Staff
지팡이는 공격 간격 0.50초로 속도 180의 마법 탄을 쏘며, 탄이 괴물에 맞을 때마다 마나 0.5가 돌아와야 한다(SHALL). 들고 있는 동안 마법 시전 피해에 +1을 더한다. 마법 서재를 지으면 교체 목록에 나타난다.

#### Scenario: 맞힐 때 마나 회복
- **WHEN** 지팡이 탄이 괴물을 한 번 맞힌다
- **THEN** 마나가 0.5 늘고 최대 마나를 넘지 않는다

#### Scenario: 마법 피해 보너스
- **WHEN** 지팡이를 들고 마법을 쓴다
- **THEN** 마법 피해가 1 더 크다. 다른 무기에서는 그대로다

### Requirement: Weapon data compatibility
무기 데이터에 새 항목이 없으면 기존 무기와 같게 동작해야 한다(SHALL).

#### Scenario: 새 항목 없음
- **WHEN** 무기 데이터에 `lineWidth` · `manaOnHit` 등이 없다
- **THEN** 값은 0 · false 로 읽히고 검 · 망치 · 활은 달라지지 않는다
