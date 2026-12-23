using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>플레이 씬의 전체 화면 창을 캔버스 아래에 3줄로 펼쳐 켠다. 게임을 시작하면 스스로 제자리로 가고 꺼진다.</summary>
    public static class UiSpreadMenu {
        private const int Columns = 3;
        private const float StepX = 660f, StepY = 380f;   // 화면 640×360 에 틈 20

        private const string MobileMenu = "erth/모바일 조작 보기 (편집 화면)";
        private const string MobileKey = "erth.showMobileControls";

        [MenuItem(MobileMenu, false, 34)]
        public static void ToggleMobile() {
            EditorPrefs.SetBool(MobileKey, !EditorPrefs.GetBool(MobileKey));
            ApplyMobilePreview(SceneManager.GetActiveScene());
        }

        [MenuItem(MobileMenu, true)]
        private static bool CheckMobile() {
            Menu.SetChecked(MobileMenu, EditorPrefs.GetBool(MobileKey));
            return !Application.isPlaying;
        }

        /// <summary>편집 화면도 PC 처럼 보이게 모바일 조작은 꺼 둔다. 휴대폰에서는 게임이 실행할 때 스스로 켠다.</summary>
        public static void ApplyMobilePreview(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return;
            }
            bool show = EditorPrefs.GetBool(MobileKey);
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var touch in root.GetComponentsInChildren<TouchControls>(true)) {
                    var stick = touch.joystick == null ? null : touch.joystick.GetComponentInParent<Canvas>(true);
                    foreach (var canvas in new[] { touch.canvas, stick }) {
                        if (canvas != null && canvas.gameObject.activeSelf != show) {
                            canvas.gameObject.SetActive(show);
                            EditorSceneManager.MarkSceneDirty(scene);
                        }
                    }
                }
            }
        }

        [MenuItem("erth/UI 창 펼쳐 보기 (플레이 씬)", false, 33)]
        public static void Spread() {
            var screens = new List<GameObject>();
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var m in root.GetComponentsInChildren<Overlays>(true)) {
                    screens.AddRange(new[] { m.pause, m.settings, m.codex, m.clear, m.sleep, m.summary, m.bigGoal });
                }
                screens.AddRange(root.GetComponentsInChildren<WardrobeScreen>(true).Select(s => s.root));
                screens.AddRange(root.GetComponentsInChildren<LifeScreen>(true).Select(s => s.root));
            }
            screens.RemoveAll(s => s == null);
            if (screens.Count == 0) {
                EditorUtility.DisplayDialog("erth", "플레이 씬을 먼저 열어 주세요.", "X");
                return;
            }
            for (int i = 0; i < screens.Count; i++) {
                var r = (RectTransform)screens[i].transform;
                Undo.RecordObject(r, "UI 창 펼쳐 보기");
                Undo.RecordObject(screens[i], "UI 창 펼쳐 보기");
                screens[i].SetActive(true);
                r.anchoredPosition = new Vector2((i % Columns - 1) * StepX, -(i / Columns + 1) * StepY);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
