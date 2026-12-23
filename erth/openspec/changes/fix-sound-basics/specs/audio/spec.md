## ADDED Requirements

### Requirement: 효과음 설정은 모든 씬에 적용
효과음을 내는 모든 씬(프롤로그 포함)은 시작할 때부터 저장된 음악 · 효과음 크기를 따라야 한다(SHALL).

#### Scenario: 프롤로그에서 효과음 0%
- **WHEN** 효과음을 0%로 두고 프롤로그를 본다
- **THEN** 글자 소리와 누름 소리가 나지 않는다

### Requirement: 메뉴 창 누름 소리
일시정지 · 설정 · 도감 · 잠자기 · 하루 정산 · 1권 완성 · 첫 목표 창의 버튼은 누르면 소리가 나야 한다(SHALL).

#### Scenario: 씬에 놓인 버튼
- **WHEN** 일시정지 창의 버튼을 누른다
- **THEN** 누름 소리가 난다

### Requirement: 음량 균형
대사 글자 소리와 발소리는 배경음 위로 들려야 하고(SHALL), 폭발 · 망치 · 벼락은 다른 효과음보다 지나치게 크지 않아야 한다(SHALL). 가장 큰 50ms 구간의 RMS 가 글자 소리 -30~-22 dBFS, 발소리 -31~-24 dBFS, 폭발(`boom` · `fireboom`) · 망치(`smash`) · 벼락(`thunder`) -13 dBFS 이하여야 한다.

#### Scenario: 메뉴 곡이 나오는 중의 대사
- **WHEN** 기본 설정으로 대사가 나온다
- **THEN** 글자 소리가 들린다

### Requirement: 침공 알림음
침공 예고 · 승리 · 실패는 각각 전용 소리(`invasionWarn` · `invasionWon` · `invasionLost`)를 내야 한다(SHALL).

#### Scenario: 노을
- **WHEN** 침공이 있는 날 노을이 된다
- **THEN** 안내와 함께 예고음이 난다

#### Scenario: 침공이 끝남
- **WHEN** 침공을 막거나 막지 못한다
- **THEN** 승리음 또는 실패음이 난다

### Requirement: 플레이 배경음 바꿔 틀기
플레이 배경음은 보스전 · 침공 중이면 `music_boss`, 그 밖의 밤이면 `music_night`, 나머지는 `music_field` 여야 한다(SHALL). 곡이 바뀔 때는 0.6초 동안 줄였다가 0.6초 동안 키운다. 밤 곡의 크기는 필드 곡과 3 dB 안이어야 한다.

#### Scenario: 밤이 됨
- **WHEN** 침공 없이 밤이 된다
- **THEN** 필드 곡이 서서히 줄고 밤 곡이 서서히 커진다

#### Scenario: 침공
- **WHEN** 침공이나 연습 침공이 시작된다
- **THEN** 보스 곡이 나온다

#### Scenario: 연습 침공을 막음
- **WHEN** 연습 침공을 막는다
- **THEN** 침공 승리 팡파르가 아니라 가벼운 보상 소리(`reward`)가 난다

### Requirement: 생활 소리
아래 동작은 각각 자기 소리를 내야 한다(SHALL). `coin` 은 돈이 오갈 때만 쓴다.

| 동작 | 소리 |
|---|---|
| 심기 · 물 주기 · 거두기 | `plant` · `water` · `harvest` |
| 낚시 던지기 · 성공 · 놓침(너무 일찍 포함) | `fishCast` · `fishCatch` · `fishMiss` |
| 요리 완성 · 먹기 | `cook` · `eat` |
| 잠자기 · 아침(침공 결과가 없는 날) | `sleep` · `morning` |
| 건물 파손 · 수리 · 강화 · 옮기기 | `damage` · `repair` · `upgrade` · `place` |
| 사진 · 마을 카드 찍기 | `shutter` |
| 목표 · 의뢰 · 보물 · 부탁 보상 | `reward` |

#### Scenario: 밭 일
- **WHEN** 밭에 심고 물을 주고 거둔다
- **THEN** 세 번 모두 다른 소리가 난다
