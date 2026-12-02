## ADDED Requirements

### Requirement: Play always starts the game scene
에디터에서 어떤 씬을 열어 두고 ▶ 를 눌러도 게임은 처음 화면(타이틀)부터 시작되어야 한다(SHALL). 개발용 설정을 고르면 지금 연 씬에서 바로 시작한다.

#### Scenario: Untitled scene open
- **WHEN** 빈 Untitled 씬을 연 채 ▶ 를 누른다
- **THEN** 타이틀 화면이 나온다
- **AND** ▶ 를 끄면 원래 열려 있던 씬으로 돌아온다

### Requirement: Game objects are visible and editable before Play
플레이 씬은 ▶ 전에도 게임이 쓰는 오브젝트를 하이어라키에 보여 줘야 한다(SHALL): 맵 편집, 게임 시작(GameBootstrap), Main Camera, 게임(Game)과 시스템 자리, 1P · 2P 플레이어 자리. ▶ 하면 게임은 새로 만들지 않고 이 오브젝트를 그대로 써야 한다(SHALL).

#### Scenario: Move the player start
- **WHEN** 하이어라키의 `Player1 (PlayerSlot)` 을 씬 뷰에서 옮기고 새 이야기를 시작한다
- **THEN** 주인공은 옮긴 자리에서 시작한다

#### Scenario: Systems attach to placed objects
- **WHEN** ▶ 한다
- **THEN** `Game` 아래 `HUD (Hud)` · `Enemies (EnemySpawner)` 등 미리 놓인 오브젝트에 각 시스템이 붙고, 같은 이름의 오브젝트가 새로 생기지 않는다

### Requirement: Names show role and code
하이어라키 오브젝트 · 프로젝트 파일 이름은 영어(ASCII)여야 하고 "Role (ClassName)" 형식이어야 하며(SHALL), 시스템 자리마다 하는 일과 스크립트 위치를 적은 메모가 있어야 한다(SHALL).

#### Scenario: Older scene renamed
- **WHEN** 예전 이름(Fx · `이펙트 (FxSystem)` · `균열 1` …)이 남은 플레이 씬을 연다
- **THEN** 이름이 `Effects (FxSystem)` · `Rift 1` 처럼 영어로 바뀐다

### Requirement: Map layout is editable in the scene
맵 편집 오브젝트는 ▶ 전에도 바닥 · 나무 · 바위 · 주요 인물을 보여 줘야 하고(SHALL), 맵 표식(모닥불 · 폐허 · 동굴 · 균열 · 마을 모서리 2개 · 바위문 · 보스 지역)을 옮기면 버튼 · Ctrl+S · ▶ 때 `erth-data.json` 의 `world` 로 저장해야 한다(SHALL). 나무 · 바위 · 할머니 · 보리 · 수호자(보스) 표식은 씬에 놓인 자리(나무 · 바위는 개수도) 그대로 게임에 나와야 한다(SHALL).

#### Scenario: Move the campfire
- **WHEN** `Campfire (Start)` 표식을 다른 칸으로 끌고 ▶ 를 누른다
- **THEN** `world.fire` 가 그 칸으로 저장되고 마을 귀환 위치도 그 모닥불 옆이 된다

#### Scenario: Resize the village
- **WHEN** `Village Corner BottomRight` 표식을 `Village Corner TopLeft`보다 위쪽으로 넘겨 끈다
- **THEN** 저장되는 `world.village` 는 x0 < x1, y0 < y1 인 올바른 사각형(최소 2칸)이다
- **AND** 바닥 그림이 새 마을 땅으로 다시 그려진다

#### Scenario: Remove a tree
- **WHEN** 나무 표식 하나를 지우고 ▶ 한다
- **THEN** 게임에서도 그 자리에 나무가 없다

#### Scenario: Data file changed elsewhere
- **WHEN** 데이터 편집기에서 `world.ruin` 을 바꿔 저장한다
- **THEN** `Ruin (Meet Haru)` 표식이 그 위치로 옮겨진다

### Requirement: Every visible object is movable
씬에 놓인 오브젝트(하이어라키에 보이는 것)는 모두 선택 · 이동할 수 있어야 하고 그 자리가 게임에 반영되어야 한다(SHALL). 데이터로 다시 그리는 보기용 그림(바닥 · 도감)은 하이어라키에 숨기고 클릭되지 않으며 씬에 저장되지 않아야 한다(SHALL).

#### Scenario: Move grandma
- **WHEN** `MapPreview` 아래 `Grandma` 표식을 옮기고 ▶ 한다
- **THEN** 할머니가 옮긴 자리에 나온다

#### Scenario: Click the ground
- **WHEN** 씬 뷰에서 바닥 그림을 클릭한다
- **THEN** 바닥 그림이 아니라 표식이나 아무것도 선택되지 않는다

### Requirement: Art gallery in the scene
맵 아래에 게임이 쓰는 모든 그림(건물 레벨별 · 괴물 · 인물 · 주인공 · 하루 동작 · 마법 · 아이템)을 종류별로 이름과 함께 늘어놓아야 한다(SHALL).

#### Scenario: Find a sprite name
- **WHEN** 맵 편집 인스펙터에서 [전체 보기] 를 누른다
- **THEN** 맵과 도감이 한 화면에 보이고 각 그림 아래에 파일 이름(예: `b_house_2`)이 보인다

### Requirement: All game data editable in the inspector
`게임 시작 (GameBootstrap)` 인스펙터에서 `erth-data.json` 의 모든 항목을 탭으로 고치고 저장할 수 있어야 한다(SHALL). 게임이 읽을 수 없는 값이면 저장하지 않고 이유를 보여야 한다(SHALL).

#### Scenario: Change walk speed
- **WHEN** 주인공 탭에서 걷기 속도를 바꾸고 [저장하고 ▶ 플레이] 를 누른다
- **THEN** 바뀐 속도로 게임이 시작된다

### Requirement: Scene camera settings are respected
게임은 씬의 Main Camera 위치 · Size · 배경색을 덮어쓰지 않아야 하고(SHALL), 따라가기 빠르기 · 화면 오프셋 · 맵 밖 막기 · 흔들림 · 히트스톱은 카메라 인스펙터 값으로 정해야 한다(SHALL).

#### Scenario: Zoom out
- **WHEN** Main Camera 의 Size 를 7 로 바꾸고 ▶ 한다
- **THEN** 게임 화면이 더 넓게 보인다

### Requirement: Project docs readable inside Unity
메뉴 erth → 문서 (OpenSpec) 에서 README · `docs/` · `openspec/` 의 모든 문서를 Unity 안에서 고르고 읽을 수 있어야 한다(SHALL).

#### Scenario: Read a spec
- **WHEN** 문서 창에서 `specs/combat` 을 고른다
- **THEN** 전투 명세의 요구사항과 시나리오가 창에 보이고, [파일 열기] 로 편집기에서 열 수 있다
