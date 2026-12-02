# magic-system Specification

## Purpose
이야기를 진행하며 속성 마법을 하나씩 배우고, 서로 다른 속성을 같은 괴물에 맞혀 조합 마법을 터뜨린다. 둘이 다른 속성을 쓰면 더 쉽게 조합되어 "서로를 아끼는 마음이 우리를 자라게 한다"는 주제를 플레이로 느끼게 한다.

## Requirements

### Requirement: Learn elements through the story
속성은 데이터의 습득 조건(단계 또는 페이지)으로 배워야 한다(SHALL). 기본: 불꽃(하루를 만남) · 바람(1페이지) · 서리(2페이지) · 번개(3페이지).

#### Scenario: First magic from Momo
- **WHEN** 하루를 만나 이야기책이 열린다
- **THEN** "NEW MAGIC" 연출과 함께 화염구를 배우고, 모모가 사용법을 알려 준다

#### Scenario: Loading a save does not re-announce
- **WHEN** 이미 마법을 배운 저장을 불러온다
- **THEN** 배운 마법은 그대로 쓸 수 있고 습득 연출은 다시 나오지 않는다

### Requirement: Mana
마법은 마나를 쓰고, 마나는 시간에 따라 회복해야 한다(SHALL). 최대 마나 = 기본 + 속성 수 × 속성당 값 + 마법 서재 레벨 × 2.

#### Scenario: Not enough mana
- **WHEN** 마나가 모자란 상태에서 마법을 쓴다
- **THEN** 마법은 나가지 않고 "NO MANA"가 잠깐 보인다

### Requirement: Spell shapes
속성마다 데이터의 모양으로 날아가야 한다(SHALL): bolt(닿으면 범위 폭발) · wave(넓게 관통·밀쳐냄) · shard(빠르게 관통·둔화) · strike(사거리 안 가장 가까운 적에게 즉시 낙뢰).

#### Scenario: Aim with the mouse
- **WHEN** PC에서 커서를 괴물 쪽에 두고 오른쪽 클릭한다
- **THEN** 마법이 커서 방향으로 날아간다

### Requirement: Element marks and combos
마법에 맞은 괴물은 그 속성 표식(머리 위 구슬)을 데이터의 시간만큼 지녀야 하고, 표식과 다른 속성이 닿으면 두 속성의 조합 마법이 터져야 한다(SHALL). 같은 속성이거나 표식이 사라졌으면 조합은 없다.

#### Scenario: Coop combo
- **WHEN** 1P의 화염구가 괴물에 불꽃 표식을 남기고, 하루의 바람 칼날이 그 괴물에 닿는다
- **THEN** "화염 회오리"가 터져 근처 괴물을 빨아들이며 피해를 준다
- **AND** 처음 발견한 조합이면 "새 조합 발견!" 알림이 나오고 도감에 기록된다

#### Scenario: Six combos
- **WHEN** 네 속성의 모든 두 가지 짝을 맞힌다
- **THEN** 화염 회오리 · 증기 폭발 · 과부하 · 눈보라 · 뇌우 폭풍 · 감전 연쇄 여섯 가지가 각각 다른 모양으로 터진다

### Requirement: AI companion uses combos
AI 하루는 마나가 있으면 가끔 마법을 쓰고, 표식이 있는 적에게는 조합이 되는 속성을 골라야 한다(SHALL).

#### Scenario: 하루가 조합을 노림
- **WHEN** 1P의 화염구로 괴물에 불꽃 표식이 있고 하루가 바람 칼날을 배운 상태다
- **THEN** 하루는 마나가 있으면 그 괴물에 불꽃이 아닌 속성(예: 바람)을 골라 쏜다

### Requirement: Magic codex
일시정지 메뉴의 도감에서 배운 속성과 발견한 조합을 볼 수 있어야 한다(SHALL). 아직 모르는 것은 ???로 보이되, 배운 속성 이름은 힌트로 보인다.

#### Scenario: 모르는 조합은 힌트만
- **WHEN** 불꽃과 바람만 배운 상태에서 일시정지 → 조작 · 마법 도감을 연다
- **THEN** 배운 두 속성은 이름과 설명이 보이고, 아직 터뜨리지 않은 조합은 "??? = 불꽃 + 바람"처럼 보인다

