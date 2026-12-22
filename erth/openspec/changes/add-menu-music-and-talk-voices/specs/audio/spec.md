## ADDED Requirements

### Requirement: 메뉴 화면 배경음
타이틀 · 캐릭터 만들기 씬은 같은 잔잔한 곡 `music_menu`(기타풍, 플레이 곡과 다름), 프롤로그 씬은 `music_night`를 반복 재생한다. 재생기와 곡은 씬 오브젝트(`Music (SceneMusic)`)의 인스펙터에서 고친다. 볼륨은 0.35 × 설정의 음악 볼륨이다.

#### Scenario: 씬이 바뀔 때
- WHEN 타이틀에서 캐릭터 만들기로 넘어가면
- THEN 같은 곡이므로 끊지 않고 이어진다
- WHEN 프롤로그로 넘어가면
- THEN 곡이 `music_night`로 바뀐다
- WHEN 플레이 씬이 시작되면
- THEN 메뉴 배경음은 멈추고 플레이 배경음이 나온다

### Requirement: 대사 글자 소리
대사가 한 글자씩 나올 때 두 글자마다 말하는 사람의 소리를 낸다. 공백 · 문장부호는 소리를 내지 않는다. 높이는 ±4% 안에서 매번 조금씩 달리한다.

| 말하는 사람 | 소리 |
|---|---|
| 하루 · {me} · ??? | `talk_haru` (사각파 520Hz) |
| 할머니 | `talk_grandma` (삼각파 300Hz) |
| 보리 | `talk_bori` (사각파 760Hz, 짧게) |
| 모모 | `talk_fire` (높은 잡음) |
| 수호자 | `talk_boss` (톱니파 110Hz) |
| 이름 없는 설명글 | `talk_narr` (사인파 240Hz, 부드럽게) |

#### Scenario: 프롤로그에서도 난다
- WHEN 프롤로그 대사가 나오면
- THEN 씬의 `Sound (Sfx)`가 글자 소리를 낸다 (이 Sfx는 배경음을 틀지 않는다)
