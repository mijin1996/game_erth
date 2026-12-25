using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Erth.Tests.UI {
    /// <summary>NPC 와 말할 때 대화창이 화면 안에 보이는가 — 씬에 저장된 자리가 화면 밖이어도 열 때 제자리로 와야 한다.</summary>
    public class DialogueScreenTests {
        private static readonly Vector2Int[] Screens = {
            new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(800, 600),
            new Vector2Int(558, 589), new Vector2Int(1080, 1920), new Vector2Int(2400, 1080),
        };

        // Expand: 기준 해상도가 통째로 들어오는 배율 → 캔버스 크기 (가로 · 세로가 기준 이상)
        private static Vector2 CanvasSize(Vector2Int screen, Vector2 reference) {
            float scale = Mathf.Min(screen.x / reference.x, screen.y / reference.y);
            return new Vector2(screen.x / scale, screen.y / scale);
        }

        private static Rect PanelRect(RectTransform panel, Vector2 canvas) {
            var size = panel.rect.size;
            var origin = new Vector2(
                panel.anchorMin.x * canvas.x + panel.anchoredPosition.x - panel.pivot.x * size.x,
                panel.anchorMin.y * canvas.y + panel.anchoredPosition.y - panel.pivot.y * size.y);
            return new Rect(origin, size);
        }

        [Test]
        public void 플레이_씬에서_말을_걸면_대화창이_여러_해상도에서_화면_안에_들어온다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var box = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<DialogueBox>(true)).First();
                box.Build();

                box.Show(new List<DialogueLine> { new DialogueLine("보리", "안녕!") });

                var canvas = box.panel.GetComponentInParent<Canvas>(true);
                Assert.IsTrue(canvas.enabled, "캔버스 꺼짐");
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
                Assert.IsTrue(box.panel.gameObject.activeInHierarchy, "대화창 꺼짐");
                foreach (var screen in Screens) {
                    var size = CanvasSize(screen, new Vector2(640f, 360f));
                    var rect = PanelRect(box.panel, size);
                    Assert.GreaterOrEqual(rect.xMin, 0f, screen + " 왼쪽");
                    Assert.GreaterOrEqual(rect.yMin, 0f, screen + " 아래");
                    Assert.LessOrEqual(rect.xMax, size.x + 0.01f, screen + " 오른쪽");
                    Assert.LessOrEqual(rect.yMax, size.y + 0.01f, screen + " 위");
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
