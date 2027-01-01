using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 열려 있는 플레이 씬의 상시 화면(HUD)에 나무 틀 그림을 입혀 씬에 굽는다.
    /// 위치 · 크기 · 켜짐은 그대로이고, 옛 어두운 상자 그림을 쓰는 칸에만 입힌다 (이미 입힌 칸 · 직접 바꾼 칸은 그대로, 다시 눌러도 같다).
    /// 열려 있는 씬을 고치므로 저장은 직접 하고, 되돌리려면 Ctrl+Z.
    /// </summary>
    public static class HudWoodMenu {
        private const string Menu = "erth/HUD 나무 틀 입히기 (플레이 씬)";

        [MenuItem(Menu, false, 38)]
        private static void Run() {
            var scene = SceneManager.GetActiveScene();
            int count = Skin(scene);
            Debug.Log("[HUD 나무 틀] " + scene.name + " 씬 — " + (count > 0 ? count + "곳에 입혔습니다 (Ctrl+S 로 저장)" : "입힐 곳이 없었습니다 (이미 입혔거나, 플레이 중이거나, HUD 가 없는 씬)"));
        }

        public static int Skin(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return 0;
            }
            UiKit.SetFont(UiAssets.LoadFont());   // 새로 만드는 리본 · 안내 바탕이 글꼴 없이 남지 않게
            Hud hud = null;
            BuildBarView bar = null;
            foreach (var root in scene.GetRootGameObjects()) {
                hud = hud != null ? hud : root.GetComponentInChildren<Hud>(true);
                bar = bar != null ? bar : root.GetComponentInChildren<BuildBarView>(true);
            }
            if (hud == null || hud.canvas == null) {
                return 0;
            }
            Undo.RegisterFullObjectHierarchyUndo(hud.canvas.gameObject, "HUD 나무 틀");
            int count = HudWood.SkinAll(hud, bar);
            if (count > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return count;
        }
    }
}
