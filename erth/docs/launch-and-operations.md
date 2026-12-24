# 출시 · 운영 — erth

출시 절차와 운영 기준 문서. 남은 작업 목록은 [todo.md](todo.md).

## 1. 빌드 설정
| | Steam (Windows · macOS) | Google Play (Android) |
|---|---|---|
| 화면 | 1920×1080, Fullscreen Window (설정에서 전환) | 가로 고정 (코드에서도 고정) |
| 빌드 | Standalone | IL2CPP · ARM64 · 대상 API는 Play 요구 버전 이상 · AAB |
| 업적 | `Steamworks.NET` 설치 → 정의 `STEAMWORKS_NET` → `Erth.Data.asmdef`에 참조 → `GameBootstrap`에서 `SteamAchievementRepository`로 교체 | Play 게임즈 게이트웨이 (예정) |
| 저장 | Steam 클라우드: `persistentDataPath/erth-save.json` (임시 파일에 쓴 뒤 `File.Replace`로 교체) | 앱이 뒤로 가면 자동 저장 (`OnApplicationPause`) |
| 글꼴 | 갈무리11(`Assets/Erth/Fonts`)이 `GameBootstrap > Korean Font`에 연결됨 — 크레딧에 "Galmuri © Lee Minseo, SIL OFL 1.1" 표시 | 같음 |

- 업적 id: `first_flower` · `meet_haru` · `first_magic` · `first_combo` · `all_combos` · `gate_open` · `book_one` (`AchievementIds`)

## 2. 출시 전 확인
1. EditMode 테스트 전체 통과 (Window → General → Test Runner)
2. ▶ Play(타이틀부터) — 캐릭터 만들기 · 프롤로그부터 이야기가 이어지는 데까지 직접 진행
3. 플레이 시뮬레이션(봇) 통과 — 구현 예정, [todo.md](todo.md) 1장
4. 저사양 PC · 중급 안드로이드에서 60fps
5. 스토어 자료: 아이콘 · 캡슐 이미지 · 스크린샷 5장 · 60초 트레일러 · 소개 문구(한 · 영 · 중)

## 3. 올리기
- Steam: Steamworks 파트너 사이트에서 빌드 업로드 · 스토어 페이지 · 업적 7개 등록 · Steam Deck 검증(1280×800, 패드 전용)
- Google Play: Play Console에서 AAB 업로드 · 데이터 보안 양식 · 콘텐츠 등급 설문
- 올리기 · 로그인 · 결제 설정은 사람이 직접 한다 (AI는 빌드 준비까지)

## 4. 운영 (예정)
| 항목 | 기준 |
|---|---|
| 로그인 | 구글 로그인만 |
| 서버 | 항상 Cloudflare (계정 · 회원 관리 · 신고 · 문의) |
| 신고 · 문의 | 게임 안 신고 창 → Cloudflare에 저장 → 관리자 페이지에서 확인 |
| 업데이트 | 이야기책 단위로 콘텐츠 추가, 능력치 판매 없음 |
| 플레이테스트 판정 | [business-plan.md](business-plan.md) 4장 기준표 |
