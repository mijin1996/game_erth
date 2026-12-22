## Why

낮밤이 현실 시계(`DateTime.Now`)를 따라가서, 플레이 시간대에 따라 한쪽만 보게 되고 "하루"라는 단위가 없다. 밤에 할 일도 따로 없다. 게임 안의 하루(20분)와 밤 침공을 만들어 하루 사이클(아침 → 낮 → 노을 → 밤 → 잠자기 정산)을 완성한다 ([product-spec.md](../../../docs/product-spec.md) 3장).

## What Changes

- 게임 시계: 하루 = 아침 · 낮 · 노을 · 밤. 메뉴가 열리면 멈춘다. 상단 시계 버튼(빨리 보기)과 현실 시계는 없앤다
- 잠자기: 모닥불에서 다음 날 아침으로. 정산 화면
- 밤 침공: 웨이브, 성공 · 실패, 건물 파손 · 수리
- 위협도: 모닥불(불꽃 제단)에서 잔잔 · 보통 · 거셈 선택
- **BREAKING** 둘 다 쓰러져도 게임오버가 없다
- 저장: 일차 · 시각 · 위협도 · 파손 상태 추가 (기존 저장 호환)

## 범위 밖 (다음 변경)

계절 몬스터(포자 방울 등) · 야간 레어 재료 · 농사 · 음식 버프 · 틈새 동굴. 이번 침공은 잿방울 · 불잿방울로 만들고 보상은 골드만 준다.

## Impact

- Specs: day-cycle(새 기능), night-invasion(새 기능), combat(쓰러짐), save-and-settings(자동 저장)
- Code: Domain(`DayNightService` · `StoryService` · `GameConfig`), Data(Dto · Mapper · 저장), Presentation(`DayNight` · `Game` · `Hud` · `Overlays` · `EnemySpawner` · `Enemy` · `BuildingRuntime`)
- Data: `erth-data.json` · 웹 `DEFAULT_DATA`에 하루 길이 · 웨이브 · 보상 · 수리비 추가, `wipeGoldKeep` 은 Unity 에서 쓰지 않음(웹 미리보기가 써서 남김), 숲의 이야기 3페이지 목표 글에서 "시계 버튼" 삭제
