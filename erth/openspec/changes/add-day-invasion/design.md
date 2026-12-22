## 결정
- `DayClockService`(Domain, 순수): 흐른 실제 시간 → 일차 · 구간 · 게임 시각. `DayNightService.Evaluate(hour)`의 밝기 곡선은 그대로 쓰고 시각만 새 시계에서 받는다
- `InvasionService`(Domain, 순수): 상태 `대기 → 웨이브 → 간격 → 성공 | 실패`. 몬스터 생성은 `EnemySpawner`가 상태를 보고 한다
- 파손은 건물 상태값 하나(`isDamaged`). 효과 계산 한 곳에서만 반영한다
- 저장은 v2에 필드만 더한다. 없으면 1일차 아침 · 잔잔 · 파손 없음
