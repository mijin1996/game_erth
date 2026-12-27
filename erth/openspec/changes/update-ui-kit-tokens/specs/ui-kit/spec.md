## ADDED Requirements
### Requirement: 글자 크기는 네 단계
화면 글자는 제목 14 · 이름 12 · 본문 10 · 작은 줄 9 중에서 고른다. 9보다 작은 글자는 쓰지 않는다.

#### Scenario: 카드 글자
- Given 도감 카드를 그린다
- Then 이름은 12, 한 줄 설명은 9를 쓴다

### Requirement: 카드 바탕색은 한 곳
카드 · 칸의 바탕색(얻은 칸 · 못 얻은 칸)과 눈금 막대의 찬 · 빈 색은 `UiCard` 한 곳에서 가져온다.

#### Scenario: 눈금 막대
- Given 값이 0~1 밖이다
- Then 눈금 칸 수는 0 이상 전체 칸 수 이하로 붙는다
