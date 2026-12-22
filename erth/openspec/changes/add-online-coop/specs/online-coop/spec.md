## ADDED Requirements

### Requirement: Three ways to play
게임은 혼자, 키보드 하나로 둘이(PC만), 온라인 친구와 둘이의 세 방식을 지원해야 한다(SHALL). 타이틀 메뉴는 `혼자 하기` · `둘이 하기 (키보드 하나)` · `친구와 하기` · `이어 하기` · `끝내기` 다. 방 코드 참가는 `친구와 하기` 안에 있다. 혼자와 키보드 2인은 인터넷 없이 동작해야 한다(SHALL).

#### Scenario: No internet
- **WHEN** 인터넷 없이 `혼자 하기` 를 누른다
- **THEN** 접속 안내 없이 게임이 시작된다

#### Scenario: Phone title
- **WHEN** 휴대폰에서 타이틀을 연다
- **THEN** `둘이 하기 (키보드 하나)` 는 보이지 않는다

### Requirement: Invite a friend
혼자 플레이 중 일시정지 메뉴의 `친구 초대` 를 누르면 6자리 방 코드가 보여야 하고(SHALL), 방은 방장이 게임을 끝내거나 `초대 닫기` 를 누를 때까지 열려 있다. 인원은 방장 포함 2명이다.

#### Scenario: Open a room
- **WHEN** 방장이 `친구 초대` 를 누른다
- **THEN** 6자리 코드가 보이고 친구가 들어올 때까지 AI 하루와 계속 플레이한다

#### Scenario: Invite without internet
- **WHEN** 인터넷 없이 `친구 초대` 를 누른다
- **THEN** "인터넷 연결을 확인해 주세요" 가 보이고 혼자 하기는 계속된다

### Requirement: Join with a code
친구는 `친구와 하기` 의 `방 코드 입력` 에서 코드를 넣고, 캐릭터 만들기에서 자기 이름 · 외형을 정한 뒤 들어가야 한다(SHALL). 들어가지 못하면 이유를 보여 주고 타이틀에 남는다.

#### Scenario: Join
- **WHEN** 올바른 코드를 입력하고 `시작!` 을 누른다
- **THEN** 방장의 마을에서 2P 자리의 AI 하루 대신 친구의 캐릭터가 나타난다

#### Scenario: Cannot join
- **WHEN** 코드가 틀리거나, 방이 가득 찼거나, 두 게임의 버전이 다르다
- **THEN** "방을 찾을 수 없어요" · "방이 가득 찼어요" · "게임을 같은 버전으로 맞춰 주세요" 중 해당하는 글이 보인다

### Requirement: Own screen and keys
각자 화면은 자기 캐릭터를 따라가야 하고(SHALL), 방장과 친구 모두 1P 키(W A S D · Space · X · C · V)를 쓴다. 자기 캐릭터는 연결이 느려도 자기 화면에서 바로 움직여야 한다(SHALL).

#### Scenario: Far apart
- **WHEN** 방장은 마을에 있고 친구는 동굴로 간다
- **THEN** 두 화면은 각자의 캐릭터를 따라간다

### Requirement: Shared village of the host
자원 · 건물 · 이야기 · 시간은 방장의 것 하나를 함께 써야 한다(SHALL). 친구도 채집 · 전투 · 건설 · 강화를 할 수 있다. 마을 저장은 방장 기기에만 한다. 친구 기기의 저장은 도움 보상 말고는 바뀌지 않는다(SHALL).

#### Scenario: Friend builds
- **WHEN** 친구가 집을 짓는다
- **THEN** 두 화면에 집이 보이고 방장의 자원이 줄며 방장의 저장에 남는다

#### Scenario: Friend's own save
- **WHEN** 친구가 방에서 나와 자기 게임을 `이어 하기` 한다
- **THEN** 방에 들어가기 전의 자기 마을에 도움 보상만 더해져 있다

### Requirement: Story and menus while online
이야기 대화는 방장만 시작하고 넘기며(SHALL), 대화 중에는 두 사람 모두 같은 대사를 보고 게임이 멈춘다. 일시정지 · 도감 · 설정은 연 사람의 화면에만 열리고 게임은 멈추지 않는다(SHALL).

#### Scenario: Host talks
- **WHEN** 방장이 할머니에게 말을 건다
- **THEN** 친구 화면에도 같은 대사가 보이고 `Next` · `Skip` 은 방장에게만 있다

#### Scenario: Friend opens menu
- **WHEN** 친구가 일시정지를 연다
- **THEN** 방장은 계속 움직일 수 있다

### Requirement: Leaving and disconnecting
10초 동안 응답이 없으면 끊긴 것으로 봐야 한다(SHALL). 친구가 나가거나 끊기면 그 자리에서 AI 하루가 이어받고 방은 열려 있다. 방장이 나가거나 끊기면 친구는 안내를 보고 타이틀로 돌아간다(SHALL).

#### Scenario: Friend leaves
- **WHEN** 친구의 인터넷이 끊긴다
- **THEN** 방장에게 "친구가 나갔어요" 가 보이고 AI 하루가 이어받으며, 같은 코드로 다시 들어올 수 있다

#### Scenario: Host leaves
- **WHEN** 방장이 게임을 끈다
- **THEN** 친구에게 "방장이 나갔어요" 가 보이고 타이틀로 돌아간다

### Requirement: Helper reward
친구가 방에서 직접 모은 나무 · 돌 · 골드의 20%(소수점 버림)를 방에서 나올 때 친구 자신의 저장에 더해야 한다(SHALL). 자원마다 하루(기기 날짜) 30까지다. 방장의 자원은 줄지 않는다. 끊겨서 나가도 그때까지의 보상을 받는다. 친구에게 저장이 없으면 새 게임을 시작할 때 받는다.

#### Scenario: Reward on leave
- **WHEN** 친구가 나무 57개를 모으고 방에서 나온다
- **THEN** 친구의 저장에 나무 11개가 더해지고 "도움 보상: 나무 11" 이 보인다

#### Scenario: Daily limit
- **WHEN** 오늘 이미 나무 25개를 받은 친구가 100개를 더 모으고 나온다
- **THEN** 나무 5개만 더해진다

### Requirement: Join from the friend list
친구 관계인 방장이 방을 열면 친구 목록에 `함께하기` 가 보여야 하고(SHALL), 누르면 코드 입력 없이 들어간다. 코드 입력으로 들어가는 방법은 그대로다.

#### Scenario: Join a friend
- **WHEN** 친구 목록에서 `함께하기` 를 누른다
- **THEN** 캐릭터 만들기를 거쳐 그 친구의 방에 들어간다

### Requirement: Safety
방 코드를 아는 사람과 친구만 들어와야 하고(SHALL), 채팅은 두지 않는다. 상대에게 보이는 것은 8자 이내 이름과 캐릭터 외형뿐이다. 방장은 일시정지에서 친구를 내보낼 수 있어야 한다(SHALL).

#### Scenario: Kick
- **WHEN** 방장이 `친구 내보내기` 를 누르고 한 번 더 확인한다
- **THEN** 친구는 타이틀로 돌아가고 방 코드는 새로 바뀐다
