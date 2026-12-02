# 할 일 · 결정 — erth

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
| F-04 | 온라인 협동 방식 (지금은 `RemoteInput.Push` 자리만 있음) |

## 5. 결정 기록
- 하루 길이 20분 확정 (주민 · 가구 수는 플레이테스트로 조정)
- 데이터 수정은 Unity 안 데이터 편집기로
