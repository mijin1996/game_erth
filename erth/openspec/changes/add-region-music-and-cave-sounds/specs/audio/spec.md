## ADDED Requirements

### Requirement: 지역 배경음
지금 있는 지역에 따라 배경음이 다르다. 우선순위: 틈새 동굴 방(보스 방도 동굴 곡) → 보스전 · 침공(`music_boss`) → 지역 곡 → 밤(`music_night`) → 낮(`music_field`). 섬은 지역 곡이 없어 밤 · 낮 곡을 쓴다. 곡이 바뀔 때는 기존처럼 0.6초에 걸쳐 줄였다가 바꿔 다시 키운다.

| 지역 | 곡 | 분위기 |
|---|---|---|
| 섬 | `music_field` · `music_night` | (기존) |
| 바다 `sea` | `music_sea` | 느리고 잔잔한 하프 · 파도 |
| 시장 `market` | `music_market` | 경쾌한 뿅뿅 · 통통 |
| 축제 `festival` | `music_festival` | 밝고 들뜬 |
| 재의 왕국 `ash` | `music_ash` | 낮고 쓸쓸한 |
| 틈새 동굴 `cave_*` | `music_cave` | 낮은 울림 · 물방울, 긴장 약하게 |

지역 곡은 22050Hz 모노 16비트, 24~40초, 평균 음량이 `music_field`와 ±3dB 안, 피크 −3dBFS 이하, 처음과 끝이 0 근처로 이어진다.

#### Scenario: 지역이 바뀔 때
- WHEN 나루터로 바다에 도착하면
- THEN 지금 곡이 줄어들고 `music_sea`로 바뀌어 다시 커진다
- WHEN 동굴의 보스 방에 들어서면
- THEN 보스 곡이 아니라 `music_cave`가 이어진다 (보스 입장 소리 `cave_boss`만 난다)
- WHEN 바다에서 보스전이 시작되면
- THEN 보스 곡이 나온다

### Requirement: 틈새 동굴 효과음
`cave_door`(문 열림) · `cave_spike`(가시가 솟는 순간) · `cave_chest`(보물 상자) · `cave_spring`(샘 첫 칸 회복) · `cave_boss`(보스 방 입장). 바다 보스의 탄막 발사는 `cannon`(−3dB)을 낸다.
