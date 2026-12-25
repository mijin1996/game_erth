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

        [Test]
        public void 방향키는_같은_줄_다음_칸_또는_바로_위아래로_옮긴다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            // 0 Book · 1 Codex / 2 Settings · 3 Dex / 4 Photo · 5 Branch / 6 Haru / 7 Talent / 8 Title
            Assert.AreEqual(1, PauseLayout.Neighbor(slots, 0, Vector2Int.right));
            Assert.AreEqual(2, PauseLayout.Neighbor(slots, 0, Vector2Int.down));
            Assert.AreEqual(0, PauseLayout.Neighbor(slots, 2, Vector2Int.up));
            Assert.AreEqual(3, PauseLayout.Neighbor(slots, 1, Vector2Int.down));
            Assert.AreEqual(-1, PauseLayout.Neighbor(slots, 0, Vector2Int.left));
            Assert.AreEqual(-1, PauseLayout.Neighbor(slots, 8, Vector2Int.down));
            Assert.AreEqual(7, PauseLayout.Neighbor(slots, 8, Vector2Int.up));
        }

        [Test]
        public void 고른_카드는_금색_테두리와_살짝_커지고_놓으면_돌아온다() {
            var root = new GameObject("t", typeof(RectTransform));
            try {
                var button = UiKit.MakeButton(root.transform, "b", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136f, 30f), "설정", null, false);
                var card = CardButton.Apply(button, "settings", Color.cyan);
                Assert.AreSame(card, CardButton.Apply(button, "settings", Color.cyan));   // 두 번 만들지 않는다
                var frame = button.transform.Find("Select Frame").gameObject;

                Assert.IsFalse(frame.activeSelf);
                card.SetSelected(true);
                Assert.IsTrue(frame.activeSelf);
                Assert.AreEqual(CardButton.SelectedScale, button.transform.localScale.x, 0.001f);
                card.SetSelected(false);
                Assert.IsFalse(frame.activeSelf);
                Assert.AreEqual(1f, button.transform.localScale.x, 0.001f);
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 이야기_쪽은_카드가_되고_끝낸_쪽은_끝났다고_적힌다() {
            var cards = CodexCards.StoryPages(new[] {
                ("꽃밭 가꾸기", "꽃밭 3개 심기", true),
                ("마을 키우기", "집 짓기", false)
            });

            Assert.AreEqual(2, cards.Count);
            Assert.AreEqual("꽃밭 가꾸기", cards[0].Title);
            Assert.IsTrue(cards[0].IsFound);
            Assert.AreEqual("끝냈어요", cards[0].Line);
            Assert.IsFalse(cards[1].IsFound);
            Assert.AreEqual("집 짓기", cards[1].Line);
            Assert.IsFalse(cards[1].HasIcon);
        }

        [TestCase(0, 3, 1)]
        [TestCase(1, 3, 2)]
        [TestCase(2, 3, 3)]
        [TestCase(3, 3, 0)]
        [TestCase(0, 0, 0)]
        public void 이야기책_카드는_요약_다음_각_권을_돌고_다시_요약이다(int groupIndex, int groupCount, int next) {
            // 번호: 0 은 요약, 1~ 은 각 권 (groupCount 는 권 수, 요약 포함 안 함)
            Assert.AreEqual(next, PauseLayout.NextBookGroup(groupIndex, groupCount));
        }

        [Test]
        public void 선택지_칸은_못_쓰면_어두운_글자이고_쓰면_밝은_글자다() {
            var root = new GameObject("t", typeof(RectTransform));
            try {
                var button = UiKit.MakeButton(root.transform, "b", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 50f), "딸기잼\n딸기 0/2", null, false);
                CardButton.ApplyPlain(button);
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>();

                CardButton.SetUsable(button, false);
                var dim = label.color;
                CardButton.SetUsable(button, true);

                Assert.IsFalse(dim == label.color);
                Assert.IsTrue(button.interactable);
                Assert.IsNotNull(button.transform.Find("Select Frame"));
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 완성_창_기록은_값이_제목_이름이_설명인_일곱_장_카드다() {
            var cards = CodexCards.ClearStats(95, 12, 7, 3, 4, 20, 5, 6);

            Assert.AreEqual(7, cards.Count);
            Assert.AreEqual("95분", cards[0].Title);
            Assert.AreEqual("플레이 시간", cards[0].Line);
            Assert.AreEqual("5/6", cards[6].Title);
            Assert.AreEqual("발견한 조합", cards[6].Line);
            foreach (var c in cards) {
                Assert.IsTrue(c.IsFound);
                Assert.IsFalse(c.HasIcon);
            }
        }
    }
}
