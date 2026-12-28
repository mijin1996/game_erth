## 1. 내용 (테스트 먼저)
- [ ] 1.1 `ForgeSheet`: 단계 · 공격력 · 값 줄(부족 표시) · 상태 · 주문 가능 여부

## 2. 창
- [ ] 2.1 `ForgeScreen` (씬 조각 · 열기 · 닫기 · 주문 버튼), `SceneNames.Forge`, `Game` 연결
- [ ] 2.2 `Game.Forge`: 공격 키로 창 열기, 주문 한 단계(알림 두 단계 제거)
- [ ] 2.3 `MissingPanelsMenu` · `SpreadWindowsMenu` 에 포함

## 3. 확인
- [ ] 3.1 테스트 전체 통과
- [ ] 3.2 ▶ Play 확인 (대장간 앞 → 창 → 주문 → 잠 → 완성, 값 모자람, 최대 단계)

## 남은 일
- 사용자 Play 확인 대기. 확인 뒤 `forge-window` 를 `openspec/specs/` 에 합치고 이 폴더를 `archive` 한다
