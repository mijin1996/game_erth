## ADDED Requirements

### Requirement: Three scenes in order
게임은 타이틀 → 캐릭터 만들기 → 플레이 세 씬으로 나뉘어야 하고(SHALL), 실행 파일은 타이틀부터 시작해야 한다(SHALL). 고른 것(혼자 · 둘이, 이름, 외형, 이어 하기)은 씬이 바뀌어도 플레이 씬까지 전해져야 한다(SHALL).

#### Scenario: New story
- **WHEN** 타이틀에서 혼자 하기를 누르고 캐릭터를 만든 뒤 시작! 을 누른다
- **THEN** 플레이 씬이 열리고 고른 이름 · 외형으로 새 이야기가 시작된다

#### Scenario: Continue
- **WHEN** 저장이 있는 상태에서 타이틀의 이어 하기를 누른다
- **THEN** 캐릭터 만들기를 건너뛰고 플레이 씬에서 저장한 곳부터 이어진다

#### Scenario: No save
- **WHEN** 저장이 없는 상태로 타이틀을 연다
- **THEN** 이어 하기 버튼은 누를 수 없다

#### Scenario: Back to title
- **WHEN** 플레이 중 일시정지에서 저장하고 타이틀로를 두 번 누른다
- **THEN** 저장한 뒤 타이틀 씬으로 돌아간다

### Requirement: Step-by-step character creation
캐릭터 만들기는 한 화면에 한 단계씩 6단계(피부 → 머리 모양 · 색 → 눈 → 윗옷 · 색 · 아래옷 → 모자 · 소품 → 이름)로 보여야 하고(SHALL), 색은 색 동그라미로, 모양은 이름 칩으로 골라야 하며 고른 것이 표시되어야 한다(SHALL). 큰 미리보기는 고른 모습을 보여야 하며, 저절로 걷거나 방향을 바꾸지 않아야 한다(SHALL). 무작위와 바로 시작으로 단계를 건너뛸 수 있어야 한다(SHALL).

#### Scenario: Pick hair color
- **WHEN** 2단계(머리)에서 분홍 색 동그라미를 누른다
- **THEN** 미리보기의 머리가 바로 분홍으로 바뀌고 그 동그라미가 고른 표시로 바뀐다

#### Scenario: Quick start
- **WHEN** 1단계에서 바로 시작을 누른다
- **THEN** 지금 모습과 이름 "나"로 플레이가 시작된다

#### Scenario: Keyboard
- **WHEN** Esc 를 누른다
- **THEN** 이전 단계로, 1단계면 타이틀로 돌아간다
- **AND** 다음 단계는 화면의 `다음` 버튼으로만 넘어간다

### Requirement: Screens are scene objects
타이틀 · 캐릭터 만들기 화면의 배경 · 로고 · 버튼 · 미리보기 칸은 씬 오브젝트로 저장되어 편집 화면에서 보이고 옮기고 고칠 수 있어야 한다(SHALL). 그 화면의 둥근 도트 모양 그림은 에셋이어야 한다(SHALL).

#### Scenario: Move the title menu
- **WHEN** 타이틀 씬에서 `Menu` 오브젝트를 오른쪽으로 옮기고 저장한 뒤 ▶ 한다
- **THEN** 게임의 타이틀 메뉴도 오른쪽에 있다

### Requirement: Developer play start
에디터에서 ▶ 시작 위치를 고를 수 있어야 한다(SHALL): 기본은 어떤 씬을 열어 두어도 타이틀부터, 개발용은 지금 연 씬에서 바로. 개발용으로 플레이 씬을 바로 시작하면 새 이야기(혼자)로 곧장 시작해야 한다(SHALL).

#### Scenario: Test the play scene quickly
- **WHEN** erth → ▶ 지금 연 씬부터 를 고르고 플레이 씬을 연 채 ▶ 한다
- **THEN** 타이틀 · 캐릭터 만들기 없이 바로 새 이야기가 시작된다
