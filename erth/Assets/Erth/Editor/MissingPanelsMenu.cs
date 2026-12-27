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
            Create(SceneManager.GetActiveScene());
        }

        public static bool Create(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return false;
            }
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
                    && (bar.EnsureToggle() | bar.EnsureMove() | bar.AddMissingSlots(ok.Data.Buildings))) {
                    EditorUtility.SetDirty(bar);   // 건설 막대의 접기 · 옮기기 · 빠진 칸
                    changed = true;
                }
                var living = root.GetComponentInChildren<Erth.World.LivingWorld>(true);
                if (living != null && living.EnsurePieces()) {
                    changed = true;   // 연못 · 찌 · 물림 표시 · 손님
                }
            }
            changed |= PlaceDepthLook(scene);   // 입체감: 그림자 · 윗면 띠 · 비네트 값 (인스펙터에서 고친다)
            if (hud != null && hud.canvas != null && hud.canvas.transform.Find("Warn") == null) {
                hud.EnsureWarn();
                changed = true;
            }
            if (changed) {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return changed;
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
