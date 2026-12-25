# story-progression Specification

## Purpose
할머니의 이야기책을 따라 프롤로그 → 하루와의 만남 → 이야기책 1권 4페이지 → 완성으로 진행한다. 진행할수록 세상의 색이 돌아온다.

## Requirements

### Requirement: Prologue flow
새 게임은 인트로 → 할머니에게 말 걸기 → 꽃씨 받기 → 꽃밭 심기 → 동쪽 폐허 찾기 순서로 진행해야 한다(SHALL).

#### Scenario: Grandma gives seeds once
- **WHEN** 인트로가 끝난 뒤 할머니에게 처음 말을 건다
- **THEN** 데이터의 꽃씨 선물(기본 나무 3)을 받고 목표가 "꽃밭 심기"로 바뀐다
- **AND** 다시 말을 걸어도 선물은 다시 받지 않는다

#### Scenario: First flower restores color
- **WHEN** 마을에 꽃밭을 처음 심는다
- **THEN** 화면의 회색도가 데이터의 첫 꽃 값으로 줄고 동쪽 숲 찾기 목표가 열린다

### Requirement: Meeting Haru
혼자 할 때는 폐허에서 하루를 만나면 AI 동료로 합류하고, 둘이 할 때는 함께 폐허에 가면 이야기책이 열려야 한다(SHALL).

#### Scenario: Solo meeting
- **WHEN** 혼자 하는 플레이어가 폐허 가까이 간다
- **THEN** 만남 대화가 나오고 하루가 동료로 합류하며 이야기책 1권이 열린다

### Requirement: Book pages complete by data-defined conditions
이야기책의 각 페이지는 데이터의 조건 종류(buildCount · rescueNpc · nightInZone · purifyBoss)로 완성되어야 한다(SHALL).

#### Scenario: Night fireflies
- **WHEN** 밤에 누군가 숲 지역에 데이터의 초만큼 머문다
- **THEN** "밤하늘 반딧불이" 페이지가 완성되고 세상의 색이 더 돌아온다

#### Scenario: Book complete
- **WHEN** 4페이지가 모두 완성된다
- **THEN** 마지막 대화 뒤 "1권 완성" 화면이 나오고 균열이 닫혀 괴물이 크게 줄어든다

#### Scenario: Saved just before the book completes
- **WHEN** 4페이지를 모두 끝낸 저장(완성 전에 끈 저장)을 불러온다
- **THEN** 곧바로 이야기책이 완성되어 마지막 대화와 "1권 완성" 화면이 나오고 다음 권이 열린다

### Requirement: Continuing never stalls at the intro
인트로 도중에 끈 저장을 이어 해도 이야기가 멈추면 안 된다(SHALL).

#### Scenario: Continue at intro
- **WHEN** 인트로 단계에서 저장된 이야기를 이어 한다
- **THEN** 인트로 대화가 다시 나오고, 끝나면 할머니에게 말 걸기부터 이어진다
