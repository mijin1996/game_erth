using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>창은 화면 전체를 어둡게 덮지 않고 가운데 패널로 열린다 — 바탕은 옅은 딤, 패널은 화면의 80% 안.</summary>
    public class WindowPanelTests {
        [Test]
        public void 바탕_딤은_짙어도_옅은_상한까지만_남는다() {
            var go = new GameObject("window", typeof(RectTransform), typeof(Image));
            try {
                var image = go.GetComponent<Image>();
                image.color = new Color(0.06f, 0.06f, 0.1f, 0.92f);

                WindowPanel.CapDim(go);

                Assert.AreEqual(WindowPanel.MaxDim, image.color.a, 0.0001f);
                Assert.LessOrEqual(WindowPanel.MaxDim, 0.35f);
                Assert.AreEqual(0.06f, image.color.r, 0.0001f, "색은 그대로");
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 이미_옅은_바탕은_더_옅게_만들지_않는다() {
            var go = new GameObject("window", typeof(RectTransform), typeof(Image));
            try {
                go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.1f);

                WindowPanel.CapDim(go);

                Assert.AreEqual(0.1f, go.GetComponent<Image>().color.a, 0.0001f);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 패널_크기는_화면의_80퍼센트를_넘지_않는다() {
            var screen = new Vector2(640f, 360f);

            var big = WindowPanel.Fit(new Vector2(900f, 500f), screen);
            var small = WindowPanel.Fit(new Vector2(200f, 100f), screen);

            Assert.AreEqual(640f * 0.8f, big.x, 0.001f);
            Assert.AreEqual(360f * 0.8f, big.y, 0.001f);
            Assert.AreEqual(new Vector2(200f, 100f), small, "작으면 그대로");
        }

        [Test]
        public void 일시정지_창은_카드가_다_보여도_화면의_80퍼센트_안이다() {
            var all = new HashSet<string> { "Resume", "Settings", "Photo", "Friends", "Title" };
            var frame = PauseLayout.FrameFor(PauseLayout.Cards(all));

            Assert.LessOrEqual(frame.outer.y, PauseLayout.HalfHeight * 2f * WindowPanel.MaxShare);
            Assert.LessOrEqual(frame.outer.x, PauseLayout.HalfWidth * 2f * WindowPanel.MaxShare);
        }

        [Test]
        public void 이미_틀이_있는_창만_딤을_낮춘다() {
            var framed = new GameObject("framed", typeof(RectTransform), typeof(Image));
            var bare = new GameObject("bare", typeof(RectTransform), typeof(Image));
            try {
                new GameObject("Window Frame", typeof(RectTransform)).transform.SetParent(framed.transform);
                framed.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);
                bare.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);

                WindowPanel.CapDimIfFramed(framed);
                WindowPanel.CapDimIfFramed(bare);

                Assert.AreEqual(WindowPanel.MaxDim, framed.GetComponent<Image>().color.a, 0.0001f);
                Assert.AreEqual(0.9f, bare.GetComponent<Image>().color.a, 0.0001f, "틀 없는 창은 내용이 떠 보이지 않게 그대로");
            } finally {
                Object.DestroyImmediate(framed);
                Object.DestroyImmediate(bare);
            }
        }
    }
}
