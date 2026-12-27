using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.Setup {
    /// <summary>왼쪽 위 아이콘(깃발 · 편지 · 달력)은 위에 가로채는 UI 없이 눌려야 한다.</summary>
    public class HudIconClickTests {
        private static Graphic TopGraphic(Canvas canvas, Vector3 worldPoint) {
            Graphic top = null;
            foreach (var g in canvas.GetComponentsInChildren<Graphic>(false)) {   // 계층 순서 = 그리는 순서, 뒤에 있을수록 위
                if (!g.raycastTarget || !g.gameObject.activeInHierarchy || g.canvasRenderer.cull) {
                    continue;
                }
                var cg = g.GetComponentsInParent<CanvasGroup>(false);
                if (cg.Any(c => !c.blocksRaycasts)) {
                    continue;
                }
                var r = g.rectTransform;
                var local = r.InverseTransformPoint(worldPoint);
                if (r.rect.Contains(new Vector2(local.x, local.y))) {
                    top = g;
                }
            }
            return top;
        }

        [Test]
        public void 깃발_편지_달력_아이콘_위에_가로채는_UI가_없다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var hud = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<Hud>(true)).First(c => c != null);
                var canvas = hud.canvas;
                canvas.gameObject.SetActive(true);
                var calendar = hud.lvArrow.transform.parent.GetComponent<Button>();
                var buttons = new Dictionary<string, Button> { { "깃발", hud.objectiveButton }, { "편지", hud.questButton }, { "달력", calendar } };
                Canvas.ForceUpdateCanvases();

                foreach (var pair in buttons) {
                    Assert.IsNotNull(pair.Value, pair.Key + " 버튼이 씬에 없다");
                    var rect = (RectTransform)pair.Value.transform;
                    var corners = new Vector3[4];
                    rect.GetWorldCorners(corners);
                    var center = (corners[0] + corners[2]) / 2f;
                    var top = TopGraphic(canvas, center);
                    Assert.IsNotNull(top, pair.Key + " 누를 그림이 없다 (raycastTarget 꺼짐?)");
                    Assert.IsTrue(top.transform.IsChildOf(pair.Value.transform) || top.gameObject == pair.Value.gameObject,
                        pair.Key + " 위를 가로채는 UI: " + top.name + " ← " + top.transform.parent.name);
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 다른_캔버스의_켜진_그림이_HUD_아이콘_위를_덮지_않는다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var hud = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<Hud>(true)).First(c => c != null);
                var canvases = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas).ToList();
                var report = new System.Text.StringBuilder();
                foreach (var c in canvases) {
                    var gr = c.GetComponent<GraphicRaycaster>();
                    report.AppendLine($"{c.name} order={c.sortingOrder} active={c.gameObject.activeInHierarchy} enabled={c.enabled} mode={c.renderMode} raycaster={(gr != null ? gr.enabled.ToString() : "없음")}");
                }
                Assert.IsNotNull(hud.canvas.GetComponent<GraphicRaycaster>(), "HUD 캔버스에 GraphicRaycaster 가 없다\n" + report);
                Assert.IsTrue(hud.canvas.GetComponent<GraphicRaycaster>().enabled, "GraphicRaycaster 꺼짐\n" + report);
                Canvas.ForceUpdateCanvases();
                foreach (var button in new[] { hud.objectiveButton, hud.questButton }) {
                    var corners = new Vector3[4];
                    ((RectTransform)button.transform).GetWorldCorners(corners);
                    var center = (corners[0] + corners[2]) / 2f;
                    foreach (var c in canvases) {
                        if (c == hud.canvas.rootCanvas || !c.gameObject.activeInHierarchy || c.sortingOrder < hud.canvas.sortingOrder) {
                            continue;
                        }
                        foreach (var g in c.GetComponentsInChildren<Graphic>(false)) {
                            if (!g.raycastTarget || !g.gameObject.activeInHierarchy) {
                                continue;
                            }
                            var local = g.rectTransform.InverseTransformPoint(center);
                            Assert.IsFalse(g.rectTransform.rect.Contains(new Vector2(local.x, local.y)), $"{button.name} 위를 {c.name}(order {c.sortingOrder})의 {g.name} 이 덮는다\n{report}");
                        }
                    }
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 열린_창이_화면_왼쪽_밖에_있으면_다시_화면_안으로_붙인다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var hud = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<Hud>(true)).First(c => c != null);
                hud.canvas.gameObject.SetActive(true);
                Canvas.ForceUpdateCanvases();
                var panel = (RectTransform)hud.requestBox.transform;
                panel.gameObject.SetActive(true);
                var space = (RectTransform)hud.canvas.transform;
                panel.anchoredPosition += new Vector2(-space.rect.width, 0f);   // 눌러도 안 보이던 상태: 창이 왼쪽 밖
                var keep = typeof(Hud).GetMethod("KeepOpenPanelsOnScreen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                keep.Invoke(hud, null);

                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                var left = space.InverseTransformPoint(corners[0]).x;
                Assert.GreaterOrEqual(left, space.rect.xMin - 0.5f, "열린 창이 아직 화면 왼쪽 밖에 있다");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
