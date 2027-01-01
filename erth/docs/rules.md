# 개발 규칙 — erth

> 프로젝트 공통 개발 규칙입니다. 프로젝트별 기준은 각 절의 **이 프로젝트** 항목을 따릅니다.

## 1. 작업 순서
1. **생각 정리** — 무엇을 왜 바꾸는지 정한다. 애매하면 짐작하지 말고 먼저 묻는다.
2. **명세 먼저** — 사용자가 보는 동작이 바뀌면 코드보다 명세를 먼저 쓴다.
3. **테스트 먼저** — 실패하는 테스트 → 최소한의 코드로 통과 → 정리 (RED → GREEN → REFACTOR).
4. **확인 후 완료** — 테스트 전체 통과 + 화면을 직접 열어 확인한 뒤에 "끝났다"고 한다.
5. **마무리** — 바뀐 규칙은 명세에, 바뀐 구조는 `README.md`에 같은 작업 안에서 반영한다.
- 같은 일을 하는 파일을 새로 만들지 않고 원래 파일을 고친다 (`-v2`, `(2)` 금지).

**이 프로젝트**
- 문서는 `README.md` + `docs/` 5개 + 명세만 둔다. 새 `.md`를 늘리지 않는다
- **같은 내용은 한 곳에만** — 아래 원본 문서에 적고, 다른 문서는 링크로 가리킨다

| 내용 | 원본 |
|---|---|
| 기능이 어떻게 동작하나 (조작 · 전투 · 마법 · 마을 · 이야기 · 저장 · 편집기) | `openspec/specs/` |
| 코드 규칙 · 계층 · 무엇을 어디서 고치나 | `docs/rules.md` (이 문서) |
| 열기 · 씬 구성 | `README.md` |
| 이야기 · 핵심 순환 · 기능 목록 | `docs/product-spec.md` |
| 사업 · 가격 · 출시 단계 · 법무 | `docs/business-plan.md` |
| 빌드 설정 · 출시 절차 · 운영 기준 | `docs/launch-and-operations.md` |
| 할 일 · 결정 · 지금 상태 | `docs/todo.md` |
- 모든 문서는 현재 기준만 간략한 문서체로. 작업이 끝나면 `todo.md` 인수인계의 2 · 3장을 고친다
- 명세: OpenSpec — `openspec/changes/<add-|fix-|update-|remove-이름>/`에 `proposal.md` · `tasks.md` · `specs/<기능>/spec.md`, 끝나면 `openspec/specs/`에 합치고 변경 폴더 정리
- 동작이 그대로인 작업(정리 · 문서 · 테스트)은 명세 없이 바로 진행

## 2. 코드 규칙
**공통**
- **KISS · YAGNI · DRY · PIE** — 단순하게, 지금 필요한 것만, 같은 코드는 한 번만, 이름만 보고 뜻이 보이게
- **SOLID** — 한 파일·클래스는 한 가지 일, 새 기능은 기존 코드를 고치지 않고 추가, 구체 클래스보다 약속(인터페이스)에 기대기, 순환 의존 금지
- **의존성 주입** — 필요한 부품은 안에서 `new` 하지 않고 밖에서 넣어 준다. 조립은 정해진 한 곳에서만
- **캡슐화** — 바깥에서 바꾸면 안 되는 값은 숨기고, 의미 있는 메서드로만 바꾼다 (그 안에서 값 검사)
- **이름** — 함수·변수 `camelCase`(함수는 동사), 클래스·모듈 `PascalCase`, 상수 `UPPER_SNAKE_CASE`, bool은 `isX` · `hasX` · `canX`, 숫자는 이름 붙인 상수로
- **모양** — 여는 중괄호 `{`는 같은 줄 끝 (K&R), `if`/`for`는 한 줄이어도 중괄호, 함수 하나는 화면 한 장 안
- **주석** — 짧은 한국어로 "왜"를 적는다. 코드가 말해 주는 것은 쓰지 않는다
- **실패 처리** — 예상 가능한 실패(입력 오류, 저장 실패, 네트워크)는 값(Result 등)으로 돌려주고, 예외는 진짜 사고에만. 실패해도 화면은 멈추지 않게

**이 프로젝트**
| 항목 | 규칙 |
|---|---|
| 언어 | C# 9 — Unity 규칙에 따라 메서드 · 속성은 `PascalCase`, 비공개 필드는 `camelCase` |
| 이름 | 게임 이름은 소문자 **erth** — 화면 글자 · 메뉴 · 창 제목 · 빌드 이름 · 문서 모두. 대문자 `Erth` 는 C# 네임스페이스 · 어셈블리와 `Assets/Erth` 폴더만 (바꾸면 스크립트 연결이 끊김) |
| 파일 · 오브젝트 이름 | `Assets/` 안 파일 · 폴더 이름과 씬 오브젝트 이름은 영어(ASCII)만 — 한글은 화면 글자 · 메모 · 문서에만 |
| 모델 | Domain은 불변 `record`, Domain 밖에서는 `with` 대신 `With(...)` |
| 조립 | `GameBootstrap` 한 곳 |
| 실패 처리 | `Result<T, E>` — 데이터 실패는 Repository(`ConfigError` · `SaveError`), 규칙 실패는 Service |

## 3. 계층 구조
**공통** — 화면 → 규칙 → 데이터 순서로, **위 계층만 아래 계층을 쓴다**. 화면은 보여 주기와 입력 전달만, 규칙은 화면을 모른다.

**이 프로젝트**
| 계층 | 위치 · 어셈블리 | 할 일 | 하면 안 되는 일 |
|---|---|---|---|
| 표현 | `Scripts/Presentation` · Erth.Presentation | 화면 · 입력 · 연출, 조립(`GameBootstrap`) | 게임 규칙 만들기 |
| 규칙 | `Scripts/Domain` · Erth.Domain | Model · Service · Repository 인터페이스 | Unity 참조 |
| 데이터 | `Scripts/Data` · Erth.Data | DataSource → DTO → Mapper → Repository 구현 | 화면 · 규칙 |
| 에디터 | `Editor` · Erth.Editor | 프로젝트 구성 · 굽기 · 데이터 편집기 | 게임 빌드에 포함 |

## 4. 테스트
**공통**
- 규칙이 있거나 상태를 바꾸는 코드는 단위 테스트를 만든다
- **Given(준비) → When(실행) → Then(검증)**, 테스트 이름은 한국어 문장
- 저장소 · 서버 · 시간 · 랜덤은 가짜(Mock)로 바꾼다
- 정상 값 + 경계값(0, 최솟값, 최댓값) + 실패 상황(빈 값, 연결 끊김)을 넣는다

**이 프로젝트**
- Window → General → Test Runner → EditMode → Run All (`Tests/EditMode`, 가짜 DataSource · World)
- Domain을 바꾸면 Domain 테스트를 먼저 추가
- 화면은 ▶ Play(타이틀부터)로 확인, 한 화면만 볼 땐 erth → ▶ 지금 연 씬부터

## 5. 무엇을 고치려면 어디로
| 바꾸고 싶은 것 | 위치 |
|---|---|
| 수치 · 대사 · 건물 · 마법 · 마을 단계 · 칭호 · 편지 문장 | `GameBootstrap` 인스펙터 또는 메뉴 **erth → 데이터 편집기** (파일 `Assets/Erth/Resources/erth-data.json`) |
| 맵 배치 · 나무 · 바위 · 시작 위치 | 플레이 씬 `MapPreview` 표식 · `PlayerSlot` (README 플레이 씬 구성) |
| 기록 창 (이야기 · 목표 · 수집 · 마법 · 재능) | 씬 `Record Book` · `Scripts/Presentation/UI/RecordBook*.cs` · `RecordPages.cs` · `Overlays.Record.cs` |
| 타이틀 · 캐릭터 만들기 화면 | `Title` · `Character` 씬 오브젝트 (만드는 코드 `Editor/FlowScenesStep`, 단계 `UI/CreatorSteps`) |
| 씬 순서 · 씬 사이 전달 | `Editor/BuildSettingsStep` · `Bootstrap/GameSession` |
| 카메라 · 타격감 · 기기 · UI 크기 | `Main Camera` 의 `Camera Rig` · `GameBootstrap` 인스펙터 |
| UI 색 · 모양 · 버튼 그림 · 글꼴 | `Assets/Erth/Settings/UiTheme.asset` · `Assets/Erth/Fonts` (갈무리, OFL) |
| 하이어라키 이름 | `Scripts/Presentation/Bootstrap/SceneNames.cs` |
| 데이터 모양 (새 항목 추가) | `Scripts/Data/Dto` · `Mapper` + 웹 `DEFAULT_DATA` |
| 기록 창(책) 틀 · 탭 · 칸 그림 (`ui_book_*.png`) | `Tools/draw_record_book.py` 를 고쳐 `python Tools/draw_record_book.py` 로 다시 그린다 (책 모양 · 자리는 `RecordBookLayout`, 탭마다의 내용은 `RecordPages`, 책장 넘김 `PageTurn` · 그림 `ui_book_turn_*` 도 같은 스크립트) |
| 건설 상점 창 틀 · 카드 · 버튼 · 리본 · ✓ ✗ 그림 (`ui_shop_*.png`) | `Tools/draw_build_shop.py` 를 고쳐 `python Tools/draw_build_shop.py` 로 다시 그린다 (자리는 `BuildShopLayout`, 내용은 `BuildShopContent` · `BuildShopInfo`, 화면 `BuildShopView`, 열고 닫기 `Overlays.BuildShop.cs`). 씬에 넣기는 메뉴 **erth → 건설 상점 씬에 만들기 (플레이 씬)** |
| 배치 모드 ✓ 짓기 · ✗ 취소 단추 (`ui_shop_confirm_*.png` 는 같은 `draw_build_shop.py`) | 자리 접기 계산 `BuildConfirmPlacer`(순수 계산), 화면 `BuildConfirmView`, 이어 주기 `Overlays.BuildConfirm.cs`, 누름 규칙 `BuildMode`(화면 누름은 자리만 옮김). 씬의 `Build Confirm` 단추 크기는 인스펙터 값(44 기준 단위 이상). 방향 화살표 코드는 한 칸 미세조정용으로 꺼 둠(`BuildMode.ShowGhost` 주석). 씬에 넣기는 메뉴 **erth → 건설 상점 씬에 만들기 (플레이 씬)** 에 같이 들어 있음 |
| 상시 화면(HUD) 나무 틀 · 리본 · 막대 틀 · 버튼 그림 (`ui_hud_*.png`) | `Tools/draw_hud_wood.py` 를 고쳐 `python Tools/draw_hud_wood.py` 로 다시 그린다. 씬에 입히기는 메뉴 **erth → HUD 나무 틀 입히기 (플레이 씬)** (`HudWood`) |
| 마을 건물 그림 (`b_*.png`) | `Tools/draw_buildings.py` 를 고쳐 `python Tools/draw_buildings.py` 로 다시 그린다 (손으로 그린 도트, 레벨별 모양) |
| 그림 · 소리 | `Resources/Art/*.png` · `Resources/Audio/*.wav` → 없으면 **erth → Bake Art & Sound** · 원본 자료는 상위 `erth 에셋/` (Unity 안 복사본 `Assets/Erth/SourceAssets`) |
| 웹 미리보기 | 상위 폴더 `erth 웹 플레이 — 1권 숲의 이야기.html` (같은 JSON 모양) |
| 전투 · 마법 · 마을 · 이야기 규칙 | `Scripts/Domain/Service` |
| 입력 장치 · 조작 | `Scripts/Presentation/Input` |
| 화면 · 연출 | `Scripts/Presentation/UI` · `Fx` |
| 편집 화면에서 창을 하나씩 켜 보며 고치기 | 메뉴 **erth → 창 목록 (편집 화면에서 창 보기)** (`Editor/WindowListWindow` · `WindowListModel`) — 「이것만 보기」로 한 창만 켜 Scene 뷰에 맞춤, 켜짐 · 꺼짐은 굽지 않음 |
| 프로젝트 자동 구성 · 씬 | `Editor/ProjectSetup` · **erth → Setup Project** |
| 하이어라키 UI 값이 실제 플레이와 다를 때 | **erth → 실제 플레이와 다른 UI 값 보고서** 로 보고, **erth → UI 값을 실제 플레이 값으로 맞추기** 로 씬에 구움 (`Editor/PlayLayoutProbe` · `UiLayoutBake`) |
| 업적 · 저장 | `Scripts/Data` (Repository · DataSource) |

## 6. 커밋 · 배포
**공통**
- 커밋 머리말: `feat:` 기능 · `fix:` 버그 · `refactor:` 동작은 그대로 정리 · `test:` 테스트 · `docs:` 문서
- 기록이 사라지는 명령(`reset --hard`, `push --force`)은 먼저 확인한다
- 비밀값(API 키 · `.env` · 인증서)은 git에 올리지 않는다

**이 프로젝트**
- git 저장소는 상위 `game_erth` 폴더. `Library/` · `Logs/` · `UserSettings/`는 `.gitignore`로 올리지 않는다
- 스토어 올리기 · 로그인 · 결제 설정은 사람이 직접 한다 ([launch-and-operations.md](launch-and-operations.md))

## 7. 넘기기 전 체크리스트
- [ ] 테스트 전체 통과, 화면은 직접 확인했다
- [ ] 규칙은 규칙 계층에, 화면에는 새 규칙이 없다
- [ ] 중복 코드가 없고, 파일마다 역할이 하나다
- [ ] 숫자에 이름이 붙어 있고, 이름만 보고 뜻이 보인다
- [ ] 코드 모양을 지켰다
- [ ] 안 쓰는 코드 · 디버그 로그를 지웠다
- [ ] 바뀐 동작은 명세에, 바뀐 구조는 `README.md`에, 진행 상황은 `todo.md`에 반영했다

## 8. 이 프로젝트만의 규칙
- `erth 에셋/` 원본은 고치지 않는다 (추가만), `.meta` · GUID 유지
- 저장 파일은 v2와 호환되게 유지
- 데이터 모양을 바꾸면 웹 미리보기 `DEFAULT_DATA`에도 같이 반영
- **하이어라키에 보이는 것 = 플레이 화면.** 씬 UI 값을 코드가 실행 때 덮어쓰는 새 코드를 만들지 않는다 (없는 조각만 만들고, 있는 값은 그대로). 어쩔 수 없이 덮어쓰면 위 메뉴로 씬에 구워 둔다
- 구울 때의 기준: 화면 폭에 따라 달라지는 칸(건설 막대 · 터치 버튼 · 안전 영역)은 **기준 해상도 640×360(16:9)** 값을 굽고, 코드가 그 위에서 비율 보정만 하는 것은 그대로 둔다. 구울 때 켜짐 · 꺼짐과, 보기 좋게 펼쳐 둔 창의 자리(실행 때 제자리로 돌아가는 것)는 굽지 않는다
