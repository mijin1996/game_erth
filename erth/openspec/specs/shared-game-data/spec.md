# shared-game-data Specification

## Purpose
게임의 모든 수치·대사·건물·적·마법을 한 JSON 파일로 관리해, 웹 미리보기 에디터에서 고친 값이 Unity 게임에 그대로 반영되게 한다.

## Requirements

### Requirement: One data file for web and Unity
게임은 `Resources/erth-data.json` 한 파일에서 세계·플레이어·규칙·무기·적·건물·이야기·외형·낮밤·마법 설정을 읽어야 한다(SHALL).

#### Scenario: Designer edits on the web and exports
- **WHEN** 디자이너가 웹 미리보기 데이터 편집기에서 값을 바꾸고 JSON 내보내기를 한다
- **AND** 그 파일로 Unity 프로젝트의 `erth-data.json`을 덮어쓴다
- **THEN** Unity에서 Play를 누르면 바뀐 값으로 게임이 동작한다

### Requirement: Broken data is reported, not crashed
데이터 파일이 없거나 형식이 틀리거나 필수 항목이 빠지면, 게임은 멈추지 않고 화면에 이유를 보여 줘야 한다(SHALL).

#### Scenario: Missing section
- **WHEN** JSON에 `magic` 항목이 없다
- **THEN** 화면에 "'magic' 항목이 없거나 비어 있어요"가 보이고 게임은 시작하지 않는다

#### Scenario: Unknown text values
- **WHEN** 건물 효과가 데이터에 모르는 값(예: "teleport")으로 적혀 있다
- **THEN** 그 건물은 효과 없음으로 읽히고 나머지 게임은 정상 동작한다

### Requirement: Older saved editor data keeps working
웹 편집기에 저장된 옛 데이터에 새 항목이 없으면 기본값으로 채워야 한다(SHALL).

#### Scenario: Data saved before magic existed
- **WHEN** 마법 항목이 없는 예전 편집 데이터로 웹 미리보기를 연다
- **THEN** 마법은 기본 설정으로 채워져 동작한다
