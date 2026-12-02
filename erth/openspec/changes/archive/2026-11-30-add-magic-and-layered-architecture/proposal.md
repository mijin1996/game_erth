## Why

출시 수준 점검 결과, 판타지 마법에 대한 기대(여러 속성·조합·화려한 연출)를 채우는 핵심 시스템이 없었고,
코드는 Core/Runtime 두 덩어리라 데이터 형식(JSON)이 게임 로직까지 새어 들어가 있었다.
또 PC(Steam)·모바일(Play) 출시를 위한 조작(마우스·터치)과 설정이 부족했다.

## What Changes

- **마법 시스템**: 이야기 진행으로 배우는 4속성(불꽃·바람·서리·번개), 마나, 속성 표식, 조합 6종, 마법 서재 건물, AI 하루의 조합 노리기, 마법 도감
- **조작**: PC 표준 배치(X 공격·Z 점프·C 구르기·V 마법·E 속성), 마우스 조준, 게임패드 재배치, 모바일 터치 조작
- **설정·편의**: 음악/효과음 볼륨, 흔들림 끄기, 전체 화면, 첫 실행 도움말, 되돌릴 수 없는 버튼 두 번 누르기
- **아키텍처 재구성(개념편 기준)**: Domain / Data / Presentation 어셈블리 분리, DTO·Mapper·Repository·Result 패턴
- **업적 연동 지점**: IAchievementGateway (기본·Steam 구현)
- **BREAKING**: `Erth.Core` → `Erth.Domain` + `Erth.Data`, `Erth.Runtime` → `Erth.Presentation`. 저장 파일 버전 2 (버전 1도 읽음)

## Impact

- Specs: magic-system(신규), input-controls, save-and-settings, village-building, platform-release
- Code: Unity 전체 스크립트, 웹 미리보기 index.html, 공유 JSON(`magic`, `library` 건물 추가, version 2)
