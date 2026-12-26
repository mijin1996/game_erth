using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class StoryBookLayoutTests {
        private static Rect Inner() {
            return new Rect(-StoryBookLayout.InnerSize * 0.5f, StoryBookLayout.InnerSize);
        }

        private static Rect Of(Vector2 pos, Vector2 size) {
            return new Rect(pos - size * 0.5f, size);
        }

        [Test]
        public void 창은_기준_화면_가운데에_들어간다() {
            var screen = new Rect(-PauseLayout.HalfWidth, -PauseLayout.HalfHeight, PauseLayout.HalfWidth * 2f, PauseLayout.HalfHeight * 2f);
            var window = new Rect(-StoryBookLayout.WindowSize * 0.5f, StoryBookLayout.WindowSize);

            Assert.IsTrue(screen.Contains(window.min) && screen.Contains(window.max));
            Assert.IsTrue(window.Contains(Inner().min) && window.Contains(Inner().max));
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(6)]
        public void 쪽_칸은_한_줄로_같은_폭이고_진행_구역_안에서_서로_겹치지_않는다(int count) {
            var cells = StoryBookLayout.PageCells(count);

            Assert.AreEqual(count, cells.Count);
            for (int i = 0; i < count; i++) {
                var a = Of(cells[i].pos, cells[i].size);
                Assert.AreEqual(cells[0].size, cells[i].size);
                Assert.IsTrue(Inner().Contains(a.min) && Inner().Contains(a.max), "칸 " + i);
                for (int j = i + 1; j < count; j++) {
                    Assert.IsFalse(a.Overlaps(Of(cells[j].pos, cells[j].size)), i + " 와 " + j);
                }
            }
            Assert.AreEqual(StoryBookLayout.ContentWidth, cells[count - 1].pos.x + cells[count - 1].size.x * 0.5f - (cells[0].pos.x - cells[0].size.x * 0.5f), 0.01f);
        }

        [Test]
        public void 능력치_칸은_다섯_개로_같은_폭이고_가운데를_채운다() {
            var cells = StoryBookLayout.StatCells();

            Assert.AreEqual(5, cells.Count);
            foreach (var c in cells) {
                Assert.AreEqual(cells[0].size, c.size);
                Assert.AreEqual(cells[0].pos.y, c.pos.y);
                Assert.IsTrue(Inner().Contains(Of(c.pos, c.size).min) && Inner().Contains(Of(c.pos, c.size).max));
            }
            Assert.AreEqual(-cells[0].pos.x, cells[4].pos.x, 0.01f);
        }

        [Test]
        public void 구역은_위에서_아래로_차례이고_서로_겹치지_않는다() {
            var rects = new[] {
                Of(StoryBookLayout.TitlePos, StoryBookLayout.TitleSize),
                Of(StoryBookLayout.ProgressLabelPos, StoryBookLayout.LabelSize),
                Of(StoryBookLayout.PageRowPos, StoryBookLayout.PageRowSize),
                Of(StoryBookLayout.ProgressBarPos, StoryBookLayout.BarSize),
                Of(StoryBookLayout.NowPos, StoryBookLayout.NowSize),
                Of(StoryBookLayout.StatRowPos, StoryBookLayout.StatRowSize),
                Of(StoryBookLayout.XpLabelPos, StoryBookLayout.LabelSize),
                Of(StoryBookLayout.XpBarPos, StoryBookLayout.BarSize),
                Of(StoryBookLayout.FooterPos, StoryBookLayout.FooterSize),
                Of(StoryBookLayout.ZonesPos, StoryBookLayout.FooterSize)
            };

            for (int i = 0; i < rects.Length; i++) {
                Assert.IsTrue(Inner().Contains(rects[i].min) && Inner().Contains(rects[i].max), "구역 " + i);
                if (i > 0) {
                    Assert.LessOrEqual(rects[i].yMax, rects[i - 1].yMin + 0.01f, "구역 " + i + " 가 앞 구역과 겹침");
                }
            }
        }

        [Test]
        public void 제목_권_바꾸기_닫기는_윗줄에서_서로_겹치지_않는다() {
            var title = Of(StoryBookLayout.TitlePos, StoryBookLayout.TitleSize);
            var swap = Of(StoryBookLayout.SwitchPos, StoryBookLayout.SwitchSize);
            var close = Of(StoryBookLayout.ClosePos, StoryBookLayout.CloseSize);

            foreach (var r in new[] { title, swap, close }) {
                Assert.IsTrue(Inner().Contains(r.min) && Inner().Contains(r.max));
                Assert.Greater(r.yMin, StoryBookLayout.DividerY);
            }
            Assert.IsFalse(title.Overlaps(swap));
            Assert.IsFalse(title.Overlaps(close));
            Assert.IsFalse(swap.Overlaps(close));
        }

        [TestCase(0, 4, 0f)]
        [TestCase(1, 4, 0.25f)]
        [TestCase(4, 4, 1f)]
        [TestCase(0, 0, 0f)]
        [TestCase(9, 4, 1f)]
        public void 진행_막대는_0에서_1_사이로_채운다(int done, int total, float fill) {
            Assert.AreEqual(fill, StoryBookLayout.Fill(done, total), 0.001f);
        }
    }
}
