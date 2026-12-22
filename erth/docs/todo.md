# 할 일 · 결정 · 인수인계 — erth

수정 요청 · 결정 요청을 모으는 단 하나의 문서. 끝난 항목은 지운다.

## 1. 플레이 시뮬레이션 (봇이 대신 플레이)
- [ ] 봇 조향 규칙 `BotSteering` (순수 함수 + 테스트)
- [ ] `PlaythroughBot` — 대화 한 번 누름 = 한 줄만 넘김
- [ ] 프롤로그 시나리오 · 결과 보고서(콘솔 오류 수 · 첫 메시지) · 메뉴 실행기 — 목표에 못 가면 제한 시간 후 실패 보고
- [ ] PlayMode 시뮬레이션 테스트

## 2. 구조 정비 (동작은 그대로)
| 단계 | 변경 이름 | 내용 |
|---|---|---|
| 1 | `refactor-ids-and-rules` | 문자열 id를 상수로, 규칙을 MonoBehaviour에서 Service로, 숫자에 이름, `IsPageMet`이 값 바꾸는 문제 |
| 2 | `add-behavior-strategies` | 연출 · 건물 · 무기 · 적의 `switch`를 전략 패턴으로 |
| 3 | `remove-game-singleton` | `Game.I` · 정적 목록 7개 제거, 매 프레임 `Magic.Learned()` 대신 이벤트 |
| 안내 | `title-card-guides` | 안내를 제목 카드 + 대사 3줄 방식으로 |

- 지킬 것: [rules.md](rules.md) 8장

## 3. 출시 작업
- 목록과 진행: `openspec/changes/prepare-store-release/tasks.md` · 절차: [launch-and-operations.md](launch-and-operations.md)

## 4. 결정 필요
| id | 내용 |
|---|---|
| F-01 | 판매 가격 |
| F-02 | 게임 이름 확정 ("erth"는 가제) |
| F-03 | 하루가 재의 왕국 아이였다는 반전 — 플레이테스트 반응 보고 결정 |
| F-05 | 밤 침공 도입 확정 — 기존 원칙 "반복 노동 금지 · 정답 루트 없음"과 부딪히지 않게 하는 검증 ([product-spec.md](product-spec.md) 3.3) |
| F-08 | 계절 28일 · 하루 20분 배분(4 · 7 · 1 · 8)과 4장 이후 수치를 플레이테스트로 조정 |

## 5. 결정 기록
- 하루 길이 20분 확정 (주민 · 가구 수는 플레이테스트로 조정)
- 시간은 계속 흐르고 메뉴 · 원정 중에는 정지, 못 끝낸 일은 내일로 넘김 (2026-12-13)
- 침공 강도는 위협도로만 (2026-12-13). **위협도는 플레이어가 고르지 않고 끝낸 이야기 페이지 수로 정해짐** (2026-12-22, 이전 "내릴 수 있음" 대체)
- 출석 · 연속 접속 보상은 하지 않는다. "또 켜는 이유"는 오늘의 의뢰 · 이웃 소식 · 생일 · 계절 행사 기념품 (2026-12-22)
- 데이터 수정은 Unity 안 데이터 편집기로
- 플레이 방식: 혼자 · 키보드 2인 · 온라인 친구 초대(방 코드). 만드는 순서 ① 마을 구경 → ② 전체 지도 → ③ 실시간 협동 ([product-spec.md](product-spec.md) 15장, 2026-12-15)


# 인수인계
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
