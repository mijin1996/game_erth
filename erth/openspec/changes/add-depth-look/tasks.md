## 1. 설정 (테스트 먼저)
- [ ] 1.1 `GameSettings.DepthEffects` 기본 켜짐 · `With(depthEffects:)` · 저장소 `depth` 키 (없으면 켜짐)
- [ ] 1.2 `Game.ApplySettings` 가 입체 효과를 `DepthLook` 에 전달

## 2. 계산 (테스트 먼저)
- [ ] 2.1 `DepthMath`: 그림자 투명도 · 가로 늘임 · 밀림 · 윗면 띠 높이 · 비네트 세기 (낮밤 보간, 범위 자르기)

## 3. 화면
- [ ] 3.1 `DepthLook` 씬 오브젝트 + 인스펙터 값 · 한 곳에서 갱신 (바뀔 때만)
- [ ] 3.2 `FloorShadow` 를 물체 만드는 곳에 붙이기 (건물 · 나무 · 바위 · 주민 · 몬스터 · 채집 지점 · 장식)
- [ ] 3.3 `TopLight` 윗면 띠 (건물 · 나무 · 바위 · 폐허 · 동굴)
- [ ] 3.4 비네트 (URP Volume, 밤에 줄임)
- [ ] 3.5 설정 창 '입체 효과' 줄
- [ ] 3.6 `MissingPanelsMenu` 에 `Depth Look` 조각

## 4. 확인
- [ ] 4.1 앞뒤 정렬(Y) 이 깨지지 않는지 렌더 확인
- [ ] 4.2 가로 · 세로 렌더 전후 비교
- [ ] 4.3 전체 EditMode 통과 (환경 실패 제외)
- [ ] 4.4 끝나면 `openspec/specs/` 에 합치고 `README` 에 씬 구성 한 줄
