using NUnit.Framework;
using Erth.Art;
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
    }
}
