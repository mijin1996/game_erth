using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class PauseLayoutTests {
        private static readonly string[] AllKeys = { "Book", "Codex", "Settings", "Dex", "Photo", "Branch", "Haru", "Talent", "Title" };

        private static Rect RectOf(PauseLayout.Slot s) {
            return new Rect(s.pos - s.size * 0.5f, s.size);
        }

        [Test]
        public void 모든_카드가_기준_화면_안에_들어가고_서로_겹치지_않는다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            var screen = new Rect(-PauseLayout.HalfWidth, -PauseLayout.HalfHeight, PauseLayout.HalfWidth * 2f, PauseLayout.HalfHeight * 2f);

            Assert.AreEqual(AllKeys.Length, slots.Count);
            for (int i = 0; i < slots.Count; i++) {
                var a = RectOf(slots[i]);
                Assert.IsTrue(screen.Contains(a.min) && screen.Contains(a.max), slots[i].key + " 가 화면 밖");
                for (int j = i + 1; j < slots.Count; j++) {
                    Assert.IsFalse(a.Overlaps(RectOf(slots[j])), slots[i].key + " 와 " + slots[j].key + " 가 겹침");
                }
            }
        }

        [Test]
        public void 없는_카드는_자리를_비우지_않고_위로_당겨_채운다() {
            var few = PauseLayout.Cards(new HashSet<string> { "Codex", "Settings", "Title" });

            Assert.AreEqual(3, few.Count);
            Assert.AreEqual(few[0].pos.y, few[1].pos.y, 0.001f);   // 첫 줄에 둘
            Assert.Less(few[2].pos.y, few[0].pos.y);
        }

        [Test]
        public void 카드_영역은_이야기_카드와_겹치지_않는다() {
            var book = new Rect(PauseLayout.BookCenter - PauseLayout.BookSize * 0.5f, PauseLayout.BookSize);

            foreach (var s in PauseLayout.Cards(new HashSet<string>(AllKeys))) {
                Assert.IsFalse(book.Overlaps(RectOf(s)), s.key);
            }
        }

        [Test]
        public void 이야기_요약은_지금_목표와_진행을_한눈에_보인다() {
            var text = PauseLayout.Summary(3, 8, "나무 10개 모으기", 42, 5, 2);

            StringAssert.Contains("3/8", text);
            StringAssert.Contains("나무 10개 모으기", text);
            StringAssert.Contains("42%", text);
        }

        [Test]
        public void 이야기를_다_마쳤으면_목표_줄_대신_끝을_알린다() {
            var text = PauseLayout.Summary(8, 8, "", 100, 0, 0);

            StringAssert.Contains("8/8", text);
            StringAssert.Contains("다 읽었어요", text);
        }
    }
}
