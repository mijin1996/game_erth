using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>씬(하이어라키 · 인스펙터)에 놓인 HUD 값은 실행 때 코드가 덮어쓰지 않는다 — 코드는 없는 조각만 만든다.</summary>
    public class HudSceneValuesTests {
        private static RectTransform Rect(Component c) => (RectTransform)c.transform;

        private static RectTransform FlagIcon(Hud hud) {
            return hud.objectiveButton.GetComponentsInChildren<Image>(true).First(i => i.name == "Goal Icon" || i.name == "Flag").rectTransform;
        }

        [Test]
        public void 씬에서_바꾼_아이콘_자리_순서_깃발_배율은_Build_조각_정리_뒤에도_그대로다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                hud.EnsureGroups();

                // 사용자가 하이어라키에서 바꾼 값 (일부러 서로 다른 값 · 일부러 뒤집은 깃발)
                var calendar = Rect(hud.lvArrow.transform.parent);
                var parts = new[] { Rect(hud.questButton), Rect(hud.objectiveButton), calendar };
                var positions = new[] { new Vector2(-12f, -31f), new Vector2(-90f, -33f), new Vector2(-48f, -35f) };
                for (int i = 0; i < parts.Length; i++) {
                    parts[i].sizeDelta = new Vector2(20f, 20f);
                    parts[i].anchoredPosition = positions[i];
                }
                var flag = FlagIcon(hud);
                flag.localScale = new Vector3(-1.5f, 1.5f, 1.5f);
                flag.sizeDelta = new Vector2(17f, 13f);
                var siblings = parts.Select(p => p.parent.GetSiblingIndex()).ToArray();

                hud.EnsureParts();
                hud.EnsureParts();

                for (int i = 0; i < parts.Length; i++) {
                    Assert.AreEqual(positions[i], parts[i].anchoredPosition, parts[i].name + " 자리");
                    Assert.AreEqual(new Vector2(20f, 20f), parts[i].sizeDelta, parts[i].name + " 크기");
                    Assert.AreEqual(siblings[i], parts[i].parent.GetSiblingIndex(), parts[i].name + " 순서");
                }
                Assert.AreEqual(new Vector3(-1.5f, 1.5f, 1.5f), flag.localScale, "깃발 배율(뒤집기)");
                Assert.AreEqual(new Vector2(17f, 13f), flag.sizeDelta, "깃발 크기");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 양수_배율_깃발도_코드가_뒤집지_않는다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                hud.EnsureGroups();
                var flag = FlagIcon(hud);
                flag.localScale = new Vector3(1.5f, 1.5f, 1.5f);

                hud.EnsureParts();

                Assert.AreEqual(new Vector3(1.5f, 1.5f, 1.5f), flag.localScale);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
