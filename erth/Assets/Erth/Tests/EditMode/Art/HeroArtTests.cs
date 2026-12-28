using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public sealed class HeroArtTests {
        private const int MinColorGap = 60;
        private static readonly Color32 Ink = Pal.Ink;

        [Test]
        public void 배경색은_어떤_피부_머리_옷_색과도_헷갈리지_않는다() {
            var spec = TestConfig.Load().Look;
            var colors = new List<string>(spec.Skins);
            colors.AddRange(spec.HairColors);
            colors.AddRange(spec.TopColors);

            foreach (var hex in colors) {
                foreach (Color32 back in new Color32[] { Erth.EditorTools.FlowScenesStep.Sky, Erth.EditorTools.FlowScenesStep.Grass }) {
                    var c = Pal.Hex(hex);
                    int gap = Mathf.Abs(c.r - back.r) + Mathf.Abs(c.g - back.g) + Mathf.Abs(c.b - back.b);
                    Assert.Greater(gap, MinColorGap, $"{hex} 가 배경색과 비슷함");
                }
            }
        }

        [Test]
        public void 뒷모습은_눈이_없고_머리색이_뒤통수를_덮는다() {
            var spec = TestConfig.Load().Look;
            var hair = Pal.Hex(spec.HairColors[Look.Default.HairColor]);

            var back = HeroArt.Build(Look.Default, spec).Back.Idle[0];

            Assert.AreEqual(hair, At(back, 10, 16));
            Assert.AreEqual(hair, At(back, 13, 16));
            Assert.AreNotEqual(Ink, At(back, 10, 16));
        }

        [Test]
        public void 뒷모습은_앞모습과_다른_그림이고_공격_구르기_쓰러짐은_옆모습을_같이_쓴다() {
            var f = HeroArt.Build(Look.Default, TestConfig.Load().Look);

            Assert.AreNotSame(f.Front, f.Back);
            Assert.AreNotSame(f.Front.Idle[0], f.Back.Idle[0]);
            Assert.AreEqual(f.Front.Idle.Length, f.Back.Idle.Length);
            Assert.AreEqual(f.Front.Walk.Length, f.Back.Walk.Length);
            Assert.AreSame(f.Attack, f.Back.Attack);
            Assert.AreSame(f.Roll, f.Back.Roll);
            Assert.AreSame(f.Down, f.Back.Down);
        }

        [Test]
        public void 위를_보며_서기_걷기_점프할_때만_뒷모습이다() {
            Assert.IsTrue(HeroArt.ShowsBack(HeroPose.Idle, Vector2.up));
            Assert.IsTrue(HeroArt.ShowsBack(HeroPose.Walk, new Vector2(0.3f, 0.9f)));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Idle, Vector2.down));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Idle, Vector2.right));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Walk, new Vector2(1f, 1f).normalized));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Attack, Vector2.up));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Roll, Vector2.up));
            Assert.IsFalse(HeroArt.ShowsBack(HeroPose.Down, Vector2.up));
        }

        // 부품 그림 한 장(15칸 × 2줄)에서 앞모습 줄의 첫 칸 (x, y) 색
        private static Color32 FrontIdlePart(string name, int x, int y) {
            var sheet = HeroParts.Draw(name);
            return sheet.Pixels[(sheet.Height - 1 - (HeroParts.CellHeight + y)) * sheet.Width + x];
        }

        [Test]
        public void 반바지는_바지가_세_줄이고_맨다리는_한_줄이다() {
            const int legX = 9, top = 26;   // 왼쪽 다리, 서 있을 때 첫 줄 (BaseY + 1)

            for (int y = top; y < top + 3; y++) {
                Assert.AreEqual(HeroParts.PantsMark, FrontIdlePart("legs_1", legX, y), $"바지 {y}");
            }
            Assert.AreEqual(HeroParts.SkinMark, FrontIdlePart("legs_1", legX, top + 3), "맨다리");
        }

        [Test]
        public void 치마는_바지색_네_줄이고_세로_주름이_있다() {
            const int row = 28;   // BaseY + 3

            Assert.AreEqual(HeroParts.PantsMark, FrontIdlePart("legs_2", 7, row));
            Assert.AreEqual(HeroParts.PantsMark, FrontIdlePart("legs_2", 16, row));
            Assert.AreNotEqual(HeroParts.PantsMark, FrontIdlePart("legs_2", 6, row), "치마는 퍼지지 않는다");
            Assert.AreEqual(HeroParts.PantsFoldMark, FrontIdlePart("legs_2", 9, row), "주름");
            Assert.AreEqual(HeroParts.SkinMark, FrontIdlePart("legs_2", 9, row + 1), "치마 아래 맨다리");
        }

        [Test]
        public void 앞모습은_두_눈이_보인다() {
            var front = HeroArt.Build(Look.Default, TestConfig.Load().Look).Front.Idle[0];

            Assert.AreEqual(Ink, At(front, 10, 16));
            Assert.AreEqual(Ink, At(front, 13, 16));
        }

        [Test]
        public void 앞모습이_없는_동작은_옆모습을_쓴다() {
            var f = HeroArt.Build(Look.Default, TestConfig.Load().Look);

            Assert.AreNotSame(f, f.Front);
            Assert.AreSame(f.Attack, f.Front.Attack);
            Assert.AreSame(f.Roll, f.Front.Roll);
            Assert.AreSame(f.Down, f.Front.Down);
        }

        [Test]
        public void 아래를_보며_서거나_걸으면_앞모습이다() {
            Assert.IsTrue(HeroArt.ShowsFront(HeroPose.Idle, Vector2.down));
            Assert.IsTrue(HeroArt.ShowsFront(HeroPose.Walk, new Vector2(0.3f, -0.9f)));
        }

        [Test]
        public void 옆이나_위를_보거나_공격하면_옆모습이다() {
            Assert.IsFalse(HeroArt.ShowsFront(HeroPose.Idle, Vector2.right));
            Assert.IsFalse(HeroArt.ShowsFront(HeroPose.Idle, Vector2.up));
            Assert.IsFalse(HeroArt.ShowsFront(HeroPose.Walk, new Vector2(1f, -1f).normalized));
            Assert.IsFalse(HeroArt.ShowsFront(HeroPose.Attack, Vector2.down));
        }

        [Test]
        public void 눈은_선택마다_모양이_다르다() {
            var cfg = TestConfig.Load().Look;
            var round = HeroArt.Build(Look.Default.With(LookPart.Eyes, 0), cfg).Front.Idle[0];
            var smile = HeroArt.Build(Look.Default.With(LookPart.Eyes, 1), cfg).Front.Idle[0];
            var sleepy = HeroArt.Build(Look.Default.With(LookPart.Eyes, 2), cfg).Front.Idle[0];

            foreach (var (x, y) in new[] { (10, 16), (10, 17), (13, 16), (13, 17) }) {
                Assert.AreEqual(Ink, At(round, x, y), $"동글 길쭉눈 ({x},{y})");
            }
            Assert.AreNotEqual(Ink, At(round, 9, 16));
            Assert.AreNotEqual(Ink, At(round, 10, 18));
            foreach (var (x, y) in new[] { (8, 17), (9, 16), (10, 17), (13, 17), (14, 16), (15, 17) }) {
                Assert.AreEqual(Ink, At(smile, x, y), $"웃음 ^ ({x},{y})");
            }
            foreach (var (x, y) in new[] { (9, 17), (10, 17), (13, 17), (14, 17) }) {
                Assert.AreEqual(Ink, At(sleepy, x, y), $"졸림 가로선 ({x},{y})");
            }
            Assert.AreNotEqual(Ink, At(sleepy, 10, 16));
        }

        [Test]
        public void 얼굴에_입이_없다() {
            foreach (int style in new[] { 0, 1, 2 }) {
                var f = HeroArt.Build(Look.Default.With(LookPart.Eyes, style), TestConfig.Load().Look).Front.Idle[0];

                foreach (int x in new[] { 10, 11, 12, 13 }) {
                    Assert.AreEqual(At(f, 8, 19), At(f, x, 19), $"입 자리 {x} 눈 {style}");
                }
            }
        }

        [Test]
        public void 옆모습에서_내린_팔은_몸_밖으로_나오지_않는다() {
            var f = HeroArt.Build(Look.Default, TestConfig.Load().Look);

            var c = At(f.Idle[0], 17, 23);

            Assert.IsTrue(c.a == 0 || c.Equals(Ink), "몸 앞에 팔이 튀어나옴");
        }

        [Test]
        public void 캐릭터_부품_그림이_프로젝트_파일로_있다() {
            Assert.IsNotEmpty(HeroParts.Names);
            foreach (var name in HeroParts.Names) {
                FileAssert.Exists($"Assets/Erth/Resources/Art/hero/{name}.png");
            }
        }

        [Test]
        public void 부품_그림을_바꾸면_캐릭터가_바뀐다() {
            var red = new Color32(255, 0, 0, 255);
            Color32[] OnlyHat(string name) {
                var sheet = new Color32[360 * 64];
                if (name == "hat_1") {
                    sheet[63 * 360] = red;   // 옆모습 첫 칸의 왼쪽 위
                }
                return sheet;
            }

            var f = HeroArt.Build(Look.Default.With(LookPart.Hat, 1), TestConfig.Load().Look, OnlyHat);

            Assert.AreEqual(red, At(f.Idle[0], 0, 0));
        }

        [Test]
        public void 쓰러진_모습은_고른_차림_그대로_누워_있다() {
            var crowned = Look.Default.With(LookPart.Hat, 4);

            var down = HeroArt.Build(crowned, TestConfig.Load().Look).Down[0];

            var tex = down.texture;
            var px = tex.GetPixels32();
            int minX = tex.width, maxX = 0, minY = tex.height, maxY = 0;
            bool hasCrown = false;
            for (int i = 0; i < px.Length; i++) {
                if (px[i].a == 0) {
                    continue;
                }
                hasCrown |= px[i].Equals(Pal.Gold);
                minX = Mathf.Min(minX, i % tex.width);
                maxX = Mathf.Max(maxX, i % tex.width);
                minY = Mathf.Min(minY, i / tex.width);
                maxY = Mathf.Max(maxY, i / tex.width);
            }
            Assert.IsTrue(hasCrown, "쓴 모자가 안 보임");
            Assert.Greater(maxX - minX, maxY - minY, "누운 모양이 아님");
        }

        [Test]
        public void 모닥불_그림에는_눈이_없다() {
            for (int i = 0; i < 3; i++) {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(System.IO.File.ReadAllBytes($"Assets/Erth/Resources/Art/fire_{i}.png"));
                CollectionAssert.DoesNotContain(tex.GetPixels32(), Ink, "fire_" + i);
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void 합친_몸_둘레에_짙은_테두리가_한_줄_있다() {
            var f = HeroArt.Build(Look.Default, TestConfig.Load().Look);

            foreach (var sprite in new[] { f.Idle[0], f.Front.Idle[0], f.Back.Idle[0] }) {
                var edge = Edge(sprite);

                Assert.AreEqual(255, edge.a, "테두리가 있어야 함");
                Assert.Less(edge.r + edge.g + edge.b, 300, "테두리는 짙은 색");
            }
            Assert.AreEqual(0, At(f.Front.Idle[0], 0, 0).a, "먼 구석은 비어 있다");
        }

        // 몸 맨 왼쪽 불투명 칸의 바로 왼쪽 (테두리 칸)
        private static Color32 Edge(Sprite s) {
            for (int y = 0; y < s.texture.height; y++) {
                for (int x = 1; x < s.texture.width; x++) {
                    var c = At(s, x, y);
                    if (c.a == 255 && !(c.r + c.g + c.b < 300)) {
                        return At(s, x - 1, y);
                    }
                }
            }
            return default;
        }

        private static Color32 At(Sprite s, int x, int yFromTop) {
            return s.texture.GetPixel(x, s.texture.height - 1 - yFromTop);
        }
    }
}
