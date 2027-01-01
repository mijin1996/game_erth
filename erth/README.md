# erth

판타지 협동 생활 액션 게임 (Unity 6 · URP 2D) — PC(Steam) · 모바일(Google Play).
그림 · 소리가 없으면 (게임 스타일에 맞게) 코드로 제작

## 열기 · 플레이
1. Unity Hub → **Add** → 이 `erth` 폴더 → Unity 6(6000.6)으로 열기
2. "새 Input System 백엔드를 켤까요?" 창이 뜨면 **Yes** (에디터 재시작)
3. ▶ Play — 어떤 씬이 열려 있어도 타이틀부터 시작 · 다시 구성은 **erth → Setup Project**
   - 고치던 화면만 빨리 보려면 **erth → ▶ 지금 연 씬부터 시작 (개발용)** (플레이 씬이면 바로 새 이야기)

## 씬 (`Assets/Scenes`, 실행 순서) — **erth → 씬 열기**
| 씬 | 화면 | 수정 필요 항목 |
|---|---|---|
| `Title` | 로고 · 섬 그림 · 혼자 하기(저장이 있으면 이어서) · 끝내기 (둘이 하기는 꺼 둠 — `Game.LocalCoopEnabled`) | 화면 조각은 씬 오브젝트, 버튼 연결은 `Title (TitleScreen)` |
| `Character` | 캐릭터 만들기 6단계 (피부 → 머리 → 눈 → 옷 → 꾸미기 → 이름) | 화면 조각은 씬 오브젝트, 연결 · 선택지 크기는 `Character Creator (CharacterCreator)`, 단계 묶음은 `UI/CreatorSteps.cs`. 선택지는 `Options` 아래 `Step 1`~`Step 5` 묶음 (편집 때 다른 단계는 켜서 고침) · 빠진 조각은 **erth → 씬에 빠진 조각 채우기** |
| `Prologue` | 모닥불 앞 회상 대화 (데이터 `intro`) — 끝나거나 Skip 이면 플레이로 | 그림 · 배경 · 대화창 조각은 씬 오브젝트, 연결은 `Prologue (PrologueScreen)`. 대화창 조각은 `Dialogue (DialogueBox)` 아래 · 빠진 조각은 **erth → 씬에 빠진 조각 채우기** |
| `Play` | 게임 (아래 표) | |

## 플레이 씬 구성 (편집 화면에서 보이고 고칠 수 있음)
하이어라키 이름 = **하는 일 (붙는 클래스)** — 이름은 `Scripts/Presentation/Bootstrap/SceneNames.cs` 한곳에서 관리

| 하이어라키 | 수정 가능 항목 |
|---|---|
| `MapPreview` | 표식(Campfire · Ruin · Cave · Rift · Village Corner · Rock Gate · Boss Zone Line)을 끌고 Ctrl+S 또는 ▶ → `erth-data.json` 에 저장 · `TreesAndRocks` · `Grandma` · `Bori` · `Guardian` 은 놓은 자리 그대로 게임에 나옴 · 바닥 · 도감 그림은 하이어라키에 숨김(클릭 안 됨, 저장 안 됨) |
| `GameBootstrap` | 기기(자동 · PC · 휴대폰 · 태블릿) · UI 크기 · 씬 오브젝트 연결 + 게임 데이터 전체 탭 (= 메뉴 erth → 데이터 편집기) |
| `Regions (RegionView)` 아래 `CaveRoom (CaveRoomView)` | 틈새 동굴 방 하나의 바닥 · 벽 · 가시 · 문 — 방에 들어올 때 코드가 만들고 나가면 지움 (씬에 놓지 않음). 방 모양은 `erth-data.json` 의 `cave.rooms` (메뉴 **erth → 데이터 편집기**) |
| `Game` 아래 `DepthLook` | 입체감(바닥 그림자 · 윗면 밝은 띠 · 아랫면 그늘 · 가장자리 비네트 · 점 불빛 배율 · 저사양 끄기): 투명도 · 길이 · 방향 밀림 · 색 · 세기 — 낮밤을 따라 바뀜. 설정의 '입체 효과'로 끔. 없으면 ▶ 때 코드가 기본값으로 만들고, 씬에 놓으려면 **erth → 빠진 창 씬에 만들기** (`World/DepthLook.cs`) |
| `Main Camera` | 위치 · Size(확대) · 배경색 + `Camera Rig` 따라가기 · 오프셋 · 흔들림 · 히트스톱 |
| `Plaza (PlazaWorld)` | 마을 광장의 `Board`(게시판) · `Monument`(비석) · `Pedestal`(받침돌, 아래 `Statue` 동상은 큰 마을부터) — 위치 · 크기를 하이어라키에서 고침 (코드는 그림 · 내용만 채우고 있는 값은 덮어쓰지 않음). 없으면 **erth → 빠진 창 씬에 만들기 (플레이 씬)** 이 모닥불 옆에 놓음. 그림은 `Resources/Art/plaza_*.png`, 없으면 코드 도형 |
| `Recognition (VillageScreens)` 아래 `VillageCanvas` | 마을 편지 · 오늘 마을이 이만큼 컸어요(정산 다음 쪽) · 게시판 · 비석 · 마을 이름 창 — 처음엔 꺼져 있고 같은 메뉴가 옆으로 펼쳐 놓음 (실행 때 제자리로) |
| `Forge (ForgeScreen)` 아래 `ForgeCanvas` | `대장간` 창(`Forge Panel`) — 대장간 앞 공격 키(클릭)로 열림: 들고 있는 무기의 단계 · 공격력 · 드는 값(모자란 값은 빨강) · `주문`. 처음엔 꺼져 있고 **erth → 빠진 창 씬에 만들기 (플레이 씬)** 이 옆으로 펼쳐 놓음 (실행 때 제자리로) |
| `Game` + 자식 18개 | ▶ 때 시스템이 붙는 자리 (`Effects (FxSystem)` … `ControlsGuide`) — 각 메모 컴포넌트에 하는 일 · 파일 위치 |
| `HUD (Hud)` 아래 `HudCanvas` | 목표 · 플레이어 카드 · 자원 · 시계 · 오늘의 의뢰 · 수호자 체력 — 화면 조각을 옮기고 고침. 빠진 조각은 **erth → 씬에 빠진 조각 채우기** (이미 있는 것은 그대로) · 나무 틀 그림(`ui_hud_*`, 그리는 코드 `Tools/draw_hud_wood.py`)은 **erth → HUD 나무 틀 입히기 (플레이 씬)** 한 번으로 씬에 굽는다 (위치 · 크기는 그대로, 직접 바꾼 칸은 그대로. 코드 `HudWood.cs`) · 목표 3갈래 선택 칸은 목표 창 아래에 실행 때 붙음 (씬에 놓이지 않음) |
| `Menus (Overlays)` 아래 `OverlayCanvas` | 일시정지 · 집 안 방(`Home Panel`, 집 앞 창의 `집 안으로` — 씬에 없으면 열 때 만들어짐) · 기록(펼친 책 `Record Book` — 이야기 · 목표 · 수집 · 마법 · 재능 책갈피 탭, 빠진 조각은 아래 **빠진 창 씬에 만들기** 가 굽는다) · 설정 · 끝(완성 · 엔딩) · 잠자기 · 큰 목표 · 하루 정산 화면 — 처음엔 모두 꺼져 있으니 이름 앞 체크를 켜서 보며 옮기고 고침 (빠진 조각은 **erth → 씬에 빠진 조각 채우기**, 빠진 창은 **erth → 빠진 창 씬에 만들기 (플레이 씬)** 이 자리를 구움). 씬에 `Layout Baked` 표시가 있는 창은 코드가 열 때마다 위치 · 크기를 덮어쓰지 않고 씬 값대로 씀 · 하이어라키 값이 실제 플레이와 다르면 **erth → 실제 플레이와 다른 UI 값 보고서 (플레이 씬)** 으로 보고, **erth → UI 값을 실제 플레이 값으로 맞추기 (플레이 씬)** 으로 씬에 굽고 저장 (펼쳐 둔 창의 자리 · 켜짐 · 꺼짐은 그대로, 구울 때 Game 창은 자동으로 16:9) · 일시정지의 `사진 모드`는 열 때 `PhotoCanvas`가 만들어짐 (씬에 놓이지 않음) · 하루 사건은 화면 없이 알림 한 줄 · 건설 상점(`Build Shop` — Z · 패드 Select · 화면 건설 버튼으로 열림: 분류 탭 · 카드 · 자세한 내용 · 짓기. 메뉴 **erth → 건설 상점 씬에 만들기 (플레이 씬)**, 세로 화면은 실행 때 쌓인 자리로) |
| `TouchControls` 아래 `TouchCanvas` | 휴대폰 · 태블릿 터치 버튼 7개와 일시정지 — 위치 · 크기 · 색을 고침 (PC에서는 꺼져 있음) |
| `ControlsGuide` 아래 `GuideCanvas` | 처음 플레이 조작 익히기 화면 — 처음엔 꺼져 있으니 `Guide` 앞 체크를 켜서 보며 고침. 키 칸은 실행 때 단계마다 그려짐 |
| `FirstMinutes (FirstMinutesHud)` | 첫 5분 안내 — 움직이기 키 그림 · 갈 곳 위 노란 화살표 · 단계 보상 두 단어 · 잠자기 키 그림. 씬에 놓지 않고 ▶ 때 `FirstMinutesCanvas` 가 만들어짐 (무엇을 보일지는 `GuideService`) |
| `OverlayCanvas/Build Confirm` | 배치 모드의 ✓ 짓기 · ✗ 취소 단추 (`Confirm Button` · `Cancel Button`, 자리는 실행 때 건물 옆으로 따라붙고 크기는 인스펙터 값) |
| `BuildBar Canvas` | (옛) 건설 막대 — 건설 상점 창이 넘겨받아 실행 때 꺼진다. 씬에 남은 것은 끄거나 지워도 됨 |
| `Player1 (PlayerSlot)` · `Player2 Haru (PlayerSlot)` | 시작 위치 — 옮기면 새 게임이 거기서 시작, ▶ 때 그대로 플레이어가 됨 |

## 문서
같은 내용은 한 문서에만 적고 다른 문서는 링크로 가리킨다 (어디에 적는지는 [docs/rules.md](docs/rules.md) 1장).

| 문서 | 내용 |
|---|---|
| [docs/rules.md](docs/rules.md) | 개발 규칙 · 계층 · 무엇을 어디서 고치나 |
| [docs/product-spec.md](docs/product-spec.md) | 이야기 · 핵심 순환 · 기능 목록 |
| [docs/business-plan.md](docs/business-plan.md) | 사업 계획 |
| [docs/launch-and-operations.md](docs/launch-and-operations.md) | 빌드 · 출시 · 운영 |
| [docs/todo.md](docs/todo.md) | 할 일 · 결정 · 인수인계(지금 상태, 먼저 읽기) |
| `openspec/specs/` | 기능별 동작 명세 (OpenSpec) |
| `openspec/changes/` | 진행 중 변경 제안 — 확인 끝나면 `openspec archive <이름>` |

Unity 안에서 읽기: 메뉴 **erth → 문서 (OpenSpec)** · 형식 검사: `npx @fission-ai/openspec validate --all --strict`
