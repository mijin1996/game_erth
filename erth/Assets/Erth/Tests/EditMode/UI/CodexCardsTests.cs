using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class CodexCardsTests {
        [Test]
        public void 수집_도감은_작물_요리_물고기_행사_기념_26칸이다() {
            var cards = CodexCards.Collection(0, 0);

            Assert.AreEqual(LivingService.CollectionSize + 4, cards.Count);
        }

        [Test]
        public void 아무것도_얻지_않으면_모든_칸이_자물쇠이고_조건이_한_줄_있다() {
            var cards = CodexCards.Collection(0, 0);

            foreach (var card in cards) {
                Assert.IsFalse(card.IsFound, card.Line);
                Assert.IsTrue(card.IsLocked, card.Line);
                Assert.IsEmpty(card.Title, "이름은 가린다");
                Assert.IsNotEmpty(card.Line);
                StringAssert.DoesNotContain("?", card.Line);
                StringAssert.DoesNotContain("아직", card.Line);
            }
        }

        [Test]
        public void 딸기를_얻으면_딸기_칸만_이름이_보인다() {
            var cards = CodexCards.Collection(1 << (int)ItemId.Strawberry, 0);

            var found = cards.Where(c => c.IsFound).ToList();
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(LifeService.NameOf(ItemId.Strawberry), found[0].Title);
            Assert.AreEqual(ItemId.Strawberry, found[0].Item);
        }

        [Test]
        public void 행사_기념은_계절_비트로_얻은_칸이_정해진다() {
            var cards = CodexCards.Collection(0, 1 << 2);

            var keepsakes = cards.Where(c => c.Item == null).ToList();
            Assert.AreEqual(4, keepsakes.Count);
            Assert.AreEqual(new[] { false, false, true, false }, keepsakes.Select(c => c.IsFound).ToArray());
            Assert.AreEqual(SeasonEventService.KeepsakeName(2), keepsakes[2].Title);
        }

        [Test]
        public void 모두_얻으면_전부_이름이_보인다() {
            var cards = CodexCards.Collection(int.MaxValue, 0xF);

            Assert.IsTrue(cards.All(c => c.IsFound));
        }

        [Test]
        public void 물고기_단서에는_계절과_낮_밤이_들어_있다() {
            var cards = CodexCards.Collection(0, 0);

            var night = cards.First(c => c.Item == LivingService.FishOf(0, true));
            StringAssert.Contains("밤", night.Line);
            StringAssert.Contains("봄", night.Line);
        }

        [Test]
        public void 바다_물고기_칸은_바다가_단서다() {
            var cards = CodexCards.Collection(0, 0);
            var sea = cards.First(c => c.Item == ItemId.Seafish);
            StringAssert.Contains("바다", sea.Line);
        }

        private static ElementSpec Element(string id, string spell, UnlockType type, int value) {
            return new ElementSpec(id, id, id, spell, SpellShape.Bolt, new[] { "#111111", "#222222", "#333333" }, 3, 4, 1f, 1f, 1f, 0f, 0f, type, value, "설명", "배웠다");
        }

        [Test]
        public void 못_연_속성_마법_칸은_이름을_가리고_자물쇠와_열리는_조건_한_줄만_보인다() {
            var elements = new[] { Element("fire", "불꽃", UnlockType.Page, 2), Element("wind", "바람", UnlockType.Stage, 0) };

            var cards = CodexCards.Elements(elements, new HashSet<string>(), i => "곰 아저씨네 빵 냄새");

            foreach (var card in cards) {
                Assert.IsTrue(card.IsLocked, card.Line);
                Assert.IsEmpty(card.Title, "이름은 가린다");
                StringAssert.DoesNotContain("아직", card.Title + card.Line);
                StringAssert.DoesNotContain("?", card.Title + card.Line);
            }
            Assert.AreEqual("'곰 아저씨네 빵 냄새' 완성 시", cards[0].Line);
            Assert.AreEqual("하루를 만나면", cards[1].Line);
        }

        [Test]
        public void 연_속성_마법_칸은_자물쇠가_없고_이름_설명_마나가_그대로다() {
            var cards = CodexCards.Elements(new[] { Element("fire", "불꽃", UnlockType.Page, 2) }, new HashSet<string> { "fire" }, i => "");

            Assert.IsFalse(cards[0].IsLocked);
            Assert.AreEqual("불꽃", cards[0].Title);
            Assert.AreEqual("설명 · 마나 3", cards[0].Line);
        }

        [Test]
        public void 못_찾은_조합_마법_칸은_이름만_가리고_재료는_그대로_보인다() {
            var combos = new[] { new ComboSpec("fire", "wind", "blaze", "불길", ComboShape.Burst, 5, 1f, 1f, 1, new[] { "#444444" }) };

            var cards = CodexCards.Combos(combos, id => id == "fire" ? "불꽃" : "바람", new HashSet<string>());
            var found = CodexCards.Combos(combos, id => id == "fire" ? "불꽃" : "바람", new HashSet<string> { "blaze" });

            Assert.IsTrue(cards[0].IsLocked);
            Assert.IsEmpty(cards[0].Title);
            Assert.AreEqual("불꽃 + 바람", cards[0].Line);
            Assert.IsFalse(found[0].IsLocked);
            Assert.AreEqual("불길", found[0].Title);
        }

        [Test]
        public void 수집_도감의_얻은_칸은_잠기지_않고_이름과_조건이_그대로다() {
            var cards = CodexCards.Collection(1 << (int)ItemId.Strawberry, 1);

            var strawberry = cards.First(c => c.Item == ItemId.Strawberry);
            Assert.IsFalse(strawberry.IsLocked);
            Assert.AreEqual(CodexCards.ClueOf(ItemId.Strawberry), strawberry.Line);
            Assert.IsFalse(cards.First(c => c.Item == null).IsLocked, "얻은 행사 기념(첫 계절)");
            Assert.AreEqual(cards.Count - 2, cards.Count(c => c.IsLocked), "얻은 두 칸만 열려 있다");
        }

        [Test]
        public void 수집_도감_격자는_칸_수로_폭과_높이를_틀_안에_딱_맞춘다() {
            var box = new UnityEngine.Rect(-302f, -314.7f, 604f, 235.5f);   // 구역 칸 (루트 기준, 위 가운데 원점)

            var fit = CodexGrid.FitTo(box, 26, 9);

            Assert.AreEqual(3, fit.Rows);
            Assert.LessOrEqual(fit.Width, box.width, "좌우로 삐져나오지 않는다");
            Assert.AreEqual(box.width - 2f * CodexGrid.Pad, fit.Width, 0.01f);
            float used = fit.Rows * fit.CardHeight + (fit.Rows - 1) * CodexGrid.GapSize;
            Assert.AreEqual(box.height - 2f * CodexGrid.Pad, used, 0.01f, "아래에 빈 띠가 남지 않는다");
            Assert.AreEqual(-box.yMax + CodexGrid.Pad, fit.Top, 0.01f, "윗줄은 구역 칸 안쪽 위에서 시작한다");
        }

        [Test]
        public void 잠긴_칸은_자물쇠와_글_묶음이_칸_안에서_수직_가운데다() {
            var lockSize = new Vector2(9f, 11f);
            foreach (float height in new[] { 40f, 52f, 70f }) {
                foreach (float lineHeight in new[] { 11f, 22f }) {
                    var stack = CodexGrid.LockedStack(height, lockSize, lineHeight);

                    float bottom = stack.LineTop + lineHeight;
                    Assert.AreEqual(height * 0.5f, (stack.LockTop + bottom) * 0.5f, 0.01f, $"묶음 가운데 = 칸 가운데 (높이 {height}, 글 {lineHeight})");
                    Assert.AreEqual(stack.LockTop + lockSize.y + CodexGrid.LockedGap, stack.LineTop, 0.01f, "글이 자물쇠 바로 아래");
                }
            }
        }

        [Test]
        public void 잠긴_칸의_자물쇠는_칸이_커도_같은_크기로_정중앙_묶음이다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var sizes = new System.Collections.Generic.List<Vector2>();
                foreach (var cell in new[] { new Vector2(140f, 110f), new Vector2(94f, 90f), new Vector2(60f, 44f) }) {
                    var card = (RectTransform)new GameObject("card", typeof(RectTransform)).transform;
                    card.SetParent(host.transform, false);
                    card.sizeDelta = cell;
                    var data = new CodexCard { Title = "?", Line = "히든을 만나면", IsLocked = true, HasIcon = true };
                    CodexGrid.Fill(card, data, cell.x, cell.y);

                    var icon = (RectTransform)card.Find(CodexGrid.LockIconName);
                    var text = (RectTransform)card.Find(CodexGrid.LockTextName);
                    sizes.Add(icon.sizeDelta);
                    float groupTop = -icon.anchoredPosition.y;
                    float groupBottom = -text.anchoredPosition.y + text.sizeDelta.y;
                    Assert.AreEqual(cell.y * 0.5f, (groupTop + groupBottom) * 0.5f, 0.6f, "묶음이 칸 수직 가운데 " + cell);
                    Assert.AreEqual(0f, icon.anchoredPosition.x, 0.001f, "자물쇠 수평 가운데");
                    Assert.AreEqual(-icon.anchoredPosition.y + icon.sizeDelta.y + CodexGrid.LockedGap, -text.anchoredPosition.y, 0.01f, "글이 자물쇠 바로 아래");
                }
                Assert.IsTrue(sizes.All(sz => sz == sizes[0]), "자물쇠 크기는 모든 칸에서 같다");
                Assert.LessOrEqual(sizes[0].y, 14f, "작은 크기");
            } finally {
                Object.DestroyImmediate(host);
            }
        }
    }
}
