# add-forge-window

무기 강화(+10)는 규칙이 있지만 전용 창이 없어 대장간 앞 키 안내와 알림 두 줄로만 진행돼 눈에 안 띈다. 대장간 앞에서 상호작용하면 열리는 `대장간` 창을 만든다.

## 바뀌는 것
- 대장간 앞에서 공격 키(클릭)를 누르면 창이 열린다. 예전의 "한 번 더 누르면 주문" 알림 두 단계는 창의 `주문` 버튼 하나로 바뀐다
- 창에는 들고 있는 무기의 단계 `+N → +N+1`, 공격력 보너스 변화, 드는 값(골드 · 돌 · 야간 재료)과 가진 양이 보이고 모자란 값만 빨갛게 보인다
- 주문 중이면 어떤 무기가 몇 단계로 강화 중인지, 최대 단계면 그 사정을 보이고 `주문`은 꺼진다

## 바뀌지 않는 것
- 강화 비용 · 효과 · 한 번에 한 건 · 다음 날 아침 완성 (`ForgeService` 그대로)

## 영향
- 명세: forge-window(새)
- 코드: `Presentation/UI` (`ForgeSheet` 내용 만들기 · `ForgeScreen` 창), `Game.Forge.cs`(창 열기 · 주문), `Game.cs` 한 줄, 편집기 `MissingPanelsMenu` · `SpreadWindowsMenu`
- 씬: `Forge (ForgeScreen)` 아래 `ForgeCanvas`/`Forge Panel` — 메뉴 `erth → 빠진 창 씬에 만들기 (플레이 씬)`
- 저장 · 데이터 모양 변화 없음
