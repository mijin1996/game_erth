## ADDED Requirements

### Requirement: Art with fallback
파도 · 번개 · 물 탄 · 알림 말풍선은 그림 파일이 있을 때만 그 그림을 쓰고, 없으면 지금 모양으로 그려야 한다(SHALL).

#### Scenario: 물 탄
- **WHEN** 적 데이터의 `bullet` 이 `water` 이다
- **THEN** 그 적의 탄은 `bullet_water_0 · 1` 그림을 번갈아 쓴다. 비어 있으면 기본 탄이다

#### Scenario: 새 소식 표식
- **WHEN** 주민에게 안 들은 소식이 있다
- **THEN** 머리 위에 '!' 알림 말풍선이 뜨고, 없을 때는 일반 말풍선이다
