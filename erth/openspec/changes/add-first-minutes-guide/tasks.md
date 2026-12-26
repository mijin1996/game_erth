## 1. 규칙 · 데이터 (테스트 먼저)
- [x] 1.1 `GuideService.GoalLine` — 모든 단계가 12자 안팎 한 줄, 개수 단계는 `n/4`
- [x] 1.2 `GuideService.RewardWord` — 모든 단계가 두 단어(`꽃밭 +1`)
- [x] 1.3 `GuideService.TargetOf` — 갈 곳이 있는 단계만 대상을 돌려줌
- [x] 1.4 `GuideService.ShouldHintMove` — 새 게임이고 `HelpSeen` 이 아닐 때만
- [x] 1.5 `intro` 대화가 세 줄 (게임 데이터 · 웹 DEFAULT_DATA 같은 줄 수)
## 2. 구현
- [x] 2.1 `erth-data.json` · 웹 `DEFAULT_DATA` 의 `intro` 를 세 줄로
- [x] 2.2 `PrologueScreen` 건너뛰기 (버튼 · Esc · Start)
- [x] 2.3 `FirstMinutesHud`: 움직이기 그림 · 화살표 · 보상 말 · 잠자기 키 그림
- [x] 2.4 `Game.Guide` 연결: 짧은 목표 · 점 · 보상
## 3. 확인
- [x] 3.1 EditMode 전체 통과 (임시 복사본, 784개)
- [ ] 3.2 ▶ Play: 새 게임 → 프롤로그(건너뛰기) → 움직이기 그림 → 화살표 → 보상 → 첫 밤 (좁은 창 · 세로 창 포함)
- [ ] 3.3 끝나면 `openspec/specs/` 에 합치고 변경 폴더 정리
