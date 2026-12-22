## ADDED Requirements

### Requirement: Front and side view
주인공은 옆모습과 앞모습이 있어야 한다(SHALL). 게임에서 아래를 보며 서기 · 걷기 · 달리기 · 점프할 때는 앞모습, 그 밖에는 옆모습이다. 만들기 미리보기는 앞모습으로 제자리에 서 있고, 좌우(A · D, 패드 왼쪽 스틱)를 누르는 동안에만 그쪽 옆모습으로 걸어야 한다(SHALL).

#### Scenario: 아래로 걷기
- **WHEN** 주인공이 아래로 걷는다
- **THEN** 두 눈이 보이는 앞모습이 나온다

### Requirement: Hero is always visible
주인공 도트는 테두리 없는 납작한 모양이어야 한다(SHALL). 타이틀 · 만들기 미리보기의 배경색은 어떤 피부 · 머리 · 옷 색과도 구분되어야 한다(SHALL).

#### Scenario: 하늘색 머리
- **WHEN** 머리색 `#5aa9e6` 을 고른다
- **THEN** 하늘 배경 앞에서도 머리가 보인다

### Requirement: Menu buttons make a sound
타이틀 · 캐릭터 만들기의 버튼 · 색 견본 · 이름 칩은 누르면 소리가 나야 한다(SHALL). 설정의 효과음 크기를 따른다.

#### Scenario: 색 고르기
- **WHEN** 색 동그라미를 누른다
- **THEN** 누름 소리가 난다

### Requirement: What plays is what you edit
타이틀 · 캐릭터 만들기에서 ▶ 때 보이는 주인공 · 하루 · 미리보기 · 단계 점 · 선택지는 편집 화면에도 씬 오브젝트로 있어야 하고(SHALL), 주인공 · 하루의 기본 그림은 프로젝트 파일이어야 한다(SHALL). 실행 때는 고른 값에 맞게 그림 · 색 · 표시만 바꾼다.

#### Scenario: 선택지 옮기기
- **WHEN** 캐릭터 씬에서 색 동그라미를 옮기고 저장한 뒤 ▶ 한다
- **THEN** 게임에서도 옮긴 자리에 있고 그대로 눌린다

### Requirement: Hero is assembled from part images
주인공은 부위별 그림 파일(`Resources/Art/hero/*.png`: 다리 · 윗옷 · 머리 · 눈 · 소품 · 모자 · 팔)을 겹치고 색만 입혀 만들어야 한다(SHALL). 파일을 고치면 만들기 화면 · 타이틀 · 게임에 같이 반영된다. 색을 바꿔 칠하는 자리는 기본색(피부 `#f6d3b3` · 머리 `#3a2a1a` · 윗옷 `#1f6fd1` · 아래옷 `#2b3550`)이다.

#### Scenario: 모자 그림 고치기
- **WHEN** 모자 PNG 를 고치고 ▶ 한다
- **THEN** 그 모자를 고른 주인공에게 고친 모양이 나온다

### Requirement: Downed player is shown clearly
The downed overlay SHALL show one line naming the player and the seconds left, with a single bar below it: bleed-out time, or revive progress while a partner is reviving. The downed character SHALL be drawn lying down in the chosen outfit, so it reads as the same person.

#### Scenario: Downed alone
- **WHEN** a player is downed with no partner nearby
- **THEN** one line and only the bleed-out bar show, without overlap
- **AND** the character lies down wearing the chosen hat, hair and clothes

### Requirement: Title scene motion
The title screen SHALL show only the hero (not Haru), a campfire without eyes whose flame and embers rise, grandma with an idle breath, and the hero bobbing up and down with its two idle frames.

#### Scenario: Waiting on the title
- **WHEN** the title screen is open
- **THEN** the flame flickers with embers rising, grandma breathes and the hero bobs up and down

### Requirement: Speaker portrait in dialogue
The dialogue box SHALL show the current speaker's picture at its left, and no picture for narration. Every line SHALL fit the text area.

#### Scenario: Grandma speaks
- **WHEN** a line by 할머니 is shown
- **THEN** her picture is left of the text

#### Scenario: Narration
- **WHEN** a line has no speaker
- **THEN** no picture shows and the text uses the full width

### Requirement: Companion on or off
혼자 할 때 일시정지 메뉴에서 AI 하루와 함께할지 고를 수 있어야 한다(SHALL). 쉬게 하면 하루는 화면에서 사라지고 싸우거나 돕지 않으며, 다시 켜면 주인공 옆으로 온다. 고른 것은 저장한다. 하루를 만나기 전에는 버튼을 누를 수 없고, 키보드 2인에는 버튼이 없다.

#### Scenario: Rest Haru
- **WHEN** 일시정지에서 `하루와 함께: 켜짐` 을 누른다
- **THEN** `꺼짐` 으로 바뀌고 하루가 사라지며, 이어 하기 뒤에도 꺼져 있다

#### Scenario: Before meeting
- **WHEN** 하루를 만나기 전에 일시정지를 연다
- **THEN** 버튼은 `하루: 아직 만나지 않음` 이고 눌리지 않는다
