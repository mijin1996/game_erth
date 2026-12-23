using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class ShopDisplayTests {
        [Test]
        public void 상품마다_아래_가격표가_있고_캐릭터_뒤에_라운지가_있다() {
            var go = new GameObject("shop");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = go.AddComponent<WardrobeScreen>();
                screen.CreateLayout(canvas.transform);

                foreach (var b in screen.itemButtons) {
                    var tag = (RectTransform)b.transform.Find("Tag");
                    Assert.IsNotNull(tag);
                    Assert.AreEqual(0f, tag.anchorMin.y);
                    Assert.AreEqual(0f, tag.anchorMax.y);
                }
                var lounge = screen.preview.transform.parent.Find("Lounge");
                Assert.Less(lounge.GetSiblingIndex(), screen.preview.transform.GetSiblingIndex());
                Assert.IsFalse(screen.EnsureShopStyle(), "두 번 더하지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
