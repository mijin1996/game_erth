## ADDED Requirements

### Requirement: 주민 전용 선물 가구
`furniture` 에 `giftOf`(주민 id)가 있는 가구는 만들 수 없고(SHALL NOT) 호감 80 보상으로만 내 가구에 들어온다. 놓기 · 옮기기 · 치우기는 다른 가구와 같다. 고르기 창은 `기본` · `선물` 두 쪽이고, 선물 쪽은 가진 것만 보인다.

#### Scenario: 만들 수 없음
- **WHEN** 내 가구에 없는 선물 가구를 놓으려 한다
- **THEN** 놓이지 않고 재료도 들지 않는다
