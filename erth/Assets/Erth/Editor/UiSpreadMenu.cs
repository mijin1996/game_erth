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
