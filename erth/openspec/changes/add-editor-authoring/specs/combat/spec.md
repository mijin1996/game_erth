## MODIFIED Requirements

### Requirement: Hit feel
공격이 맞으면 히트스톱 · 흔들림 · 피해 숫자 · 넉백이 나와야 한다(SHALL). 설정에서 흔들림 · 번쩍임을 끌 수 있고, 개발자는 카메라 인스펙터에서 흔들림 세기 · 폭과 히트스톱 길이를 배율(0 = 끔)로 조절할 수 있어야 한다(SHALL).

#### Scenario: 공격이 괴물에 맞음
- **WHEN** 검으로 잿방울을 친다
- **THEN** 아주 잠깐 화면이 멈추고(히트스톱) 흔들리며, 피해 숫자가 뜨고 괴물이 밀려난다

#### Scenario: 흔들림 끄기
- **WHEN** 설정에서 화면 흔들림 · 번쩍임을 끈다
- **THEN** 공격이 맞아도 화면이 흔들리거나 번쩍이지 않는다

#### Scenario: Stronger hit stop
- **WHEN** Main Camera 의 Camera Rig 에서 히트스톱 배율을 2 로 올리고 ▶ 한다
- **THEN** 맞는 순간 멈춤이 기본의 두 배 길이가 된다
