# platform-release Specification

## Purpose
Steam(PC · Steam Deck)과 Google Play(Android)에 출시할 수 있는 빌드 조건, 업적 같은 플랫폼 연동 지점, 스토어에 필요한 표시(크레딧 · 개인정보처리방침 · 연령 등급)를 정한다.

## Requirements

### Requirement: Achievements through a gateway
게임은 업적을 `IAchievementRepository`로만 알려야 한다(SHALL). 기본은 기기 저장, Steam 빌드는 Steamworks.NET 구현, Play 빌드는 Play 게임즈 구현으로 조립 지점에서 바꿔 끼운다.

#### Scenario: Achievement ids
- **WHEN** 첫 꽃 · 하루 만남 · 첫 마법 · 첫 조합 · 모든 조합 · 바위문 · 1권 완성을 달성한다
- **THEN** 각각 같은 id(first_flower 등)로 플랫폼에 알린다

### Requirement: Steam build
Windows/macOS 빌드는 1920×1080 기준 창/전체 화면 전환, 게임패드, 키보드·마우스 전부로 끝까지 플레이할 수 있어야 한다(SHALL). Steam Deck(1280×800)에서도 글자가 읽혀야 한다.

#### Scenario: Steam Deck
- **WHEN** Steam Deck(1280×800)에서 게임패드만으로 플레이한다
- **THEN** 메뉴부터 1권 완성까지 키보드 없이 진행되고 글자가 읽힌다

### Requirement: Google Play build
Android 빌드는 가로 고정, 터치 조작, 앱이 백그라운드로 가면 자동 저장, 화면 꺼짐 방지, Android 대상 SDK는 Play 요구 버전 이상이어야 한다(SHALL). 한글 글꼴을 프로젝트에 포함해야 한다(OS 글꼴에 기대지 않음).

#### Scenario: 백그라운드 자동 저장
- **WHEN** 플레이 중 홈 버튼으로 앱을 내린다
- **THEN** 그 순간까지 진행이 저장되고 다시 열면 이어 하기로 불러올 수 있다

### Requirement: Store-ready content
출시 빌드는 데이터 편집기·디버그 UI가 보이지 않아야 하고, 크레딧·개인정보처리방침 링크·연령 등급 표시를 갖춰야 한다(SHALL).

#### Scenario: 출시 빌드
- **WHEN** 출시용 빌드를 실행한다
- **THEN** 데이터 편집기 · 디버그 화면은 보이지 않고, 타이틀에서 크레딧 · 개인정보처리방침에 갈 수 있다

