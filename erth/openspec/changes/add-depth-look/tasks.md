## 1. 설정 (테스트 먼저)
- [x] 1.1 `GameSettings.DepthEffects` 기본 켜짐 · `With(depthEffects:)` · 저장소 `depth` 키 (없으면 켜짐)
- [x] 1.2 `Game.ApplySettings` 가 입체 효과를 `DepthLook` 에 전달

## 2. 계산 (테스트 먼저)
- [x] 2.1 `DepthMath`: 그림자 투명도 · 가로 늘임 · 밀림 · 윗면 띠 높이 · 비네트 세기 (낮밤 보간, 범위 자르기)

## 3. 화면
- [x] 3.1 `DepthLook` 씬 오브젝트 + 인스펙터 값 · 한 곳에서 갱신 (바뀔 때만)
- [x] 3.2 `FloorShadow` 를 물체 만드는 곳에 붙이기 (건물 · 나무 · 바위 · 주민 · 몬스터 · 채집 지점 · 장식)
- [x] 3.3 `TopLight` 윗면 띠 (건물 · 나무 · 바위 · 동굴)
- [x] 3.4 비네트 (URP Volume, 밤에 줄임)
- [x] 3.5 설정 창 '입체 효과' 줄
- [x] 3.6 `MissingPanelsMenu` 에 `Depth Look` 조각

## 4. 확인
- [x] 4.1 앞뒤 정렬(Y) 이 깨지지 않는지 렌더 확인
- [x] 4.2 가로 · 세로 렌더 전후 비교
- [x] 4.3 전체 EditMode 통과 (환경 실패 제외)
- [x] 4.4 명세를 `openspec/specs/`에 합침 (`README` 씬 구성에 `DepthLook` 있음)

## 남은 일
- 사용자 Play 확인 대기. 명세는 `openspec/specs/depth-look` 에 합침 (2026-12-28). 이 폴더는 Play 확인 전까지 남기며, 확인 뒤 `openspec archive add-depth-look --skip-specs -y`
