using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class DailyRequestTests {
        private static bool StartKinds(RequestKind k) {
            return k == RequestKind.Wood || k == RequestKind.Stone || k == RequestKind.Purify || k == RequestKind.Graze;
        }

        [Test]
        public void 서로_다른_종류_세_개를_뽑는다() {
            var state = DailyRequestService.Roll(2, StartKinds);

            Assert.AreEqual(3, state.Slots.Count);
            Assert.AreEqual(3, state.Slots.Select(s => s.Kind).Distinct().Count());
            Assert.IsTrue(state.Slots.All(s => StartKinds(s.Kind)));
            Assert.AreEqual(2, state.Day);
        }

        [Test]
        public void 해금되지_않은_종류는_뽑히지_않는다() {
            for (int day = 1; day <= 40; day++) {
                var state = DailyRequestService.Roll(day, StartKinds);
                Assert.IsFalse(state.Slots.Any(s => s.Kind == RequestKind.Fish), "day " + day);
            }
        }

        [Test]
        public void 같은_날은_같은_결과다() {
            var a = DailyRequestService.Roll(5, StartKinds);
            var b = DailyRequestService.Roll(5, StartKinds);

            CollectionAssert.AreEqual(a.Slots.Select(s => s.Kind).ToList(), b.Slots.Select(s => s.Kind).ToList());
        }

        [Test]
        public void 날이_바뀌면_뽑는_것도_달라질_수_있다() {
            var seen = new HashSet<string>();
            for (int day = 1; day <= 20; day++) {
                seen.Add(string.Join(",", DailyRequestService.Roll(day, StartKinds).Slots.Select(s => s.Kind)));
            }
            Assert.Greater(seen.Count, 1);
        }

        [Test]
        public void 해금된_종류가_모자라면_있는_만큼만_뽑는다() {
            var state = DailyRequestService.Roll(1, k => k == RequestKind.Wood || k == RequestKind.Stone);

            Assert.AreEqual(2, state.Slots.Count);
        }

        [Test]
        public void 목표를_채우면_완료되고_골드를_준다() {
            var state = Single(RequestKind.Wood);

            var step = DailyRequestService.Advance(state, RequestKind.Wood, 9);
            Assert.IsFalse(step.State.Slots[0].IsDone);
            Assert.AreEqual(0, step.Gold);

            var done = DailyRequestService.Advance(step.State, RequestKind.Wood, 1);
            Assert.IsTrue(done.State.Slots[0].IsDone);
            Assert.AreEqual(8, done.Gold);
            CollectionAssert.AreEqual(new[] { RequestKind.Wood }, done.Completed.ToList());
        }

        [Test]
        public void 목표를_넘겨도_골드는_한_번만_준다() {
            var state = Single(RequestKind.Purify);

            var first = DailyRequestService.Advance(state, RequestKind.Purify, 99);
            var again = DailyRequestService.Advance(first.State, RequestKind.Purify, 5);

            Assert.AreEqual(15, first.State.Slots[0].Progress);
            Assert.AreEqual(12, first.Gold);
            Assert.AreEqual(0, again.Gold);
        }

        [Test]
        public void 다른_종류의_진행은_세지_않는다() {
            var state = Single(RequestKind.Wood);

            var step = DailyRequestService.Advance(state, RequestKind.Stone, 50);

            Assert.AreEqual(0, step.State.Slots[0].Progress);
        }

        [Test]
        public void 세_개를_모두_끝내면_보너스를_한_번만_준다() {
            var state = DailyRequestService.Roll(3, StartKinds);
            RequestProgress last = null;
            foreach (var slot in state.Slots) {
                last = DailyRequestService.Advance(state, slot.Kind, 100);
                state = last.State;
            }
            Assert.IsTrue(last.BonusEarned);
            Assert.IsTrue(state.BonusGiven);

            var again = DailyRequestService.Advance(state, state.Slots[0].Kind, 1);
            Assert.IsFalse(again.BonusEarned);
        }

        [Test]
        public void 두_개만_끝내면_보너스가_없다() {
            var state = DailyRequestService.Roll(3, StartKinds);

            var a = DailyRequestService.Advance(state, state.Slots[0].Kind, 100);
            var b = DailyRequestService.Advance(a.State, state.Slots[1].Kind, 100);

            Assert.IsFalse(b.BonusEarned);
        }

        private static DailyRequestState Single(RequestKind kind) {
            return new DailyRequestState(1, new List<RequestSlot> { new RequestSlot(kind, 0, false) }, false, false);
        }
    }
}
