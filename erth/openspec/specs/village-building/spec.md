# village-building Specification

## Purpose
할머니의 결계가 지키는 마을 땅에 나무 · 돌 · 골드로 집 · 상점 · 대장간 · 궁수탑 · 치유의 샘 · 마법 서재 · 제재소 · 채석장과 꾸미기 건물을 짓고 강화한다. 마을 레벨이 오르면 바위문이 열리고, 매력은 상점 수익을 늘린다.

## Requirements

### Requirement: Build and upgrade in the village
플레이어는 마을 안에서 건설 모드를 열고 앞 칸에 건물을 짓거나, 이미 있는 건물 앞에서 강화할 수 있어야 한다(SHALL).

#### Scenario: Upgrade costs scale
- **WHEN** 레벨 1인 집 앞에서 설치 버튼을 누른다
- **THEN** 기본 비용의 2배를 내고 레벨 2가 된다

#### Scenario: Rejected build explains why
- **WHEN** 재료가 모자라거나, 자리가 겹치거나, 마을 밖이거나, 최대 레벨이다
- **THEN** 건설되지 않고 이유가 한 줄로 보인다

### Requirement: Building effects from data
건물 효과는 데이터의 effect로 정해져야 한다(SHALL): maxHp · produce · damage · turret · heal · magic · deco.

#### Scenario: Magic library
- **WHEN** 마법 서재를 짓거나 강화한다
- **THEN** 레벨마다 마법 피해가 데이터 값만큼, 최대 마나가 2만큼 오른다

### Requirement: Village level opens the rock gate
장식이 아닌 건물 레벨의 합이 데이터의 값(기본 5)에 닿으면 바위문이 열리고 수호자가 나타나야 한다(SHALL).

#### Scenario: Gate opens
- **WHEN** 마을 Lv이 5가 된다
- **THEN** 바위문이 무너지는 연출 후 동쪽 끝에 수호자가 생긴다
