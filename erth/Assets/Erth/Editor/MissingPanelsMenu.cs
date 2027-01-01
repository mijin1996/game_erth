using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 플레이 씬에 아직 없는 창(이야기책 · 경고 상자)을 씬에 만든다. 이미 있는 창은 건드리지 않고, 새 창은 펼쳐 둔 창들 맨 오른쪽에 놓는다.
    /// 열려 있는 씬을 고치므로 저장은 직접 하고, 되돌리려면 Ctrl+Z.
    /// </summary>
    public static class MissingPanelsMenu {
        private const string Menu = "erth/빠진 창 씬에 만들기 (플레이 씬)";

        [MenuItem(Menu, false, 37)]
        private static void Run() {
            var scene = SceneManager.GetActiveScene();
            bool changed = Create(scene);
            Debug.Log("[빠진 창] " + scene.name + " 씬 — " + (changed ? "새로 만들거나 고친 것이 있습니다 (Ctrl+S 로 저장)" : "새로 만들 것이 없었습니다 (이미 모두 있거나, 플레이 중이거나, 씬이 안 열려 있음)"));
        }

        public static bool Create(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return false;
            }
            UiKit.SetFont(UiAssets.LoadFont());   // 글꼴 없이 만든 창은 글자가 안 그려져 빈 창이 된다
            Overlays overlays = null;
            Hud hud = null;
            foreach (var root in scene.GetRootGameObjects()) {
                overlays = overlays != null ? overlays : root.GetComponentInChildren<Overlays>(true);
                hud = hud != null ? hud : root.GetComponentInChildren<Hud>(true);
            }
            bool changed = false;
            if (overlays != null && overlays.canvas != null) {
                changed |= PlaceStoryBook(overlays);
                changed |= overlays.EnsurePieces(overlays.canvas.transform);   // 먼저 조작 안내 줄 · 이웃 카드와 창 · 기록 탭 · 재능 창 같은 실행 때만 만들던 조각
                changed |= overlays.BakeLayouts();   // 끝 창 · 설정 창의 자리를 씬에 굽는다 (한 번 구우면 이후 열 때 덮어쓰지 않는다)
            }
            if (overlays != null && overlays.canvas != null && SceneServices.LoadConfig() is Result<GameConfig, ConfigFailure>.Success config
                && overlays.BakeHomeFrame(config.Data.Home, config.Data.Furniture)) {
                changed = true;   // 집 창 틀: 바닥 칸 · 모드 줄 · 가구 칸 · 쪽 바꾸기
            }
            if (hud != null && hud.EnsureRecordButton()) {
                changed = true;   // 화면 오른쪽 아래, 설정 버튼 바로 왼쪽 (이미 있으면 그대로)
            }
            foreach (var root in scene.GetRootGameObjects()) {
                var touch = root.GetComponentInChildren<TouchControls>(true);
                if (touch != null && touch.EnsureRecordButton()) {
                    changed = true;
                }
            }
            foreach (var root in scene.GetRootGameObjects()) {
                var bar = root.GetComponentInChildren<BuildBarView>(true);
                if (bar != null && SceneServices.LoadConfig() is Result<GameConfig, ConfigFailure>.Success ok
                    && (bar.EnsureToggle() | bar.EnsureMove() | bar.AddMissingSlots(ok.Data.Buildings) | bar.EnsureSlotParts() | bar.EnsurePopup())) {
                    EditorUtility.SetDirty(bar);   // 건설 막대의 접기 · 옮기기 · 빠진 칸 · 설명 창 · 옛 줄 숨김
                    changed = true;
                }
                var living = root.GetComponentInChildren<Erth.World.LivingWorld>(true);
                if (living != null && living.EnsurePieces()) {
                    changed = true;   // 연못 · 찌 · 물림 표시 · 손님
                }
            }
            changed |= BuildShopMenu.Create(scene) > 0;   // 건설 상점 창과 건설 버튼 — 이 메뉴 한 번이면 모든 창이 씬에 생긴다
            changed |= PlaceDepthLook(scene);   // 입체감: 그림자 · 윗면 띠 · 비네트 값 (인스펙터에서 고친다)
            if (hud != null && hud.canvas != null && hud.canvas.transform.Find("Warn") == null) {
                hud.EnsureWarn();
                changed = true;
            }
            changed |= PlaceVillagePieces(scene);   // 광장 게시판 · 비석 · 받침돌 · 동상, 편지 · 정산 · 게시판 · 비석 · 이름 창
            if (changed) {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return changed;
        }

        /// <summary>마을 인정 조각을 Game 아래에 만든다. 이미 있는 것은 그대로(위치 · 크기를 덮어쓰지 않는다). 새 창은 옆으로 펼쳐 둔다 — 실행 때 제자리로 돌아간다.</summary>
        public static bool PlaceVillagePieces(Scene scene) {
            // 편집 화면의 Game 오브젝트에는 Game 컴포넌트가 아직 없다 (▶ 할 때 붙는다) — 이름으로 찾는다
            Transform game = null;
            foreach (var root in scene.GetRootGameObjects()) {
                if (root.name == SceneNames.GameRoot) {
                    game = root.transform;
                    break;
                }
            }
            if (game == null || SceneServices.LoadConfig() is not Result<GameConfig, ConfigFailure>.Success ok) {
                Debug.LogWarning("[빠진 창] 마을 창을 만들 수 없습니다 — " + (game == null ? "씬에서 '" + SceneNames.GameRoot + "' 오브젝트를 찾지 못했습니다" : "설정(erth-data.json)을 읽지 못했습니다"));
                return false;
            }
            bool changed = false;
            var plaza = Child<Erth.World.PlazaWorld>(game, SceneNames.Plaza, ref changed);
            changed |= plaza.EnsurePieces(new Map(ok.Data.World).Fire);
            var screens = Child<VillageScreens>(game, SceneNames.Recognition, ref changed);
            bool isNew = screens.transform.Find(VillageScreens.CanvasName) == null;
            if (screens.EnsurePieces()) {
                changed = true;
                if (isNew) {
                    SpreadWindows(screens.transform.Find(VillageScreens.CanvasName));
                }
            }
            var forge = Child<ForgeScreen>(game, SceneNames.Forge, ref changed);
            bool isForgeNew = forge.transform.Find(ForgeScreen.CanvasName) == null;
            if (forge.EnsurePieces()) {
                changed = true;
                if (isForgeNew) {
                    SpreadWindows(forge.transform.Find(ForgeScreen.CanvasName));   // 대장간 창
                }
            }
            changed |= UiKit.FillMissingFonts(forge.transform) > 0;
            // 글꼴 없이 먼저 구워진 창도 고친다 (이미 정해진 글꼴은 그대로)
            if (UiKit.FillMissingFonts(screens.transform) > 0) {
                changed = true;
            }
            return changed;
        }

        private static T Child<T>(Transform parent, string name, ref bool changed) where T : Component {
            var found = parent.Find(name);
            if (found != null) {
                var have = found.GetComponent<T>();
                if (have != null) {
                    return have;
                }
                changed = true;
                return Undo.AddComponent<T>(found.gameObject);
            }
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, Menu);
            go.transform.SetParent(parent, false);
            changed = true;
            return go.AddComponent<T>();
        }

        // 창이 한 자리에 겹치지 않게 가로로 펼친다 (편집 화면에서 하나씩 보고 고치기 위해)
        private static void SpreadWindows(Transform canvas) {
            var placed = new List<Vector2>();
            foreach (RectTransform window in canvas) {
                window.anchoredPosition = PanelGrid.NextColumn(placed);
                placed.Add(window.anchoredPosition);
                window.gameObject.SetActive(true);
            }
        }

        /// <summary>씬에 "DepthLook" 오브젝트(입체 효과 값)를 Game 아래에 놓는다. 이미 있으면 값 그대로 두고 false.</summary>
        public static bool PlaceDepthLook(Scene scene) {
            foreach (var root in scene.GetRootGameObjects()) {
                if (root.name != SceneNames.GameRoot) {
                    continue;
                }
                if (root.transform.Find(SceneNames.DepthLook) != null) {
                    return false;
                }
                var go = new GameObject(SceneNames.DepthLook);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<Erth.World.DepthLook>();
                Undo.RegisterCreatedObjectUndo(go, Menu);
                return true;
            }
            return false;
        }

        private static bool PlaceStoryBook(Overlays overlays) {
            var canvasT = overlays.canvas.transform;
            if (canvasT.Find(StoryBookScreen.PanelName) != null) {
                return false;
            }
            var placed = new List<Vector2>();
            foreach (RectTransform child in canvasT) {
                if (child.name.EndsWith(" Panel")) {
                    placed.Add(child.anchoredPosition);
                }
            }
            var book = overlays.EnsureStoryBook(canvasT);
            var rect = (RectTransform)book.Root.transform;
            rect.anchoredPosition = PanelGrid.NextColumn(placed);
            book.Root.SetActive(true);   // 편집 화면에서 보이게 — 실행 때는 꺼진다
            Undo.RegisterCreatedObjectUndo(book.Root, Menu);
            return true;
        }
    }
}
