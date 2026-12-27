using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>씬에 놓은 창은 코드가 덮어쓰지 않고, 없는 창만 만든다 — 새 창은 펼쳐 둔 창 맨 오른쪽에 놓는다.</summary>
    public class MissingPanelsTests {
        [Test]
        public void 새_창은_펼쳐_둔_창의_맨_오른쪽_맨_윗줄에_놓인다() {
            var placed = new List<Vector2> { new Vector2(1045f, -781f), new Vector2(1816f, -399f), new Vector2(1056f, 0f), new Vector2(1813f, 0f), new Vector2(1039f, -1172f) };

            var next = PanelGrid.NextColumn(placed);

            Assert.AreEqual(1816f + (1816f - 1039f), next.x, 0.01f);
            Assert.AreEqual(0f, next.y);
        }

        [Test]
        public void 펼쳐_둔_창이_한_줄이거나_없어도_자리를_돌려준다() {
            Assert.AreEqual(Vector2.zero, PanelGrid.NextColumn(new List<Vector2>()));
            Assert.AreEqual(new Vector2(100f + PanelGrid.FallbackStep, -5f), PanelGrid.NextColumn(new List<Vector2> { new Vector2(100f, -5f) }));
        }

        private static StoryBookScreen BuildBook(Transform canvasT) {
            return StoryBookScreen.Build(canvasT, (parent, name, pos, size, text) => UiKit.MakeButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null, false));
        }

        [Test]
        public void 씬에_놓인_이야기책_창은_자리와_크기를_그대로_쓰고_두_번_만들지_않는다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var first = BuildBook(canvas.transform);
                var rect = (RectTransform)first.Root.transform;
                rect.anchoredPosition = new Vector2(2593f, 0f);
                var title = first.Root.transform.Find("Title").GetComponent<Text>();
                title.rectTransform.anchoredPosition = new Vector2(7f, 99f);
                title.fontSize = 21;

                var second = BuildBook(canvas.transform);

                Assert.AreSame(first.Root, second.Root);
                Assert.AreEqual(1, canvas.transform.childCount);
                Assert.AreEqual(new Vector2(2593f, 0f), ((RectTransform)second.Root.transform).anchoredPosition);
                Assert.AreEqual(new Vector2(7f, 99f), title.rectTransform.anchoredPosition);
                Assert.AreEqual(21, title.fontSize);
                Assert.IsFalse(second.Root.activeSelf, "실행 때는 꺼져 있다");
                Assert.IsNotNull(second.CloseButton);
                var view = new StoryBookView { groupName = "1권" };
                view.pages.Add(("첫 쪽", false));
                second.Show(view);   // 이름으로 이은 칸에 값이 채워진다
                Assert.AreEqual("이야기 진행  ·  1권", canvas.transform.Find("Story Book Panel/Progress Label").GetComponent<Text>().text);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        private static Transform Deep(Transform root, string name) {
            return root.GetComponentsInChildren<Transform>(true).First(c => c.name == name);
        }

        [Test]
        public void 이야기_칸에는_번호가_없고_이름만_보이며_끝낸_칸만_체크가_붙는다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var book = BuildBook(canvas.transform);
                var view = new StoryBookView { groupName = "숲의 이야기", canSwitch = true };
                view.pages.Add(("언덕 가득 꽃이 피었단다", true));
                view.pages.Add(("곰 아저씨네 빵 냄새", false));
                view.pages.Add(("밤하늘 반딧불이", false));

                book.Show(view);

                var row = canvas.transform.Find("Story Book Panel");
                foreach (var label in row.GetComponentsInChildren<Text>(true)) {
                    Assert.AreNotEqual("Number", label.name);
                    Assert.IsFalse(label.transform.parent.name.StartsWith("Page ") && label.text.Length == 1 && char.IsDigit(label.text[0]), "번호 글자");
                }
                var checks = row.GetComponentsInChildren<Text>(true).Where(t => t.name == "Check").ToList();
                Assert.AreEqual(1, checks.Count);
                Assert.AreEqual("Page 1", checks[0].transform.parent.name);
                Assert.IsTrue(row.GetComponentsInChildren<Text>(true).Any(t => t.name == "Name" && t.text == "곰 아저씨네 빵 냄새"));
                Assert.AreEqual("다른 이야기 ▶", book.SwitchButton.GetComponentInChildren<Text>().text);
                Assert.AreEqual("이야기", row.Find("Title").GetComponent<Text>().text);
                var now = row.GetComponentsInChildren<Transform>(true).First(c => c.name == "Now Card");
                Assert.AreEqual(0, now.Cast<Transform>().Count(c => c.name == "Edge" && c.gameObject.activeSelf), "지금 할 일 칸에 노란 테두리 없음");
                Assert.AreNotEqual(UiKit.SelectFill, now.GetComponent<Image>().color, "지금 할 일 칸은 어두운 카드 색");
                Assert.AreEqual(StoryBookScreen.NowLabelText, now.Find(StoryBookScreen.NowLabelName).GetComponent<Text>().text);
                Assert.AreEqual(Color.white, now.Find("Now Title").GetComponent<Text>().color);
                var page2 = Deep(row, "Page 2");
                Assert.AreEqual(UiKit.SelectFill, page2.GetComponent<Image>().color, "지금 이야기 칸은 노란 채움");
                Assert.AreEqual(1, page2.Cast<Transform>().Count(c => c.name == UiKit.SelectBandName), "아래 띠 하나");
                Assert.AreEqual(UiKit.SelectText, page2.Cast<Transform>().First(c => c.name == "Name").GetComponent<Text>().color);
                Assert.AreEqual(0, page2.Cast<Transform>().Count(c => c.name.Contains("Edge")), "테두리 없음");
                Assert.AreNotEqual(UiKit.SelectFill, Deep(row, "Page 1").GetComponent<Image>().color, "끝낸 칸은 노랑이 아니다");
                Assert.IsFalse(row.Find("Level Label").gameObject.activeSelf, "레벨 글은 숨김");
                Assert.IsFalse(row.Find("Xp Bar").gameObject.activeSelf, "XP 막대는 숨김");
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 씬에_놓은_경고_상자는_자리를_덮어쓰지_않는다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.EnsureWarn();
                var box = (RectTransform)canvas.transform.Find("Warn");
                box.anchoredPosition = new Vector2(-30f, 77f);

                hud.EnsureWarn();
                hud.EnsureWarn();

                Assert.AreEqual(1, canvas.transform.Cast<Transform>().Count(c => c.name == "Warn"));
                Assert.AreEqual(new Vector2(-30f, 77f), box.anchoredPosition);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
