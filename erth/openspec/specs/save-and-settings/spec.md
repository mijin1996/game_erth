# save-and-settings Specification

## Purpose
진행(자원 · 건물 · 이야기 · 마법)은 이 기기에 자동 저장되어 이어 하기로 불러오고, 설정(볼륨 · 흔들림 · 전체 화면 · 조작 안내 본 여부)은 기기별로 기억한다.

## Requirements

### Requirement: Autosave and continue
게임은 건설·이야기 진행·30초마다 자동 저장하고(SHALL), 타이틀의 "이어 하기"로 불러온다. 저장이 없으면 "이어 하기"는 누를 수 없다.

#### Scenario: Save written safely
- **WHEN** 저장 도중 앱이 꺼진다
- **THEN** 이전 저장 파일은 깨지지 않는다 (임시 파일에 쓰고 바꿔 끼움)

#### Scenario: Corrupt save
- **WHEN** 저장 파일이 손상되어 있다
- **THEN** 불러오기는 실패로 처리되고 새 게임은 정상 시작된다

### Requirement: Settings
설정 화면에서 음악·효과음 볼륨(10% 단위), 화면 흔들림·번쩍임, 전체 화면(PC)을 바꿀 수 있고 다음 실행에도 유지되어야 한다(SHALL).

#### Scenario: 볼륨 기억
- **WHEN** 효과음을 40%로 바꾸고 게임을 껐다 켠다
- **THEN** 효과음은 40%로 유지된다

#### Scenario: 타이틀 음량 창도 같은 모양
- **WHEN** 타이틀 오른쪽 아래 음량 아이콘을 누른다
- **THEN** 플레이 설정 창과 같은 어두운 전체 배경에 제목 줄 · 음악/효과음 줄(◀ ▶ + 눈금 10칸 + 퍼센트)이 보이고, 맨 아래에 "처음부터 다시"가 있다

### Requirement: First-time help
처음 새 게임을 시작하면 인트로가 끝난 뒤 조작 안내를 한 번 보여 줘야 한다(SHALL).

#### Scenario: 처음 한 번만
- **WHEN** 처음 새 게임을 시작해 인트로 대화가 끝난다
- **THEN** 조작 안내가 한 번 나오고, 다음 새 게임부터는 자동으로 나오지 않는다

### Requirement: Destructive actions confirm
"처음부터" · "타이틀로" 같은 되돌릴 수 없는 버튼은 한 번 더 눌러야 실행되어야 한다(SHALL).

#### Scenario: 두 번 눌러야 실행
- **WHEN** 일시정지에서 "처음부터"를 한 번 누른다
- **THEN** "정말요?"로 바뀌고 3초 안에 한 번 더 눌러야 실행된다

