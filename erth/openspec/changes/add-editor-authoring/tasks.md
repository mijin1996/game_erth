## 1. 씬 · 이름
- [x] 1.1 ▶ 는 Main 씬으로 시작 (`ProjectSetup.UseMainSceneForPlay`) + 테스트
- [x] 1.2 씬을 `Assets/Scenes/Main.unity` 로, 원본 에셋을 `Assets/Erth/SourceAssets` 에 복사
- [x] 1.3 `Game` · 시스템 자리 13개 · `PlayerSlot` 미리 배치, `Game.Add` · `UsePlayerSlots`
- [x] 1.4 `SceneNames` (하는 일 (클래스)) + 옛 이름 자동 변경, 클래스 이름 3종 변경

## 2. 맵 편집
- [x] 2.1 `MapLayout` 변환 + 테스트 (왕복 · 모서리 뒤집기 · 경계)
- [x] 2.2 `MapMarker` · `MapPreview` (보기용 그림 잠금 없음 · 저장 안 됨), 도감
- [x] 2.3 저장(버튼 · Ctrl+S · ▶) · 데이터 변경 시 표식 따라가기 · 바닥 PNG 다시 굽기
- [x] 2.4 나무 · 바위 씬 표식 → 게임이 그대로 사용 (`WorldView.PlacedNodes`)

## 3. 인스펙터
- [x] 3.1 `GameDataPanel` (데이터 편집기 창 · GameBootstrap 인스펙터 공유)
- [x] 3.2 `CameraRig` 인스펙터 값 (씬 카메라 값 덮어쓰지 않음)
- [x] 3.3 기기 설정 · UI 크기 (`TargetDevice`, `UiKit`)
- [x] 3.4 `ControlsGuide` 조작 익히기 (반투명 · 큰 키 하나씩 · 해 보면 ✓ · 마지막 모아 보기 · H 다시 보기)
- [x] 3.5 메뉴 erth → 문서 (OpenSpec)
- [x] 3.6 UI 테마(`UiTheme`: 둥근 도트 패널 · 코인색 버튼 · 웹과 같은 색) · 자원/무기 아이콘 · 대화 이름표 · 동그란 터치 버튼 · 갈무리 글꼴

## 4. 확인 (Unity)
- [ ] 4.1 컴파일 오류 0 · EditMode 테스트 전체 통과
- [ ] 4.2 Untitled 씬에서 ▶ → 타이틀
- [ ] 4.3 모닥불 표식 옮기고 ▶ → 그 자리에서 시작 / 나무 하나 지우고 ▶ → 게임에서도 없음
- [ ] 4.4 `1P 주인공` 자리 옮기고 새 게임 → 그 자리에서 시작
- [ ] 4.5 기기 = 휴대폰 · 태블릿, Game 창 2400x1080 · 4:3 → 터치 버튼 · UI 잘림 없음
- [ ] 4.6 `조작법 안내 (ControlsGuide)` > Show Every Time In Editor → 새 이야기 → 인트로 뒤 반투명 화면 · 큰 키 · 해 보면 ✓ 로 넘어감
- [ ] 4.6b ▶ → 타이틀 · HUD · 대화 · 건설 막대가 둥근 도트 + 갈무리 글꼴, `UiTheme` 색 바꾸면 반영
- [ ] 4.7 확인 끝나면 `openspec archive add-editor-authoring` 으로 specs 에 합치기
