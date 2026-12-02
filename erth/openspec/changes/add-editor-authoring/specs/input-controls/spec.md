## ADDED Requirements

### Requirement: Device modes
게임은 PC · 휴대폰 · 태블릿을 구분해야 한다(SHALL). 자동이면 실행 기기로 정하고(모바일 + 화면비 1.6 미만 = 태블릿), 에디터에서는 기기를 골라 미리 볼 수 있어야 한다. 터치 기기는 터치 조작을 보이고 UI를 손가락 크기로 키우며, 태블릿(4:3)은 가로에, 휴대폰은 세로에 맞춰 UI가 화면 밖으로 잘리지 않아야 한다(SHALL).

#### Scenario: Tablet preview in the editor
- **WHEN** `게임 시작 (GameBootstrap)` 의 기기를 태블릿으로, Game 창을 4:3 으로 두고 ▶ 한다
- **THEN** 터치 버튼이 보이고 HUD · 메뉴가 화면 안에 다 들어온다

#### Scenario: PC by default
- **WHEN** 기기가 자동인 채로 Windows 에서 실행한다
- **THEN** 터치 버튼은 보이지 않고 UI는 기본 크기다
