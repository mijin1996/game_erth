# 인수인계 — erth

다른 AI · 사람이 이어서 작업할 때 가장 먼저 읽는 문서. 작업이 끝날 때마다 **2 · 3장만** 고친다.

## 1. 한눈에
- Unity 6 (6000.6) · URP 2D 협동 생활 액션 게임, PC(Steam) · 모바일(Play)
- 프로젝트 폴더: `game_erth/erth` (git 저장소 아님)
- 읽는 순서: 이 문서 → [rules.md](rules.md) → [todo.md](todo.md) → 필요하면 [product-spec.md](product-spec.md)

## 2. 지금 상태 (2026-12-02)
- 편집 화면에서 보고 고치는 구조 (맵 표식 · 나무/바위 · 게임/플레이어 자리 · 인스펙터 데이터 · 카메라 · 기기 · 조작 카드 · 이름 정리 · UI 테마 · 갈무리 글꼴) — `openspec/changes/add-editor-authoring/`
- 씬 3개로 분리: `Title` → `Character`(6단계 캐릭터 만들기) → `Play`(예전 Main) — `openspec/changes/add-scene-flow/`
- **두 변경 모두 Unity 컴파일 · 테스트 확인 전** (리눅스 셸에서 파일만 고침, Unity CLI 미실행). 씬 파일 `Title` · `Character` 는 Unity 가 다음에 열릴 때 `FlowScenesStep` 이 만든다
- OpenSpec 공식 검사 `validate --all --strict` 11/11 통과

## 3. 다음 할 일
1. Unity 에서 Console 오류 확인 → EditMode 테스트 전체 실행
2. 두 변경의 `tasks.md` 확인 항목 → `openspec archive add-editor-authoring` → `openspec archive add-scene-flow`
3. 플레이 씬 HUD · 메뉴 화면도 씬 오브젝트로, 할머니 · 보리 · 수호자 위치도 씬에서 배치
4. [todo.md](todo.md) 1장 플레이 시뮬레이션

## 4. 주의
- 작업 순서 · 지킬 것은 [rules.md](rules.md) 1 · 8장 (여기에 다시 적지 않는다)
