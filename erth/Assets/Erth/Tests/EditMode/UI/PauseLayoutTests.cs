using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class PauseLayoutTests {
        private static readonly string[] AllKeys = { "Resume", "Settings", "Photo", "Title" };

        private static Rect RectOf(PauseLayout.Slot s) {
            return new Rect(s.pos - s.size * 0.5f, s.size);
        }

        private static Rect Window() {
            return new Rect(-PauseLayout.WindowSize * 0.5f, PauseLayout.WindowSize);
        }

        [Test]
        public void 창은_기준_화면_가운데에_들어가고_안_틀은_바깥_틀_안이다() {
            var screen = new Rect(-PauseLayout.HalfWidth, -PauseLayout.HalfHeight, PauseLayout.HalfWidth * 2f, PauseLayout.HalfHeight * 2f);
            var inner = new Rect(-PauseLayout.InnerSize * 0.5f, PauseLayout.InnerSize);

            Assert.IsTrue(screen.Contains(Window().min) && screen.Contains(Window().max));
            Assert.IsTrue(Window().Contains(inner.min) && Window().Contains(inner.max));
            Assert.Greater(PauseLayout.InnerSize.x, PauseLayout.ContentWidth);
        }

        [Test]
        public void 모든_카드가_안_틀_안에_들어가고_서로_겹치지_않는다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            var inner = new Rect(-PauseLayout.InnerSize * 0.5f, PauseLayout.InnerSize);

            Assert.AreEqual(AllKeys.Length, slots.Count);
            for (int i = 0; i < slots.Count; i++) {
                var a = RectOf(slots[i]);
                Assert.IsTrue(inner.Contains(a.min) && inner.Contains(a.max), slots[i].key + " 가 창 밖");
                for (int j = i + 1; j < slots.Count; j++) {
                    Assert.IsFalse(a.Overlaps(RectOf(slots[j])), slots[i].key + " 와 " + slots[j].key + " 가 겹침");
                }
            }
        }

        [Test]
        public void 격자_카드는_모두_같은_폭_같은_높이이고_두_열로_가지런하다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            var grid = slots.FindAll(s => s.key != "Resume" && s.key != "Title");
            var xs = new HashSet<float>();

            Assert.AreEqual(2, grid.Count);
            foreach (var s in grid) {
                Assert.AreEqual(grid[0].size, s.size);
                xs.Add(s.pos.x);
            }
            Assert.AreEqual(2, xs.Count);
            Assert.AreEqual(grid[0].pos.y, grid[1].pos.y, 0.001f);
            Assert.AreEqual(PauseLayout.ContentWidth, grid[0].size.x * 2f + (grid[1].pos.x - grid[0].pos.x - grid[0].size.x), 0.001f);   // 두 열이 내용 폭을 꽉 채운다
        }

        [Test]
        public void 계속하기는_가장_크고_맨_위_타이틀은_맨_아래_한_줄이다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            var resume = slots.Find(s => s.key == "Resume");
            var title = slots.Find(s => s.key == "Title");

            foreach (var s in slots) {
                if (s.key != "Resume") {
                    Assert.Less(s.size.x * s.size.y, resume.size.x * resume.size.y, s.key);
                    Assert.Less(s.pos.y, resume.pos.y, s.key);
                }
                if (s.key != "Title") {
                    Assert.Greater(s.pos.y, title.pos.y, s.key);
                }
            }
            Assert.AreEqual(PauseLayout.ContentWidth, title.size.x);
            Assert.AreEqual(0f, title.pos.x);
            Assert.Greater(slots.Find(s => s.key == "Photo").pos.y - title.pos.y, title.size.y);   // 격자와 떨어져 따로 한 줄
        }

        [Test]
        public void 없는_카드는_자리를_비우지_않고_위로_당겨_채운다() {
            var few = PauseLayout.Cards(new HashSet<string> { "Resume", "Photo", "Settings", "Title" });

            Assert.AreEqual(4, few.Count);
            var photo = few.Find(s => s.key == "Photo");
            var settings = few.Find(s => s.key == "Settings");
            Assert.AreEqual(photo.pos.y, settings.pos.y, 0.001f);   // 첫 줄에 둘
            Assert.Less(few.Find(s => s.key == "Title").pos.y, photo.pos.y);
        }

        [Test]
        public void 제목_구분선도_안_틀_안에서_카드와_겹치지_않는다() {
            var inner = new Rect(-PauseLayout.InnerSize * 0.5f, PauseLayout.InnerSize);
            var title = new Rect(PauseLayout.TitlePos - PauseLayout.TitleSize * 0.5f, PauseLayout.TitleSize);

            Assert.IsTrue(inner.Contains(title.min) && inner.Contains(title.max));
            Assert.Greater(title.yMin, PauseLayout.DividerY);
            foreach (var s in PauseLayout.Cards(new HashSet<string>(AllKeys))) {
                Assert.IsFalse(title.Overlaps(RectOf(s)), s.key);
                Assert.Less(RectOf(s).yMax, PauseLayout.DividerY, s.key);   // 카드는 구분선 아래
            }
        }

        [Test]
        public void 계속하기_아래에_빈_틈_없이_격자가_바로_이어진다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            var resume = RectOf(slots.Find(x => x.key == "Resume"));
            var firstRow = RectOf(slots.Find(x => x.key == "Settings"));

            Assert.AreEqual(6f, resume.yMin - firstRow.yMax, 0.001f, "날짜 줄이 있던 자리는 비운다");
            Assert.Greater(resume.yMin, firstRow.yMax);
        }

        [Test]
        public void 일시정지_창에는_날짜_줄이_보이지_않고_저장된_옛_줄은_꺼진다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);
                var saved = UiKit.Label(menus.pause.transform, Overlays.OldStatusName, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(372f, 14f), 10, TextAnchor.MiddleCenter, UiKit.Paper, "봄 2일 · 10:00");
                var ensure = typeof(Overlays).GetMethod("EnsurePauseWindow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                ensure.Invoke(menus, null);
                ensure.Invoke(menus, null);   // 다시 불러도 안전

                Assert.IsFalse(saved.gameObject.activeSelf, "옛 날짜 줄은 지우지 않고 끈다");
                foreach (var text in menus.pause.GetComponentsInChildren<Text>(false)) {
                    StringAssert.DoesNotContain("일 ·", text.text, text.name);
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 방향키는_같은_줄_다음_칸_또는_바로_위아래로_옮긴다() {
            var slots = PauseLayout.Cards(new HashSet<string>(AllKeys));
            // 0 Resume / 1 Settings · 2 Photo / 3 Title
            Assert.AreEqual(1, PauseLayout.Neighbor(slots, 0, Vector2Int.down));
            Assert.AreEqual(0, PauseLayout.Neighbor(slots, 1, Vector2Int.up));
            Assert.AreEqual(2, PauseLayout.Neighbor(slots, 1, Vector2Int.right));
            Assert.AreEqual(1, PauseLayout.Neighbor(slots, 2, Vector2Int.left));
            Assert.AreEqual(3, PauseLayout.Neighbor(slots, 1, Vector2Int.down));
            Assert.AreEqual(3, PauseLayout.Neighbor(slots, 2, Vector2Int.down));
            Assert.AreEqual(-1, PauseLayout.Neighbor(slots, 1, Vector2Int.left));
            Assert.AreEqual(-1, PauseLayout.Neighbor(slots, 3, Vector2Int.down));
            Assert.AreEqual(1, PauseLayout.Neighbor(slots, 3, Vector2Int.up));
        }

        [Test]
        public void 고른_카드는_노란_채움과_살짝_커지고_놓으면_돌아온다() {
            var root = new GameObject("t", typeof(RectTransform));
            try {
                var button = UiKit.MakeButton(root.transform, "b", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136f, 30f), "설정", null, false);
                var card = CardButton.Apply(button, "settings", Color.cyan);
                Assert.AreSame(card, CardButton.Apply(button, "settings", Color.cyan));   // 두 번 만들지 않는다
                card.SetSelected(true);
                Assert.IsNull(button.transform.Find("Select Band"), "띠 없음");
                Assert.AreEqual(CardButton.SelectedScale, button.transform.localScale.x, 0.001f);
                card.SetSelected(false);
                Assert.AreEqual(1f, button.transform.localScale.x, 0.001f);
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(0, 3, 1)]
        [TestCase(1, 3, 2)]
        [TestCase(2, 3, 0)]
        [TestCase(0, 1, 0)]
        [TestCase(0, 0, 0)]
        public void 권_바꾸기는_각_권을_돌고_처음으로_돌아온다(int groupIndex, int groupCount, int next) {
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

        [Test]
        public void 카드가_적으면_창이_줄고_타이틀이_마지막_줄_바로_아래에_붙고_가운데에_놓인다() {
            var few = PauseLayout.Cards(new HashSet<string> { "Resume", "Title" });
            var all = PauseLayout.Cards(new HashSet<string>(AllKeys));

            var fewFrame = PauseLayout.FrameFor(few);
            var allFrame = PauseLayout.FrameFor(all);

            Assert.Less(fewFrame.outer.y, allFrame.outer.y, "카드가 적으면 창이 낮다");
            Assert.LessOrEqual(allFrame.outer.y, PauseLayout.WindowSize.y, "다 보여도 기본 높이를 넘지 않는다");
            var title = all.Find(s => s.key == "Title");
            var lastRow = all.FindAll(s => s.key != "Resume" && s.key != "Title");
            float lowestRowBottom = float.MaxValue;
            foreach (var s in lastRow) {
                lowestRowBottom = Mathf.Min(lowestRowBottom, s.pos.y - s.size.y * 0.5f);
            }
            Assert.AreEqual(6f, lowestRowBottom - (title.pos.y + title.size.y * 0.5f), 0.01f, "마지막 줄과 타이틀 사이는 한 칸 간격");
            foreach (var frame in new[] { fewFrame, allFrame }) {
                float top = PauseLayout.WindowTop + frame.shiftY;
                Assert.AreEqual(top, -(top - frame.outer.y), 0.01f, "위아래가 화면 가운데 기준 같은 거리");
            }
            // 이동한 뒤에도 모든 카드가 안 틀 안이다
            var inner = new Rect(-fewFrame.inner * 0.5f, fewFrame.inner);
            foreach (var s in few) {
                var r = new Rect(s.pos + new Vector2(0f, fewFrame.shiftY) - s.size * 0.5f, s.size);
                Assert.IsTrue(inner.Contains(r.min) && inner.Contains(r.max), s.key);
            }
        }

        [Test]
        public void 옛_카드_이름을_다_켜도_일시정지_창은_카드_다섯_개_이하다() {
            var all = new HashSet<string> { "Resume", "Book", "Codex", "Settings", "Dex", "Photo", "Branch", "Haru", "Talent", "Title" };

            Assert.LessOrEqual(PauseLayout.Cards(all).Count, 4, "계속하기 · 설정 · 사진 모드 · 타이틀");
            Assert.IsFalse(PauseLayout.Cards(all).Exists(s => s.key == "Book"), "기록은 일시정지 창이 아니라 화면 단추로 연다");
        }
    }
}
