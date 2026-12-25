using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class SummaryCloseTests {
        private GameObject go;
        private Overlays menus;

        [SetUp]
        public void Open() {
            go = new GameObject("menus");
            menus = go.AddComponent<Overlays>();
            menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            menus.playClick = () => { };
            menus.Build();
        }

        [TearDown]
        public void Close() {
            Object.DestroyImmediate(go);
        }

        private Button Morning() {
            return go.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Morning");
        }

        [Test]
        public void 정산_창에는_눈에_띄는_아침_시작_버튼이_있다() {
            // Arrange · Act
            var button = Morning();
            // Assert
            Assert.IsNotNull(button);
            Assert.AreEqual("아침 시작", button.GetComponentInChildren<Text>().text);
            Assert.GreaterOrEqual(((RectTransform)button.transform).sizeDelta.x, 100f);
        }

        [Test]
        public void 아침_시작을_누르면_정산_창이_닫힌다() {
            // Arrange
            menus.summary.SetActive(true);
            // Act
            Morning().onClick.Invoke();
            // Assert
            Assert.IsFalse(menus.summary.activeSelf);
        }

        [Test]
        public void 정산_창이_닫혀_있으면_확인_키는_아무것도_하지_않는다() {
            Assert.IsFalse(menus.CloseSummaryOnConfirm(true));
        }

        [Test]
        public void 정산_창이_열려_있을_때_확인_키를_누르면_닫힌다() {
            // Arrange
            menus.summary.SetActive(true);
            // Act
            bool closed = menus.CloseSummaryOnConfirm(true);
            // Assert
            Assert.IsTrue(closed);
            Assert.IsFalse(menus.summary.activeSelf);
        }

        [Test]
        public void 확인_키를_누르지_않았으면_정산_창은_그대로다() {
            // Arrange
            menus.summary.SetActive(true);
            // Act · Assert
            Assert.IsFalse(menus.CloseSummaryOnConfirm(false));
            Assert.IsTrue(menus.summary.activeSelf);
        }

        [Test]
        public void 완성_창이나_큰_목표_창이_열려_있으면_일시정지_창을_열_수_없다() {
            Assert.IsFalse(menus.IsCoveringScreenOpen);
            menus.clear.SetActive(true);
            Assert.IsTrue(menus.IsCoveringScreenOpen);
            menus.clear.SetActive(false);
            menus.bigGoal.SetActive(true);
            Assert.IsTrue(menus.IsCoveringScreenOpen);
        }
    }
}
