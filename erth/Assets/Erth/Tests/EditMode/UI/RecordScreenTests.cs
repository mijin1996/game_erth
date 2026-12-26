using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class RecordScreenTests {
        private static Button MakeTab(Transform parent, string name, Vector2 pos, Vector2 size, string text) {
            return UiKit.MakeButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null, false);
        }

        [Test]
        public void 탭_줄은_네_칸을_이름_순서대로_만들고_다시_만들어도_씬_것을_그대로_쓴다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var tabs = RecordTabs.Build(canvas.transform, MakeTab);
                tabs.Tabs[0].GetComponent<RectTransform>().anchoredPosition = new Vector2(5f, 7f);   // 씬에서 옮긴 값

                var again = RecordTabs.Build(canvas.transform, MakeTab);

                Assert.AreEqual(RecordLayout.TabCount, again.Tabs.Length);
                Assert.AreEqual(1, canvas.transform.Cast<Transform>().Count(c => c.name == RecordTabs.StripName), "줄을 두 번 만들지 않는다");
                Assert.AreSame(tabs.Tabs[0], again.Tabs[0]);
                Assert.AreEqual(new Vector2(5f, 7f), ((RectTransform)again.Tabs[0].transform).anchoredPosition, "씬 값을 덮지 않는다");
                for (int i = 0; i < again.Tabs.Length; i++) {
                    StringAssert.Contains(RecordLayout.TabNames[i], again.Tabs[i].name);
                }
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 탭_줄을_보이면_고른_탭만_밝고_맨_앞에_온다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var tabs = RecordTabs.Build(canvas.transform, MakeTab);
                new GameObject("later", typeof(RectTransform)).transform.SetParent(canvas.transform, false);

                tabs.Show(RecordTab.Collection);

                Assert.IsTrue(tabs.IsShown);
                Assert.AreEqual(canvas.transform.childCount - 1, tabs.Strip.GetSiblingIndex());
                var colors = tabs.Tabs.Select(t => t.image.color).ToArray();
                Assert.AreEqual(1, colors.Count(c => c == colors[(int)RecordTab.Collection]), "고른 탭 하나만 다른 색");
                tabs.Hide();
                Assert.IsFalse(tabs.IsShown);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 재능_칸은_주력_없음과_재능_다섯이고_주력인_칸에_표시가_붙는다() {
            var state = GrowthState.None;
            var focused = state.WithFocus((int)TalentId.Bow);

            Assert.AreEqual(0, TalentScreen.FocusCell(state));
            Assert.AreEqual((int)TalentId.Bow + 1, TalentScreen.FocusCell(focused));
            StringAssert.Contains("✓", TalentScreen.CellText(state, 0));
            StringAssert.DoesNotContain("✓", TalentScreen.CellText(focused, 0));
            StringAssert.Contains("궁술", TalentScreen.CellText(focused, (int)TalentId.Bow + 1));
            StringAssert.Contains("주력", TalentScreen.CellText(focused, (int)TalentId.Bow + 1));
            StringAssert.DoesNotContain("주력", TalentScreen.CellText(focused, (int)TalentId.Sword + 1));
            Assert.AreEqual("주력 없음  ✓", TalentScreen.CellText(state, 0));
        }

        [Test]
        public void 재능_탭에는_레벨_줄이_없고_주력_안내만_있다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = TalentScreen.Build(canvas.transform, MakeTab);

                screen.Show(GrowthState.None);

                Assert.AreEqual("주력으로 고른 재능은 경험을 2배로 받아요", screen.Summary.text);
                StringAssert.DoesNotContain("XP", screen.Summary.text);
                StringAssert.DoesNotContain("레벨", screen.Summary.text);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 재능_창은_여섯_칸을_만들고_글을_채우며_위아래가_이어진다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = TalentScreen.Build(canvas.transform, MakeTab);
                var state = GrowthState.None;

                screen.Show(state);

                Assert.AreEqual(GrowthState.TalentCount + 1, screen.Cells.Length);
                Assert.IsTrue(screen.IsOpen);
                Assert.AreSame(screen.Cells[1], screen.Cells[0].navigation.selectOnDown);
                Assert.AreSame(screen.Cells[screen.Cells.Length - 1], screen.Cells[0].navigation.selectOnUp, "맨 위에서 위로 가면 맨 아래");
                StringAssert.Contains("검술", screen.Cells[1].GetComponentInChildren<Text>().text);
                screen.Hide();
                Assert.IsFalse(screen.IsOpen);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 재능_칸은_일시정지_카드가_아니라_기록_창_탭에_있다() {
            Assert.AreEqual("재능", RecordLayout.TabNames[(int)RecordTab.Talent]);
        }

        [Test]
        public void 탭_단추는_줄_안에_있고_줄은_이야기_창_아래_끝보다_낮다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var tabs = RecordTabs.Build(canvas.transform, MakeTab);
                var strip = tabs.Strip;
                foreach (var tab in tabs.Tabs) {
                    var r = (RectTransform)tab.transform;
                    Assert.GreaterOrEqual(r.anchoredPosition.y - r.sizeDelta.y * 0.5f, -strip.sizeDelta.y * 0.5f - 0.01f, "줄 아래로 나가지 않는다");
                    Assert.LessOrEqual(r.anchoredPosition.y + r.sizeDelta.y * 0.5f, strip.sizeDelta.y * 0.5f + 0.01f, "줄 위로 나가지 않는다");
                }
                float storyBottomFromScreenBottom = 180f - StoryBookLayout.WindowSize.y * 0.5f;
                Assert.Less(RecordLayout.StripBottom + RecordLayout.TabHeight, storyBottomFromScreenBottom, "이야기 창 테두리와 겹치지 않는다");
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
