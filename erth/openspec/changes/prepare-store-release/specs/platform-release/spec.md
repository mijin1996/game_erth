## MODIFIED Requirements

### Requirement: Store-ready content
출시 빌드는 데이터 편집기·디버그 UI가 보이지 않아야 하고, 크레딧·개인정보처리방침 링크·연령 등급 표시를 갖춰야 한다(SHALL).

#### Scenario: Title credits
- **WHEN** 타이틀에서 "만든 사람"을 누른다
- **THEN** 크레딧과 개인정보처리방침 링크가 보인다

#### Scenario: 출시 빌드
- **WHEN** 출시용 빌드를 실행한다
- **THEN** 데이터 편집기 · 디버그 화면은 보이지 않고, 타이틀에서 크레딧 · 개인정보처리방침에 갈 수 있다
