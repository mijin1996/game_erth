using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class GoalListTests {
        private static readonly string[] None = new string[0];

        [Test]
        public void 끝낸_목표는_초록_체크_줄이고_지금_목표는_한_줄이다() {
            // Arrange · Act
            var lines = GoalList.Build(new[] { "할머니에게 말 걸기" }, "●○○○", "꽃밭 1개 심기\n<size=9>땅을 눌러 심어요</size>", None);
            // Assert
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual(GoalKind.Done, lines[0].Kind);
            Assert.AreEqual(GoalKind.Current, lines[1].Kind);
            Assert.AreEqual("꽃밭 1개 심기", lines[1].Title);
        }

        [Test]
        public void 지금_목표도_네모_줄이고_화살표가_없으며_진행_점과_힌트가_늘_보인다() {
            var current = GoalList.Build(None, "●○○○", "꽃밭 1개 심기\n<size=9>땅을 눌러 심어요</size>", None)[0];
            var text = GoalList.RowText(current);
            StringAssert.Contains("꽃밭 1개 심기", text);
            StringAssert.Contains("□", text);
            StringAssert.DoesNotContain("▸", text);
            StringAssert.DoesNotContain("▾", text);
            StringAssert.Contains("●○○○", text);
            StringAssert.Contains("땅을 눌러 심어요", text);
        }

        [Test]
        public void 끝낸_줄은_초록_체크이고_모든_체크는_같은_자리에_온다() {
            var lines = GoalList.Build(new[] { "집 짓기" }, "●○", "다음 목표", new[] { "남은 쪽" });
            Assert.AreEqual(UiKit.Good, GoalList.RowColor(lines[0].Kind));
            StringAssert.StartsWith("☑ ", GoalList.RowText(lines[0]));
            // 지금 · 남은 줄의 네모는 줄 맨 앞에 같은 크기로 온다
            StringAssert.StartsWith(GoalList.EmptyBox + " ", GoalList.RowText(lines[1]));
            StringAssert.StartsWith(GoalList.EmptyBox + " ", GoalList.RowText(lines[2]));
        }

        [Test]
        public void 끝낸_목표가_많으면_최근_몇_개만_두고_나머지는_한_줄로_센다() {
            var many = new[] { "a", "b", "c", "d", "e" };
            var lines = GoalList.Build(many, "t", "지금", None);
            Assert.AreEqual(GoalKind.More, lines[0].Kind);
            StringAssert.Contains("2", lines[0].Title);
            Assert.AreEqual("c", lines[1].Title);
            Assert.AreEqual(1 + GoalList.MaxDoneShown + 1, lines.Count);
        }

        [Test]
        public void 남은_이야기_쪽은_흐린_네모_줄이다() {
            var lines = GoalList.Build(None, "숲의 이야기 1/4", "하루 집 짓기", new[] { "숲의 문", "마지막 쪽" });
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual(GoalKind.Upcoming, lines[2].Kind);
            StringAssert.Contains("□", GoalList.RowText(lines[2]));
        }

        [Test]
        public void 높이는_줄_수만큼_늘고_위_제목_띠를_더한다() {
            Assert.AreEqual(GoalList.HeadHeight + GoalList.BottomPad, GoalList.PanelHeight(new float[0]), 0.001f);
            Assert.AreEqual(GoalList.HeadHeight + 30f + GoalList.BottomPad, GoalList.PanelHeight(new[] { 10f, 20f }), 0.001f);
        }
    }
}
