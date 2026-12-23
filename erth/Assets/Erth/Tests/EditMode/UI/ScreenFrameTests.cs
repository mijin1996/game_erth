using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class ScreenFrameTests {
        [Test]
        public void 옮겨_둔_창은_제자리로_돌아온다() {
            var screen = new GameObject("screen", typeof(RectTransform));
            try {
                var r = (RectTransform)screen.transform;
                r.anchoredPosition = new Vector2(-744f, -528f);

                UiKit.SnapHome(screen, null);

                Assert.AreEqual(Vector2.zero, r.anchoredPosition);
            } finally {
                Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void 틀과_구역_칸은_내용물_뒤에_한_번만_깔린다() {
            var root = new GameObject("root", typeof(RectTransform));
            try {
                new GameObject("content", typeof(RectTransform)).transform.SetParent(root.transform, false);
                var section = new ScreenFrame.Section("Items Box", Vector2.one, Vector2.zero, new Vector2(10f, 10f));

                Assert.IsTrue(ScreenFrame.Ensure(root.transform, section));
                Assert.IsFalse(ScreenFrame.Ensure(root.transform, section));
                Assert.AreEqual(0, root.transform.Find("Frame").GetSiblingIndex());
                Assert.AreEqual(root.transform.childCount - 1, root.transform.Find("content").GetSiblingIndex());
            } finally {
                Object.DestroyImmediate(root);
            }
        }
    }
}
