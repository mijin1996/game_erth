## 1. 데이터
- [x] 1.1 공유 JSON에 `magic`(4속성·조합 6종) 추가, version 2
- [x] 1.2 `library`(마법 서재, effect=magic) 건물 추가
- [x] 1.3 웹 DEFAULT_DATA와 Unity Resources JSON 동기화

## 2. 테스트 먼저 (EditMode)
- [x] 2.1 GameConfigRepository: 로드·enum 변환·캐시·깨진 JSON·빠진 항목·파일 없음
- [x] 2.2 SaveRepository: 왕복·없음·손상 / SettingsRepository: 기본값·왕복
- [x] 2.3 Wallet·Village·Story·CombatRules·DayNight·Downed·Look 서비스 테스트 이전
- [x] 2.4 MagicService: 배우기·마나·시전 실패 사유·대기·속성 순환·조합·만료·모든 짝 조합 존재

## 3. Domain / Data
- [x] 3.1 Result·에러 enum·IsExternalInit
- [x] 3.2 Model record (GameConfig, Look, SaveState, GameSettings), 엔티티 PlacedBuilding
- [x] 3.3 Service: Wallet·Village(Result)·Story(Snapshot)·Magic·Combat·DayNight·Downed
- [x] 3.4 DTO·DataSource(Resources·Text·File·Memory)·Mapper·Repository·PlayerPrefs 설정·업적 게이트웨이

## 4. Presentation
- [x] 4.1 입력 합성(키보드·패드·마우스·터치), X 공격 배치, 대화 입력 새는 것 막기
- [x] 4.2 마법 투사체 계층·팩토리·조합 전략·장판, 적 표식·둔화·넉백
- [x] 4.3 HUD 마나·속성, 플레이어 손 구슬, 습득 연출·모모 대사
- [x] 4.4 설정·도감·첫 도움말·두 번 누르기, 터치 조작, 마법 서재 그림·빛
- [x] 4.5 Game 퍼사드 DI, GameBootstrap 조립, 업적 연결

## 5. 웹 미리보기
- [x] 5.1 마법 시스템·연출·사운드·HUD·온라인 동기화·AI
- [x] 5.2 설정(볼륨·흔들림)·도감·두 번 누르기·X/마우스/패드 배치
- [x] 5.3 회귀 테스트 run1~7 통과, 헤드리스 크롬 화면 확인

## 6. 검증
- [ ] 6.1 Unity 6에서 첫 컴파일·EditMode 테스트 실행 (이 환경엔 컴파일러 없음)
