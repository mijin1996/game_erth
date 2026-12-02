## Context

게임은 `GameBootstrap`(조립 지점)이 ▶ 순간 `Game`(퍼사드)과 시스템 · 플레이어를 코드로 만드는 구조였다. 구조(계층 · DI · Result)는 그대로 두고, "만드는 곳"만 씬으로 옮겨 사람이 보고 고칠 수 있게 한다.

## Decisions

### 1. 씬 오브젝트는 "자리", 컴포넌트는 ▶ 때 붙인다
- `Game.Add<T>(name)` 은 같은 이름의 자식이 있으면 그 오브젝트에 붙이고, 없으면 만든다. UI 시스템은 Awake 에서 글꼴이 필요해 미리 붙이지 않는다 (글꼴은 GameBootstrap.Awake 에서 정해짐)
- 예외: `ControlsGuide` 는 Awake 가 없고 UI를 처음 열 때 만들어, 미리 붙여 두고 인스펙터로 카드 내용을 고치게 한다
- 플레이어는 `PlayerSlot` 자리 오브젝트에 ▶ 때 `PlayerController` 가 붙고, 자리 위치가 새 게임 시작 위치 (`Game.UsePlayerSlots`)
- 연결은 `GameBootstrap` 의 필드(`gameRoot` · `player1` · `player2`)로 — 이름 검색 대신 주입 (DIP)

### 2. 이름은 한곳 (`SceneNames`)
"하는 일 (클래스)" 형식. 게임과 에디터가 같은 상수를 쓰고, 옛 이름은 씬을 열 때 `SceneNames.Renamed` 로 바꾼다.

### 3. 맵 원본은 둘
| 무엇 | 원본 | 이유 |
|---|---|---|
| 모닥불 · 폐허 · 동굴 · 균열 · 마을 · 바위문 · 보스 지역 | `erth-data.json` `world` | 웹 미리보기와 공유 |
| 나무 · 바위 | 씬의 `MapMarker(Tree/Rock)` | 개수 · 자리를 자유롭게 (복제 · 삭제) |

표식 → 데이터 변환은 `MapLayout`(순수 함수, 테스트됨). 저장 시점은 버튼 · Ctrl+S · ▶. 데이터 파일이 바뀌면 표식이 따라간다(`MapPreviewDataWatcher`). 바닥 PNG 는 ▶ 때 데이터와 다르면 다시 굽는다.

### 4. 보기용 그림은 잠그지 않고 저장하지 않는다
바닥 · 인물 · 도감은 `HideFlags.DontSave` (선택 · 확인 자유, 고쳐도 저장 안 됨 — 이름에 표시). 표식 그림은 표식의 자식이라 클릭하면 `[SelectionBase]` 로 표식이 선택된다.

### 5. 데이터 편집은 한 조각을 두 곳에서
`GameDataPanel` 을 데이터 편집기 창과 `GameBootstrap` 인스펙터가 같이 쓴다. 파일이 다른 곳에서 바뀌면 고친 것이 없을 때 다시 읽고, 있으면 경고만 한다.

### 6. 기기
`TargetDevice`(자동 · PC · 휴대폰 · 태블릿) → 터치 조작 표시 + `UiKit.ReferenceResolution`(UI 크기) · `MatchWidthOrHeight`(태블릿 4:3 = 가로, 휴대폰 = 세로, PC = 반반). 자동은 모바일 + 화면비 1.6 미만을 태블릿으로 본다.

## Risks

- 맵 편집 오브젝트가 빌드에 포함된다(나무 · 바위 표식 때문) — 보기용 그림은 저장되지 않아 빌드 크기 영향 없음
- 웹 미리보기는 나무 · 바위를 씨앗으로 놓아 Unity 와 다를 수 있다 → 필요하면 `world.nodes` 데이터로 옮기는 후속 변경
