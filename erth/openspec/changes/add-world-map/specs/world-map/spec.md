## ADDED Requirements

### Requirement: Open the map
PC 는 `M`, 모든 기기는 일시정지의 `전체 지도` 로 열어야 한다(SHALL). `M` 또는 `Esc` 로 닫는다. 혼자 할 때는 지도가 열려 있는 동안 게임이 멈춘다.

#### Scenario: Open with M
- **WHEN** 플레이 중 `M` 을 누른다
- **THEN** 전체 지도가 열리고 게임이 멈춘다

### Requirement: My island
가운데에 내 섬을 보여야 하고(SHALL), 마을 · 폐허 · 동굴 · 균열의 위치와 지금 내 자리를 표시한다. 이야기에서 아직 열리지 않은 곳은 `?` 로 가린다(SHALL).

#### Scenario: Not discovered yet
- **WHEN** 하루를 만나기 전에 지도를 연다
- **THEN** 폐허 자리는 `?` 다

### Requirement: Friend islands
친구 섬은 친구가 된 순서대로 둘레의 20자리에 놓여야 한다(SHALL). 끊긴 친구의 자리는 비우고 다른 섬은 옮기지 않는다. 섬에는 이름, 성장 단계, 올린 때를 보여 준다. 섬을 고르면 `마을 구경` 버튼이 나온다.

#### Scenario: Visit from the map
- **WHEN** 친구 섬을 고르고 `마을 구경` 을 누른다
- **THEN** 그 마을 구경 화면이 열린다

#### Scenario: Offline
- **WHEN** 인터넷 없이 지도를 연다
- **THEN** 내 섬만 보이고 "친구 섬은 인터넷에 연결하면 보여요" 가 보인다

### Requirement: Growth stage
성장 단계는 꾸미기를 뺀 건물 8종의 레벨 합(최대 24)으로 정해야 한다(SHALL): 0~5 `새싹`, 6~11 `마을`, 12~17 `큰 마을`, 18~24 `번성`. 단계마다 섬 그림이 다르다. 파손된 건물은 지어진 레벨로 센다.

#### Scenario: Grow a stage
- **WHEN** 레벨 합이 5 에서 6 이 된다
- **THEN** 내 섬이 `마을` 그림으로 바뀐다
