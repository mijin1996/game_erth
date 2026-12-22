using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Erth.Tests.UI {
    public class DownedBannerTests {
        private GameObject screen;
        private DownedBanner banner;

        [SetUp]
        public void Make() {
            UiKit.SetFont(AssetDatabase.LoadAssetAtPath<Font>("Assets/Erth/Fonts/Galmuri11.ttf"));
            screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            banner = DownedBanner.Create(screen.transform, "Down1", Vector2.zero);
        }

        [TearDown]
        public void Remove() {
            Object.DestroyImmediate(screen);
        }

        [Test]
        public void 쓰러짐_안내는_한_줄이고_막대와_겹치지_않는다() {
            banner.Show("여덟글자이름이야", 9.9f, 1f, 0f);
            Canvas.ForceUpdateCanvases();

            Assert.IsNotNull(banner.text);
            Assert.LessOrEqual(banner.text.preferredWidth, banner.text.rectTransform.rect.width, "글이 두 줄로 접힘");
            var corners = new Vector3[4];
            banner.text.rectTransform.GetWorldCorners(corners);
            float textBottom = corners[0].y;
            banner.bleed.transform.parent.GetComponent<RectTransform>().GetWorldCorners(corners);
            Assert.LessOrEqual(corners[1].y, textBottom, "막대가 글과 겹침");
        }

        [Test]
        public void 동료가_없으면_동료를_기다리라고_하지_않는다() {
            banner.Show("나", 3f, 0.5f, 0f, false);

            StringAssert.DoesNotContain("동료", banner.text.text);
        }

        [Test]
        public void 막대는_한_번에_하나만_보인다() {
            banner.Show("나", 5f, 0.5f, 0f);
            Assert.IsTrue(banner.bleed.transform.parent.gameObject.activeSelf);
            Assert.IsFalse(banner.revive.transform.parent.gameObject.activeSelf);

            banner.Show("나", 5f, 0.5f, 0.3f);
            Assert.IsFalse(banner.bleed.transform.parent.gameObject.activeSelf);
            Assert.IsTrue(banner.revive.transform.parent.gameObject.activeSelf);
        }
    }
}
