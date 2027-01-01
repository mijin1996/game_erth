using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 열려 있는 플레이 씬에 건설 상점 창 · 배치 확정 단추(Build Confirm) · 화면의 건설 버튼을 만든다. 이미 있는 것은 덮어쓰지 않는다 (위치 · 크기는 인스펙터에서 고친다).
    /// 씬에 남은 옛 건설 막대("Build Bar")는 지우지 않는다 — 이제 쓰이지 않고 실행 때 꺼진다. 직접 꺼 두거나 지워도 된다.
    /// 열려 있는 씬을 고치므로 저장은 직접 하고, 되돌리려면 Ctrl+Z.
    /// </summary>
    public static class BuildShopMenu {
        private const string Menu = "erth/건설 상점 씬에 만들기 (플레이 씬)";

        [MenuItem(Menu, false, 39)]
        private static void Run() {
            var scene = SceneManager.GetActiveScene();
            int count = Create(scene);
            Debug.Log("[건설 상점] " + scene.name + " 씬 — " + (count > 0 ? count + "곳을 만들었습니다 (Ctrl+S 로 저장)" : "만들 것이 없었습니다 (이미 있거나, 플레이 중이거나, 메뉴 · HUD 가 없는 씬)"));
        }

        public static int Create(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return 0;
            }
            UiKit.SetFont(UiAssets.LoadFont());   // 글꼴 없이 만든 창은 글자가 안 그려져 빈 창이 된다
            Overlays overlays = null;
            Hud hud = null;
            foreach (var root in scene.GetRootGameObjects()) {
                overlays = overlays != null ? overlays : root.GetComponentInChildren<Overlays>(true);
                hud = hud != null ? hud : root.GetComponentInChildren<Hud>(true);
            }
            int count = 0;
            if (overlays != null && overlays.canvas != null && overlays.canvas.transform.Find(BuildShopView.RootName) == null) {
                Undo.RegisterFullObjectHierarchyUndo(overlays.canvas.gameObject, Menu);
                overlays.EnsureBuildShop(overlays.canvas.transform);
                count++;
            }
            if (overlays != null && overlays.canvas != null && overlays.canvas.transform.Find(BuildConfirmView.RootName) == null) {
                Undo.RegisterFullObjectHierarchyUndo(overlays.canvas.gameObject, Menu);
                overlays.EnsureBuildConfirm(overlays.canvas.transform);   // 배치 모드의 ✓ 짓기 · ✗ 취소 단추
                count++;
            }
            if (hud != null && hud.canvas != null && hud.EnsureBuildButton()) {
                HudWood.SkinAll(hud, null);   // 새 둥근 버튼에 나무 틀을 입힌다 (이미 입힌 칸은 그대로)
                count++;
            }
            if (count > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return count;
        }
    }
}
