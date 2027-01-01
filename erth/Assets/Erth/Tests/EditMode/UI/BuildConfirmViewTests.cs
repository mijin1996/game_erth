using System.Reflection;
using Erth.UI;
using Erth.Village;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class BuildConfirmViewTests {
        private GameObject canvasGo;

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(canvasGo);
        }

        private BuildConfirmView NewView() {
            canvasGo = new GameObject("canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(640f, 360f);
            return BuildConfirmView.Build(canvasGo.transform);
        }

        [Test]
        public void 단추_둘은_이름이_붙어_꺼진_채로_만들어진다() {
            var view = NewView();

            Assert.AreEqual("Build Confirm", view.Root.name);
            Assert.IsNotNull(canvasGo.transform.Find("Build Confirm/Confirm Button"));
            Assert.IsNotNull(canvasGo.transform.Find("Build Confirm/Cancel Button"));
            Assert.IsFalse(view.IsShown);
        }

        [Test]
        public void 한_번_더_만들어도_씬의_단추를_그대로_쓴다() {
            var view = NewView();
            var confirmRect = (RectTransform)view.Confirm.transform;
            confirmRect.sizeDelta = new Vector2(60f, 60f);

            var again = BuildConfirmView.Build(canvasGo.transform);

            Assert.AreSame(view.Confirm.gameObject, again.Confirm.gameObject);
            Assert.AreEqual(new Vector2(60f, 60f), ((RectTransform)again.Confirm.transform).sizeDelta);
            Assert.AreEqual(1, canvasGo.transform.childCount);
        }

        [Test]
        public void 기본_단추는_한_변_44_단위_이상이다() {
            var view = NewView();

            var size = ((RectTransform)view.Confirm.transform).sizeDelta;

            Assert.GreaterOrEqual(Mathf.Min(size.x, size.y), BuildConfirmPlacer.MinUnits);
            Assert.GreaterOrEqual(Mathf.Min(((RectTransform)view.Cancel.transform).sizeDelta.x, ((RectTransform)view.Cancel.transform).sizeDelta.y), BuildConfirmPlacer.MinUnits);
        }

        [Test]
        public void 지을_수_없으면_짓기_단추_모양이_회색으로_바뀌고_있으면_초록으로_돌아온다() {
            var view = NewView();

            view.SetLook(false);
            var grayFace = view.Confirm.GetComponent<Image>().sprite;
            var grayMark = view.Confirm.transform.Find("Mark").GetComponent<Image>().sprite;
            view.SetLook(true);

            Assert.AreNotSame(grayFace, view.Confirm.GetComponent<Image>().sprite);
            Assert.AreNotSame(grayMark, view.Confirm.transform.Find("Mark").GetComponent<Image>().sprite);
        }

        [Test]
        public void 화면_픽셀을_캔버스_가운데_기준_좌표로_바꾼다() {
            var local = BuildConfirmView.ToLocal(new Vector2(640f, 360f), new Vector2(1280f, 720f), 2f);
            var corner = BuildConfirmView.ToLocal(new Vector2(1280f, 720f), new Vector2(1280f, 720f), 2f);

            Assert.AreEqual(Vector2.zero, local);
            Assert.AreEqual(new Vector2(320f, 180f), corner);
        }

        [Test]
        public void 옛_두_번_눌러_짓기_동작은_없다() {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;

            Assert.IsNull(typeof(BuildMode).GetField("confirmOnTap", flags));
        }
    }
}
