using NUnit.Framework;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Tests.Art {
    public class FileArtTests {
        [TearDown]
        public void Restore() {
            SpriteStore.PreferFiles = true;
            SpriteStore.Clear();
        }

        [Test]
        public void 연결한_그림_이름은_모두_Resources_Art에_있다() {
            // Arrange · Act · Assert
            foreach (var key in FileArt.Keys) {
                Assert.IsNotNull(Resources.Load<Sprite>(SpriteStore.Folder + "/" + key), key + " 그림이 없다");
            }
        }

        [Test]
        public void 그림_이름은_겹치지_않는다() {
            Assert.AreEqual(FileArt.Keys.Count, new System.Collections.Generic.HashSet<string>(FileArt.Keys).Count);
        }

        [Test]
        public void 파일을_쓰지_않는_상태에서는_그림이_없다고_알려_준다() {
            // Arrange
            SpriteStore.PreferFiles = false;
            // Act · Assert
            Assert.IsNull(FileArt.Stall());
            Assert.IsNull(FileArt.ZoneStake());
        }

        [Test]
        public void 기념품은_계절마다_다른_그림이다() {
            // Arrange · Act
            var names = new System.Collections.Generic.HashSet<string>();
            for (int season = 0; season < 4; season++) {
                names.Add(FileArt.Souvenir(season).name);
            }
            // Assert
            Assert.AreEqual(4, names.Count);
        }

        [Test]
        public void 계절_번호가_범위_밖이면_그림이_없다() {
            Assert.IsNull(FileArt.Souvenir(-1));
            Assert.IsNull(FileArt.Souvenir(4));
        }
    
        [Test]
        public void 재능_아이콘은_재능마다_다른_그림이다() {
            // Arrange · Act
            var names = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < GrowthState.TalentCount; i++) {
                names.Add(FileArt.Talent((TalentId)i).name);
            }
            // Assert
            Assert.AreEqual(GrowthState.TalentCount, names.Count);
        }

        [Test]
        public void 재능_번호가_범위_밖이면_그림이_없다() {
            Assert.IsNull(FileArt.Talent((TalentId)(-1)));
            Assert.IsNull(FileArt.Talent((TalentId)GrowthState.TalentCount));
        }

        [TestCase("spear")]
        [TestCase("staff")]
        public void 창과_지팡이는_손그림_파일을_쓴다(string id) {
            // Arrange
            var file = Resources.Load<Sprite>(SpriteStore.Folder + "/weapon_" + id);
            // Act
            var used = HeroArt.WeaponIdle(id);
            // Assert
            Assert.IsNotNull(file, "weapon_" + id + " 그림이 없다");
            Assert.AreSame(file, used);
        }

        [Test]
        public void 창과_지팡이_파일이_없으면_코드로_그린다() {
            // Arrange
            SpriteStore.PreferFiles = false;
            // Act
            var drawn = HeroArt.WeaponIdle("spear");
            // Assert
            Assert.IsNotNull(drawn);
        }
    
        [Test]
        public void 사계절_모자는_계절마다_다른_그림이다() {
            // Arrange · Act
            var names = new System.Collections.Generic.HashSet<string>();
            for (int season = 0; season < 4; season++) {
                names.Add(FileArt.SeasonHat(season).name);
            }
            // Assert
            Assert.AreEqual(4, names.Count);
            Assert.IsNull(FileArt.SeasonHat(4));
        }

        [Test]
        public void 말풍선과_케이크_그림이_있다() {
            Assert.IsNotNull(FileArt.TalkBubble());
            Assert.IsNotNull(FileArt.Cake());
        }

        [Test]
        public void 말풍선_그림이_없으면_원래_표시를_쓴다() {
            // Arrange
            SpriteStore.PreferFiles = false;
            // Act · Assert
            Assert.IsNull(FileArt.TalkBubble());
            Assert.IsNotNull(Erth.Story.Npc.MarkerSprite());
        }
    
        [Test]
        public void 번개_그림은_길이만_늘리고_폭은_정해진_배수로_둔다() {
            // Arrange: 8x16 도트 = 0.5 x 1 칸
            var size = new Vector2(0.5f, 1f);
            // Act
            var scale = Erth.Combat.SeaStrikes.StretchScale(size, 9f, 2f);
            // Assert
            Assert.AreEqual(2f, scale.x, 0.0001f);
            Assert.AreEqual(9f, scale.y, 0.0001f);
        }

        [Test]
        public void 번개_예고와_번개_그림이_있고_서로_다르다() {
            Assert.IsNotNull(FileArt.LightningWarn());
            Assert.IsNotNull(FileArt.Lightning());
            Assert.AreNotSame(FileArt.LightningWarn(), FileArt.Lightning());
        }

        [Test]
        public void 쌍단검_손그림과_수의_초상화_그림이_있다() {
            Assert.IsNotNull(Resources.Load<Sprite>(SpriteStore.Folder + "/weapon_dagger"));
            Assert.IsNotNull(FileArt.Portrait("sue"));
        }
    
        [Test]
        public void 파도_그림을_세로로_이어_붙이는_개수는_띠_높이를_덮는다() {
            // Arrange: 띠 높이 12칸, 그림 높이 0.75칸(12도트)
            // Act
            int rows = Erth.Combat.SeaStrikes.WaveRowCount(12f, 0.75f);
            // Assert
            Assert.AreEqual(16, rows);
            Assert.GreaterOrEqual(rows * 0.75f, 12f);
        }

        [Test]
        public void 파도_그림_높이가_0이면_한_줄만_이어_붙인다() {
            Assert.AreEqual(1, Erth.Combat.SeaStrikes.WaveRowCount(12f, 0f));
        }

        [Test]
        public void 파도_그림이_있다() {
            Assert.IsNotNull(FileArt.Wave());
        }
    
        [Test]
        public void 물_탄은_두_모양이_있고_종류가_없으면_그림이_없다() {
            Assert.IsNotNull(FileArt.Bullet("water", 0));
            Assert.IsNotNull(FileArt.Bullet("water", 1));
            Assert.AreNotSame(FileArt.Bullet("water", 0), FileArt.Bullet("water", 1));
            Assert.IsNull(FileArt.Bullet("", 0));
            Assert.IsNull(FileArt.Bullet("없는종류", 0));
        }

        [Test]
        public void 파도_거북만_물_탄을_쏜다() {
            // Arrange
            var config = TestConfig.Load();
            // Act · Assert
            foreach (var enemy in config.Enemies) {
                Assert.AreEqual(enemy.Id == "turtle" ? "water" : "", enemy.BulletArt, enemy.Id);
            }
        }

        // ---------- 3권 · 4권 · 마지막 장 땅 · 장식 ----------
        [TestCase("market")]
        [TestCase("snow")]
        [TestCase("ash")]
        public void 땅_종류마다_타일_그림이_있다(string ground) {
            Assert.IsNotNull(FileArt.TileGround(ground));
        }

        [Test]
        public void 땅_타일은_종류마다_다르고_16도트_한_칸이다() {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var ground in new[] { "market", "snow", "ash" }) {
                var tile = FileArt.TileGround(ground);
                names.Add(tile.name);
                Assert.AreEqual(16f, tile.rect.width, ground);
                Assert.AreEqual(16f, tile.rect.height, ground);
            }
            Assert.AreEqual(3, names.Count);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("없는땅")]
        public void 모르는_땅이면_타일_그림이_없다(string ground) {
            Assert.IsNull(FileArt.TileGround(ground));
        }

        [Test]
        public void 파일을_쓰지_않는_상태에서는_땅_장식_불씨_그림이_없다고_알려_준다() {
            SpriteStore.PreferFiles = false;
            Assert.IsNull(FileArt.TileGround("snow"));
            Assert.IsNull(FileArt.Prop("stall_market"));
            Assert.IsNull(FileArt.LanternLit());
            Assert.IsNull(FileArt.Ember());
        }

        [Test]
        public void 시장_가판과_축제_천막과_켠_등불과_불씨_그림이_있다() {
            Assert.IsNotNull(FileArt.Prop("stall_market"));
            Assert.IsNotNull(FileArt.Prop("tent_festival"));
            Assert.IsNull(FileArt.Prop("없는장식"));
            Assert.IsNotNull(FileArt.LanternLit());
            Assert.IsNotNull(FileArt.Ember());
        }
    }
}
