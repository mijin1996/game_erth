## ADDED Requirements

### Requirement: Online consent
친구 기능을 처음 열 때 올라가는 정보와 보이는 사람을 알리고 동의를 받아야 한다(SHALL). 동의 전에는 아무것도 보내지 않는다. 설정에서 `마을 공개` 를 끄면 친구에게 보이지 않고, `온라인 정보 삭제` 를 누르고 한 번 더 확인하면 서버의 내 정보와 친구 관계가 모두 지워져야 한다(SHALL). 내 기기의 저장은 남는다.

#### Scenario: Not agreed
- **WHEN** 동의 화면에서 `나중에` 를 누른다
- **THEN** 타이틀로 돌아가고 아무것도 전송되지 않는다

#### Scenario: Delete online data
- **WHEN** `온라인 정보 삭제` 를 확인한다
- **THEN** 친구의 목록에서 내가 사라지고 내 마을은 볼 수 없다

### Requirement: Friend code
동의하면 8자리 친구 코드를 받아야 한다(SHALL). 코드는 영문 대문자와 숫자이며 헷갈리는 `0 O 1 I` 는 쓰지 않는다. 게임을 지우면 코드와 친구 관계는 되살릴 수 없다는 것을 동의 화면에서 알린다(SHALL).

#### Scenario: Show my code
- **WHEN** 타이틀의 `친구와 하기` 를 연다
- **THEN** 내 코드와 `복사` 버튼이 보인다

### Requirement: Add and remove friends
코드를 입력하면 요청이 가고 상대가 수락해야 친구가 되어야 한다(SHALL). 친구는 최대 20명이다. 어느 쪽이든 끊을 수 있고, 끊으면 서로의 마을을 볼 수 없다. 거절한 요청은 상대에게 알리지 않는다.

#### Scenario: Become friends
- **WHEN** 상대가 내 요청을 수락한다
- **THEN** 두 사람의 친구 목록에 서로가 보인다

#### Scenario: Wrong or full
- **WHEN** 없는 코드를 입력하거나, 친구가 이미 20명이다
- **THEN** "코드를 찾을 수 없어요" 또는 "친구가 가득 찼어요" 가 보인다

### Requirement: Upload my village
올리는 것은 8자 이내 이름, 외형, 건물(종류 · 자리 · 레벨 · 파손), 매력, 이야기 단계, 일차, 올린 시각뿐이어야 한다(SHALL). 자원 · 골드 · 저장 파일은 올리지 않는다. 저장할 때 마을이 바뀌었고 마지막으로 올린 지 5분이 지났으면 올리고, `저장하고 타이틀로` 때는 바로 올린다. 실패해도 게임은 멈추지 않고 다음 저장 때 다시 시도한다(SHALL).

#### Scenario: Offline then online
- **WHEN** 인터넷 없이 집을 강화하고, 다음에 인터넷이 연결된 채 저장된다
- **THEN** 강화된 마을이 올라간다

### Requirement: Visit a friend village
친구 목록에서 `마을 구경` 을 누르면 그 마을이 열리고, 걸어 다니며 볼 수만 있어야 한다(SHALL). 공격 · 채집 · 건설 · 대화는 할 수 없고, 양쪽의 저장은 바뀌지 않는다. 왼쪽 위에 친구 이름과 올린 때를 보여 주고 `돌아가기` 로 나온다.

#### Scenario: Friend offline
- **WHEN** 접속해 있지 않은 친구의 마을을 구경한다
- **THEN** 마지막으로 올라간 모습과 "3일 전 모습" 같은 때가 보인다

#### Scenario: Nothing to show
- **WHEN** 친구가 마을 공개를 껐거나 아직 올린 마을이 없다
- **THEN** "아직 볼 수 있는 마을이 없어요" 가 보인다

#### Scenario: No internet
- **WHEN** 인터넷 없이 `친구와 하기` 를 연다
- **THEN** "인터넷 연결을 확인해 주세요" 가 보이고 혼자 하기는 그대로 할 수 있다

### Requirement: Block
받은 신청이나 친구를 차단할 수 있어야 한다(SHALL). 차단한 사람은 신청 · 구경 · 참가를 할 수 없고, 차단당한 것은 알리지 않는다. 차단은 친구 화면에서 풀 수 있다.

#### Scenario: Blocked request
- **WHEN** 차단한 사람이 내 코드로 신청한다
- **THEN** 상대에게는 "친구 신청을 보냈어요" 가 보이고 나에게는 오지 않는다

### Requirement: Safe names
친구에게 보이는 이름은 금칙어가 있으면 "친구" 로 바꿔 보여야 한다(SHALL). 내 기기의 이름은 바꾸지 않는다.

#### Scenario: Bad word
- **WHEN** 금칙어가 든 이름의 마을을 구경한다
- **THEN** 이름 자리에 "친구" 가 보인다

### Requirement: Request limits
코드 신청은 1분에 5번까지여야 하고(SHALL), 받은 신청은 20개까지 쌓이며 30일이 지나면 사라진다.

#### Scenario: Too many tries
- **WHEN** 1분 안에 여섯 번째 신청을 보낸다
- **THEN** "잠시 뒤에 다시 해 주세요" 가 보인다
