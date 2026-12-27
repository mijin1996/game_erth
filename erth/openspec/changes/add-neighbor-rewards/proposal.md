## 왜
주민과 친해져도 받는 것이 없고(호감 30 · 80 보상 없음), 12명 중 2권 바다에는 수 한 명뿐이다. 주민과의 관계 성장과 보상은 다시 찾아오게 하는 핵심이다 (묶음 E).

## 무엇을
- **호감 30 · 80 보상**: 30 이상이면 그 주민이 좋아하는 것을 3개 답례로 준다(한 번). 80 이상이면 그 주민 전용 가구 1종을 내 가구에 준다(한 번). 받으려면 그 주민에게 말을 건다(받을 수 있으면 대화가 보상 대사로 먼저 나온다)
- **전용 가구 12종**: 주민마다 1종(`furniture` 의 `giftOf`). 만들 수 없고 호감 80 보상으로만 얻는다. 집의 가구 고르기 2쪽(`선물`)에 나온다
- **주민 12번째**: 소라(거북, 나루터지기, 2권 바다, 은어, 여름 15일). 바다에 닿은 뒤부터 바다 땅 왼쪽에서 만난다
- **이웃 창**: 카드에 호감 막대(10 · 40 · 80 눈금)와 보상 두 칸(답례 · 가구)을 `받음` · `받을 수 있음` · `N에서`로 보인다. 못 만난 주민은 자물쇠 + 만나는 곳 한 줄(소라 포함)
- **저장**: 주민마다 받은 보상 표시 2칸. 칸이 없는 옛 저장은 아직 안 받음 (호감이 이미 높으면 말을 걸 때 받는다)

## 범위 밖
단계별 이야기 한 편 · 단짝 의상(제품 명세 6.4) · 주민 일과 · 가구 도감.

## Impact
- 명세: neighbors (보상 · 12번째 주민), home-furniture (선물 가구)
- 코드: Domain(`Neighbors` · `NeighborService` · `Furniture` · `HomeService`), Data(`GameDataMapper` · `SaveMapper` · DTO), Presentation(`Game.Neighbors` · `Game.Regions` · `FriendCards` · `FriendsScreen` · `HomeScreen` · `FurnitureArt` · `RegionView`)
- 저장: `friends[].thanksGot` · `furnitureGot` 추가, v2 호환
- 데이터: `erth-data.json` 과 웹 `DEFAULT_DATA` — `neighbors` 에 소라, `furniture` 에 선물 가구 12종, 바다 지역 `npcs`
- 그림: `npc_sora_0/1` · `portrait_sora`
