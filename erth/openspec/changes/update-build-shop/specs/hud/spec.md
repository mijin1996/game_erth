## REMOVED Requirements
### Requirement: 건설 막대는 칸만 보이고 설명은 작은 창으로 본다
**Reason**: 건물 고르기는 건설 상점 창(village-building)이 넘겨받는다. 한 줄 14칸 막대는 더 보이지 않는다.

## MODIFIED Requirements
### Requirement: 건설 중 지을 자리는 막대에 가려지지 않는다
배치 모드 중에는 화면 아래를 덮는 막대나 창이 없다(SHALL). 카메라는 지을 자리를 화면 가운데에 두고, 이동 화살표 네 개는 위쪽 안내 밖 보이는 영역 안에 놓인다.

#### Scenario: 배치 모드
- **WHEN** 건설 상점에서 `짓기`로 배치 모드에 들어가면
- **THEN** 미리보기 건물과 화살표 네 개가 가려지지 않고 보인다

## ADDED Requirements
### Requirement: 화면의 건설 버튼
상시 화면의 설정 · 기록 버튼 줄에 둥근 나무 `건설` 버튼(집 그림)이 있어 누르면 건설 상점을 연다(SHALL). 터치 화면의 기존 건설 버튼도 같다.

#### Scenario: 누르기
- **WHEN** 마을 안에서 건설 버튼을 누르면
- **THEN** 건설 상점이 열린다
