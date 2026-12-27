using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.UI;
using Erth.World;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class VillageScreensTests {
        private GameObject host;

        [TearDown]
        public void TearDown() {
            if (host != null) {
                Object.DestroyImmediate(host);
            }
        }

        private VillageScreens Screens() {
            host = new GameObject("test");
            return host.AddComponent<VillageScreens>();
        }

        [Test]
        public void 창_다섯_개를_만들고_이미_있으면_더_만들지_않는다() {
            var s = Screens();
            Assert.IsTrue(s.EnsurePieces());
            var canvas = host.transform.Find(VillageScreens.CanvasName);
            foreach (var name in new[] { VillageScreens.LetterName, VillageScreens.GrowthName, VillageScreens.BoardName, VillageScreens.MonumentName, VillageScreens.NamingName }) {
                Assert.IsNotNull(canvas.Find(name), name);
            }
            Assert.IsFalse(s.EnsurePieces(), "두 번째는 만들 것이 없다");
        }

        [Test]
        public void 글꼴_없이_저장된_글자에는_게임_글꼴을_끼우고_정해진_글꼴은_그대로_둔다() {
            var s = Screens();
            s.EnsurePieces();
            var texts = host.GetComponentsInChildren<Text>(true);
            var own = Font.CreateDynamicFontFromOSFont("Arial", 12);
            var game = Font.CreateDynamicFontFromOSFont("Arial", 14);
            texts[0].font = own;
            for (int i = 1; i < texts.Length; i++) {
                texts[i].font = null;   // 편집 화면에서 글꼴을 정하기 전에 구워진 상태
            }
            UiKit.SetFont(game);

            int count = UiKit.FillMissingFonts(host.transform);

            Assert.AreEqual(texts.Length - 1, count);
            Assert.AreSame(own, texts[0].font, "이미 정해진 글꼴은 그대로");
            Assert.IsTrue(texts.Skip(1).All(t => t.font == game), "빈 글꼴은 모두 채워진다");
            UiKit.SetFont(null);
        }

        [Test]
        public void 씬에서_옮겨_둔_창_자리와_크기는_덮어쓰지_않는다() {
            var s = Screens();
            s.EnsurePieces();
            var window = (RectTransform)host.transform.Find(VillageScreens.CanvasName + "/" + VillageScreens.LetterName);
            var card = (RectTransform)window.Find("Card");
            window.anchoredPosition = new Vector2(1600f, 40f);
            card.sizeDelta = new Vector2(300f, 200f);

            s.EnsurePieces();

            Assert.AreEqual(new Vector2(1600f, 40f), window.anchoredPosition);
            Assert.AreEqual(new Vector2(300f, 200f), card.sizeDelta);
        }

        [Test]
        public void 창에는_노란_틀_이미지가_없다() {
            var s = Screens();
            s.EnsurePieces();
            foreach (var t in host.GetComponentsInChildren<Transform>(true)) {
                StringAssert.DoesNotContain("Frame", t.name);
                StringAssert.DoesNotContain("Border", t.name);
            }
        }

        [Test]
        public void 광장은_게시판_비석_받침돌_동상을_놓고_그림이_들어_있다() {
            host = new GameObject("plaza");
            var plaza = host.AddComponent<PlazaWorld>();
            Assert.IsTrue(plaza.EnsurePieces(new Vector2(20f, 10f)));
            foreach (var piece in new[] { plaza.board, plaza.monument, plaza.pedestal }) {
                Assert.IsNotNull(piece.GetComponent<SpriteRenderer>().sprite);
            }
            Assert.IsNotNull(plaza.statue);
            Assert.IsFalse(plaza.EnsurePieces(new Vector2(20f, 10f)));
        }

        [Test]
        public void 광장_조각의_위치는_다시_채워도_덮어쓰지_않는다() {
            host = new GameObject("plaza");
            var plaza = host.AddComponent<PlazaWorld>();
            plaza.EnsurePieces(Vector2.zero);
            plaza.board.position = new Vector3(5f, 6f, 0f);
            plaza.board.localScale = new Vector3(2f, 2f, 1f);

            plaza.EnsurePieces(new Vector2(40f, 40f));

            Assert.AreEqual(new Vector3(5f, 6f, 0f), plaza.board.position);
            Assert.AreEqual(new Vector3(2f, 2f, 1f), plaza.board.localScale);
        }

        [Test]
        public void 동상은_큰_마을부터_서고_그_전에는_받침돌만_있다() {
            host = new GameObject("plaza");
            var plaza = host.AddComponent<PlazaWorld>();
            plaza.EnsurePieces(Vector2.zero);
            var spec = TestConfig.Load().Look;

            plaza.Refresh(1, Look.Default, spec);
            Assert.IsFalse(plaza.statue.gameObject.activeSelf);
            Assert.IsTrue(plaza.pedestal.gameObject.activeSelf);

            plaza.Refresh(2, Look.Default, spec);
            Assert.IsTrue(plaza.statue.gameObject.activeSelf);
            Assert.IsNotNull(plaza.statue.GetComponent<SpriteRenderer>().sprite);
        }
    }
}
