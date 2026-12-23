## ADDED Requirements

### Requirement: Photo mode
일시정지에서 `사진 모드` 를 열면 HUD · 터치 버튼 · 머리 위 글자를 빼고 마을을 PNG 로 저장할 수 있어야 한다(SHALL). 키보드 · 패드 · 터치로 모두 고를 수 있고, Esc · 패드 B · `X` 로 닫으면 일시정지 창으로 돌아간다. 게임은 멈춰 있다.

#### Scenario: 마을 찍기
- **WHEN** 사진 모드에서 `찍기` 를 누른다
- **THEN** 화면 조작 없는 마을 그림이 도트가 뭉개지지 않은 PNG 로 저장되고 저장한 자리가 보인다

### Requirement: Village card
`마을 카드` 는 마을 사진과 `○○의 마을` · 며칠째 · 마을 레벨 · 건물 수 · 꾸미기 수 · 매력 · 되찾은 색을 한 장의 PNG 로 저장해야 한다(SHALL).

#### Scenario: 카드 저장
- **WHEN** 건물 3개를 지은 마을에서 `마을 카드` 를 누른다
- **THEN** 건물 수 3이 적힌 카드 그림이 저장된다

### Requirement: Save failure
저장에 실패해도 게임이 멈추지 않고 실패했다고 알려야 한다(SHALL).

#### Scenario: 저장할 수 없음
- **WHEN** 저장 폴더에 쓸 수 없다
- **THEN** `저장하지 못했어요` 가 보이고 사진 모드는 계속 쓸 수 있다
