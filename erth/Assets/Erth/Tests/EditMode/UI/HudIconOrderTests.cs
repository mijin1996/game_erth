using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Erth.Tests.UI {
    /// <summary>오른쪽 위 아이콘 줄은 왼쪽부터 편지 → 목표(깃발) → 달력, 펼친 창은 줄 아래에서 열린다.</summary>
    public class HudIconOrderTests {
        // 오른쪽 위 기준(1,1) 사각형: 오른쪽 위 모서리에서 안쪽으로 잰 값
        private static Rect Box(RectTransform r) {
            var size = r.rect.size;
            return new Rect(r.anchoredPosition.x - r.pivot.x * size.x, r.anchoredPosition.y - r.pivot.y * size.y, size.x, size.y);
        }

        private static Hud OpenHud(out UnityEngine.SceneManagement.Scene scene) {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            var hud = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Hud>(true)).First();
            hud.EnsureGroups();   // 실행할 때처럼 달력 · 편지 · 목표를 같은 묶음 기준으로
            return hud;
        }

        [Test]
        public void 아이콘_줄은_왼쪽부터_편지_목표_달력이고_겹치지_않으며_두_번_해도_같다() {
            var hud = OpenHud(out var scene);
            try {
                hud.EnsureIconOrder();
                var mail = Box((RectTransform)hud.questButton.transform);
                var goal = Box((RectTransform)hud.objectiveButton.transform);
                var calendar = Box((RectTransform)hud.lvArrow.transform.parent);

                Assert.Less(mail.center.x, goal.center.x, "편지가 목표보다 왼쪽");
                Assert.Less(goal.center.x, calendar.center.x, "목표가 달력보다 왼쪽");
                Assert.IsFalse(mail.Overlaps(goal), "편지와 목표 겹침");
                Assert.IsFalse(goal.Overlaps(calendar), "목표와 달력 겹침");

                hud.EnsureIconOrder();
                Assert.AreEqual(mail, Box((RectTransform)hud.questButton.transform));
                Assert.AreEqual(calendar, Box((RectTransform)hud.lvArrow.transform.parent));
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 순서만_바뀌고_세_자리와_크기는_그대로다() {
            var hud = OpenHud(out var scene);
            try {
                var buttons = new[] { (RectTransform)hud.questButton.transform, (RectTransform)hud.objectiveButton.transform, (RectTransform)hud.lvArrow.transform.parent };
                var before = buttons.Select(b => Box(b).center.x).OrderBy(x => x).ToArray();
                var sizes = buttons.Select(b => b.sizeDelta).ToArray();

                hud.EnsureIconOrder();

                var after = buttons.Select(b => Box(b).center.x).OrderBy(x => x).ToArray();
                for (int i = 0; i < 3; i++) {
                    Assert.AreEqual(before[i], after[i], 0.001f);
                    Assert.AreEqual(sizes[i], buttons[i].sizeDelta);
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 펼친_창은_아이콘_줄_아래에서_열리고_좁은_캔버스에서도_안_잘린다() {
            var hud = OpenHud(out var scene);
            try {
                hud.EnsureIconOrder();
                var row = new[] { hud.questButton.transform, hud.objectiveButton.transform, hud.lvArrow.transform.parent }
                    .Select(t => Box((RectTransform)t)).ToArray();
                float rowBottom = row.Min(r => r.yMin);
                var panels = new[] { hud.lvPanel.transform, hud.requestBox.transform, hud.questTitle.transform.parent };
                foreach (RectTransform panel in panels) {
                    var box = Box(panel);
                    Assert.LessOrEqual(box.yMax, rowBottom + 0.01f, panel.name + " 가 아이콘 줄을 덮음");
                    Assert.GreaterOrEqual(box.xMin, -320f + 0.01f, panel.name + " 가 기준 화면 왼쪽 밖");   // 기준 폭 640 의 오른쪽 위 기준 최소값
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static RectTransform FlagOf(Hud hud) {
            return hud.objectiveButton.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .First(i => i.name == "Goal Icon" || i.name == "Flag").rectTransform;
        }

        [Test]
        public void 목표_깃발은_왼쪽을_보게_뒤집히고_자리_크기_순서는_그대로다() {
            var hud = OpenHud(out var scene);
            try {
                hud.EnsureIconOrder();
                var button = (RectTransform)hud.objectiveButton.transform;
                var boxBefore = Box(button);
                var flagBefore = FlagOf(hud);
                var posBefore = flagBefore.anchoredPosition;
                var sizeBefore = flagBefore.sizeDelta;

                hud.EnsureSmallMarks();

                var flag = FlagOf(hud);
                Assert.Less(flag.localScale.x, 0f, "깃발 그림이 좌우로 뒤집힘");
                Assert.Greater(flag.localScale.y, 0f);
                Assert.AreEqual(Mathf.Abs(flag.localScale.x), flag.localScale.y, 0.001f);
                Assert.AreEqual(posBefore, flag.anchoredPosition);
                Assert.AreEqual(sizeBefore, flag.sizeDelta);
                Assert.AreEqual(boxBefore, Box(button), "버튼 자리와 크기 그대로");
                Assert.AreEqual(1f, button.localScale.x, "버튼 자체(클릭 영역)는 뒤집지 않는다");
                Assert.Less(Box((RectTransform)hud.questButton.transform).center.x, boxBefore.center.x, "편지 → 목표 순서 그대로");

                hud.EnsureSmallMarks();
                Assert.Less(flag.localScale.x, 0f, "두 번 해도 다시 뒤집히지 않는다");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(1.5f, -1.5f)]
        [TestCase(-1.5f, -1.5f)]
        [TestCase(1f, -1f)]
        public void 깃발_뒤집기는_절댓값_기준이라_씬에서_이미_뒤집어_둬도_배율을_지키고_원상복귀하지_않는다(float sceneScale, float expectedX) {
            var hud = OpenHud(out var scene);
            try {
                FlagOf(hud).localScale = new Vector3(sceneScale, Mathf.Abs(sceneScale), Mathf.Abs(sceneScale));

                hud.EnsureSmallMarks();
                hud.EnsureSmallMarks();

                var scale = FlagOf(hud).localScale;
                Assert.AreEqual(expectedX, scale.x, 0.0001f);
                Assert.AreEqual(Mathf.Abs(expectedX), scale.y, 0.0001f);
                Assert.AreEqual(Mathf.Abs(expectedX), scale.z, 0.0001f);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
