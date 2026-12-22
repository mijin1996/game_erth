## MODIFIED Requirements

### Requirement: Autosave and continue
게임은 건설 · 이야기 진행 · 잠자기 · 30초마다 자동 저장하고(SHALL), 타이틀의 "이어 하기"로 불러온다. 저장에는 일차 · 시각 · 위협도 · 파손 건물이 들어간다. 저장이 없으면 "이어 하기"는 누를 수 없다.

#### Scenario: Save written safely
- **WHEN** 저장 도중 앱이 꺼진다
- **THEN** 이전 저장 파일은 깨지지 않는다 (임시 파일에 쓰고 바꿔 끼움)

#### Scenario: Corrupt save
- **WHEN** 저장 파일이 손상되어 있다
- **THEN** 불러오기는 실패로 처리되고 새 게임은 정상 시작된다

#### Scenario: 침공 중 종료
- **WHEN** 침공 중에 게임을 끄고 이어 한다
- **THEN** 그 밤의 시작부터 1웨이브가 다시 나온다

#### Scenario: 예전 저장
- **WHEN** 일차 · 시각이 없는 저장을 불러온다
- **THEN** 1일차 아침 · 잔잔 · 파손 없음으로 이어진다
