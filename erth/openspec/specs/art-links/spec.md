# art-links Specification

## Purpose
그림 · 소리 파일 이름과 게임 안 이름을 이어 주는 규칙 (2권 그림과 낚시 표식). 수치와 대사는 데이터(`erth-data.json`)로 정하고, 아래는 플레이어가 보고 느끼는 동작만 적는다.

## Requirements

### Requirement: Art with fallback
파도 · 번개 · 물 탄 · 알림 말풍선은 그림 파일이 있을 때만 그 그림을 쓰고, 없으면 지금 모양으로 그려야 한다(SHALL).

#### Scenario: 물 탄
- **WHEN** 적 데이터의 `bullet` 이 `water` 이다
- **THEN** 그 적의 탄은 `bullet_water_0 · 1` 그림을 번갈아 쓴다. 비어 있으면 기본 탄이다

#### Scenario: 새 소식 표식
- **WHEN** 주민에게 안 들은 소식이 있다
- **THEN** 머리 위에 '!' 알림 말풍선이 뜬다. 알림 그림이 없을 때만 일반 말풍선 그림으로 대신한다
