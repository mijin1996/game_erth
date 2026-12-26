## 왜
직접 플레이에서 새 게임 첫 밤 균열 잿방울에 약 10초 만에 쓰러지고, 부활(체력 절반) 뒤 약 20초 만에 또 쓰러졌다. 초반 보호(동시 2마리 · 잿방울만 · 탄 0.8배)만으로는 부족하다.

## 무엇을
- 초반 보호 확장 (`EarlyProtectionService.IsActive` 기준, 모든 난이도): 잿방울 체력 ×0.7, 속도 ×0.7, 탄 속도 ×0.7, 받는 피해 ×0.5, 새로 나오는 간격 ×1.5
- 부활 체력을 절반 → 75%로, 부활 직후 무적 3초 (동료 부활 · 마을 일어나기 모두)
- 이야기 난이도 더 쉽게: 받는 피해 ×0.6→×0.5, 탄 속도 ×0.8→×0.7, 몬스터 체력 ×0.8→×0.6. 보통은 초반 보호만 받는다

## Impact
- 명세: combat (바꿈)
- 코드: Domain(`EarlyProtectionService` · `ReviveService` · `DifficultyService.Damage`), Presentation(적용만)
- 데이터: `erth-data.json` 이야기 배율 → 웹 `DEFAULT_DATA` 에도 같이 반영
