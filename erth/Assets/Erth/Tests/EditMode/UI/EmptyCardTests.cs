using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>상점 · 진열대에 팔 물건이 없을 때: 큰 빈칸 대신 가운데 작은 안내 카드 한 장.</summary>
    public class EmptyCardTests {
        private static GameObject MakeRoot() {
            var go = new GameObject("life", typeof(RectTransform));
            ((RectTransform)go.transform).sizeDelta = new Vector2(640f, 360f);
            return go;
        }

        [Test]
        public void 비면_가운데에_제목과_안내_한_줄이_있는_카드_한_장이_보인다() {
            var go = MakeRoot();
            try {
                EmptyCard.Show(go.transform, true, "팔 것이 없어요", "밭에서 거두거나 요리해 오세요");

                var card = go.transform.Find(EmptyCard.Name);
                Assert.IsNotNull(card);
                Assert.IsTrue(card.gameObject.activeSelf);
                var rect = (RectTransform)card;
                Assert.AreEqual(Vector2.zero, rect.anchoredPosition, "화면 가운데");
                Assert.LessOrEqual(rect.sizeDelta.x, 320f, "큰 빈칸이 아니라 작은 카드");
                Assert.LessOrEqual(rect.sizeDelta.y, 80f);
                var texts = card.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
                CollectionAssert.AreEqual(new[] { "팔 것이 없어요", "밭에서 거두거나 요리해 오세요" }, texts);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 물건이_생기면_카드를_숨기고_다시_비면_같은_카드를_다시_쓴다() {
            var go = MakeRoot();
            try {
                EmptyCard.Show(go.transform, true, "a", "b");
                EmptyCard.Show(go.transform, false, "a", "b");
                Assert.IsFalse(go.transform.Find(EmptyCard.Name).gameObject.activeSelf);

                EmptyCard.Show(go.transform, true, "c", "d");

                Assert.AreEqual(1, go.transform.Cast<Transform>().Count(c => c.name == EmptyCard.Name), "한 장만");
                Assert.IsTrue(go.transform.Find(EmptyCard.Name).gameObject.activeSelf);
                Assert.AreEqual("c", go.transform.Find(EmptyCard.Name).GetComponentsInChildren<Text>()[0].text, "글은 새로");
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 안_보일_때는_카드를_만들지_않는다() {
            var go = MakeRoot();
            try {
                EmptyCard.Show(go.transform, false, "a", "b");

                Assert.IsNull(go.transform.Find(EmptyCard.Name));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 안내_문구는_상점과_진열대가_다르다() {
            StringAssert.Contains("팔 것", EmptyCard.TitleFor(true));
            StringAssert.Contains("진열", EmptyCard.HintFor(false));
            StringAssert.Contains("거두", EmptyCard.HintFor(true));
        }
    }
}
