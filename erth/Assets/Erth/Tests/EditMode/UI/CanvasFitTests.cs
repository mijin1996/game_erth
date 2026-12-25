using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class CanvasFitTests {
        private GameObject root;

        [TearDown]
        public void TearDown() {
            if (root != null) {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 코드로_만든_캔버스는_기준_해상도가_통째로_들어오게_늘린다() {
            root = new GameObject("root");

            var canvas = UiKit.MakeCanvas(root.transform, "c", 1);

            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            Assert.AreEqual(UiKit.ReferenceResolution, scaler.referenceResolution);
        }

        [Test]
        public void 씬에_구워진_캔버스도_늘림_방식으로_바뀌고_기준_해상도는_그대로다() {
            root = new GameObject("root", typeof(Canvas), typeof(CanvasScaler));
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referenceResolution = new Vector2(640f, 360f);

            CanvasExpandOnLoad.ExpandAll();

            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            Assert.AreEqual(new Vector2(640f, 360f), scaler.referenceResolution);
        }

        [Test]
        public void 화면_크기를_따르지_않는_캔버스는_건드리지_않는다() {
            root = new GameObject("root", typeof(Canvas), typeof(CanvasScaler));
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            CanvasExpandOnLoad.Expand(scaler);

            Assert.AreEqual(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, scaler.screenMatchMode);
        }
    }
}
