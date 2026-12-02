## Why

게임 내용(1권·마법·협동)은 갖췄지만, Steam·Google Play에 올리려면 플랫폼 연동·스토어 자료·법적 고지·성능 확인이 남아 있다.

## What Changes

- Steamworks.NET 연동(업적·클라우드 저장), Steam Deck 확인
- Google Play 게임즈 업적, Android 빌드 설정(가로 고정·대상 SDK·앱 번들), 백그라운드 자동 저장
- 크레딧·개인정보처리방침·연령 등급, 출시 빌드에서 편집기·디버그 숨기기
- 스토어 자료: 아이콘, 스크린샷, 60초 트레일러(후반 스포일러 없이), 소개 문구
- 비즈니스 모델 문서에 맞춘 가격·DLC(2권~) 구조

## Impact

- Specs: platform-release, save-and-settings
- Code: Data(게이트웨이 구현), Presentation(타이틀 크레딧·일시정지 저장), ProjectSettings
