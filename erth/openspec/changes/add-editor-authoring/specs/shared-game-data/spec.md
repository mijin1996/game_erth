## ADDED Requirements

### Requirement: Map layout fields stay shared with the web preview
맵 배치(`world.fire` · `ruin` · `cave` · `rifts` · `village` · `gateX` · `bossX`)는 Unity 에서 표식으로 고쳐도 같은 `erth-data.json` 형식으로 저장되어 웹 미리보기가 그대로 읽을 수 있어야 한다(SHALL).

#### Scenario: Export to the web
- **WHEN** Unity 에서 균열 표식을 옮겨 저장한 `erth-data.json` 을 웹 미리보기 데이터 편집기에서 불러온다
- **THEN** 웹에서도 균열이 옮긴 자리에 보인다
