using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class PageTurnTests {
        [Test]
        public void 쪽_한_번_넘김은_여섯_장을_차례로_지나_0점22초_안에_끝난다() {
            var turn = new PageTurn();
            Assert.AreEqual(TurnBegin.Started, turn.Begin(false, PageTurn.PageSeconds));
            var seen = new System.Collections.Generic.List<int>();
            float time = 0f;
            while (turn.IsTurning) {
                seen.Add(turn.Frame);
                turn.Tick(0.01f);
                time += 0.01f;
                Assert.Less(time, PageTurn.PageSeconds + 0.02f, "끝나지 않는다");
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, new System.Collections.Generic.SortedSet<int>(seen));
            Assert.LessOrEqual(PageTurn.PageSeconds, 0.25f);
            Assert.AreEqual(-1, turn.Frame);
        }

        [Test]
        public void 내용은_쪽이_세워진_세번째와_네번째_장_사이에서_딱_한_번_바뀐다() {
            var turn = new PageTurn();
            turn.Begin(false, PageTurn.PageSeconds);
            int swaps = 0, swapFrame = -1;
            while (turn.IsTurning) {
                if (turn.Tick(0.005f)) {
                    swaps++;
                    swapFrame = turn.Frame;
                }
            }
            Assert.AreEqual(1, swaps);
            Assert.AreEqual(PageTurn.SwapFrame, swapFrame);
        }

        [Test]
        public void 넘기는_중에_또_넘기면_이어_붙고_내용은_지금_바로_바꾸라고_하며_바뀔_때는_알리지_않는다() {
            var turn = new PageTurn();
            turn.Begin(false, PageTurn.PageSeconds);
            turn.Tick(0.03f);
            Assert.AreEqual(TurnBegin.Joined, turn.Begin(false, PageTurn.PageSeconds));
            Assert.AreEqual(TurnBegin.Joined, turn.Begin(true, PageTurn.PageSeconds), "연타");
            Assert.IsTrue(turn.IsTurning, "넘기는 중에도 입력은 막히지 않고 넘김은 계속된다");
            bool isAnySwap = false;
            while (turn.IsTurning) {
                isAnySwap |= turn.Tick(0.01f);
            }
            Assert.IsFalse(isAnySwap, "이미 마지막 목적지를 보였으니 다시 바꾸지 않는다");
            Assert.AreEqual(TurnBegin.Started, turn.Begin(false, PageTurn.PageSeconds), "끝나면 새로 시작");
        }

        [Test]
        public void 길이가_0이면_바로_전환이고_큰_시간이_한_번에_와도_한_번만_바꾸고_끝난다() {
            var turn = new PageTurn();
            Assert.AreEqual(TurnBegin.Instant, turn.Begin(false, 0f));
            Assert.IsFalse(turn.IsTurning);
            turn.Begin(false, PageTurn.PageSeconds);
            Assert.IsTrue(turn.Tick(5f), "프레임이 크게 튀어도 내용은 바뀐다");
            Assert.IsFalse(turn.IsTurning);
            Assert.IsFalse(turn.Tick(1f));
        }

        [Test]
        public void 거꾸로_넘기면_같은_장을_반대_순서로_쓰고_탭_사이는_더_짧다() {
            var turn = new PageTurn();
            turn.Begin(false, PageTurn.PageSeconds);
            Assert.AreEqual(0, turn.SpriteIndex);
            turn.Cancel();
            turn.Begin(true, PageTurn.PageSeconds);
            Assert.AreEqual(PageTurn.FrameCount - 1, turn.SpriteIndex);
            Assert.Less(PageTurn.TabSeconds, PageTurn.PageSeconds);
            Assert.LessOrEqual(PageTurn.TabSeconds, 0.1f);
        }
    }
}
