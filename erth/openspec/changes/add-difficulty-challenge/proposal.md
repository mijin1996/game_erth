## 왜
보통보다 센 도전이 없어 숙련자는 금방 심심해지고, 반대로 처음 30분은 쓰러지기 쉽다 (`update-difficulty` 3차).

## 무엇을
- 난이도 `도전` (이야기 · 보통 · 도전). 받는 피해 ×1.5(누적) · 탄 속도 ×1.2 · 몬스터 체력 ×1.5(수호자 제외), 쓰러지면 골드 손실 ×1.5. 대신 XP ×1.25 — 어려운 길을 고르면 더 빨리 큰다
- 초반 보호(모든 난이도): 숲의 이야기 1페이지를 끝낼 때까지 잿방울만 나오고, 동시에 2마리까지, 탄 속도 ×0.8
- 마을 모닥불 옆에 2초 서면 체력 1 회복 (다쳤을 때만)
- 레벨별 최대 체력은 `add-talents` (성장)

## 위협도와 다른 점
위협도는 몬스터 수, 난이도는 내가 받는 피해 · 탄 속도 · 몬스터 체력이다 (`update-difficulty` 참조).

## Impact
- 명세: combat (바꿈)
- 코드: Domain(`DifficultyId.Challenge`, `DifficultySpec.XpScale`, `DifficultyService.Next`, `EarlyProtectionService`, `CampfireService`), Presentation(스포너 · 탄 · 모닥불 회복)
- 저장: 난이도 숫자 2 = 도전 (칸 자체는 그대로, 모르는 값은 보통)
- 데이터: `erth-data.json` `difficulties` 에 항목 + `xpScale` 칸 → 웹 `DEFAULT_DATA` 반영
