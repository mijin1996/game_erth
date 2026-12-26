using System.Reflection;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class SceneRespectTests {
        private static (GameObject go, Overlays menus) MakeMenus() {
            var go = new GameObject("menus");
            var menus = go.AddComponent<Overlays>();
            menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            return (go, menus);
        }

        private static void Arrange(Overlays menus) {
            var type = typeof(Overlays);
            type.GetField("settingsArranged", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menus, false);
            type.GetMethod("ArrangeSettings", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menus, null);
        }

        [Test]
        public void 구워지지_않은_끝_창은_열_때_코드가_자리를_잡는다() {
            var (go, menus) = MakeMenus();
            try {
                ((RectTransform)menus.keepButton.transform).anchoredPosition = new Vector2(33f, 77f);

                Assert.IsTrue(menus.ApplyClearLayout());

                Assert.AreEqual(new Vector2(0f, -100f), ((RectTransform)menus.keepButton.transform).anchoredPosition);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 구워진_끝_창은_씬에서_바꾼_자리와_크기가_열어도_유지된다() {
            var (go, menus) = MakeMenus();
            try {
                Assert.IsTrue(menus.BakeLayouts(), "처음 굽는다");
                var moved = new Vector2(33f, -77f);
                ((RectTransform)menus.keepButton.transform).anchoredPosition = moved;
                ((RectTransform)menus.clearTitleButton.transform).anchoredPosition = moved;
                menus.clearText.rectTransform.anchoredPosition = moved;
                menus.clearText.rectTransform.sizeDelta = new Vector2(321f, 45f);

                Assert.IsFalse(menus.ApplyClearLayout());

                Assert.AreEqual(moved, ((RectTransform)menus.keepButton.transform).anchoredPosition);
                Assert.AreEqual(moved, ((RectTransform)menus.clearTitleButton.transform).anchoredPosition);
                Assert.AreEqual(moved, menus.clearText.rectTransform.anchoredPosition);
                Assert.AreEqual(new Vector2(321f, 45f), menus.clearText.rectTransform.sizeDelta);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 구워진_설정_창은_다시_열어도_줄_위치와_칸을_덮어쓰지_않고_그대로_잇는다() {
            var (go, menus) = MakeMenus();
            try {
                menus.BakeLayouts();
                var row = (RectTransform)menus.settings.transform.Find("음악 Row");
                row.anchoredPosition = new Vector2(12f, 34f);
                var pip = row.Find("Pip 1");
                ((RectTransform)pip).anchoredPosition = new Vector2(5f, 6f);
                var shakeSize = new Vector2(250f, 31f);
                ((RectTransform)menus.shakeButton.transform).sizeDelta = shakeSize;
                int rowsBefore = menus.settings.transform.childCount;

                Arrange(menus);   // 실행 때 열기: 구워진 것을 다시 만들지 않고 이어 쓴다

                Assert.AreEqual(rowsBefore, menus.settings.transform.childCount, "줄을 또 만들지 않는다");
                Assert.AreEqual(new Vector2(12f, 34f), row.anchoredPosition);
                Assert.AreEqual(new Vector2(5f, 6f), ((RectTransform)pip).anchoredPosition);
                Assert.AreEqual(shakeSize, ((RectTransform)menus.shakeButton.transform).sizeDelta);
                var pills = typeof(Overlays).GetField("shakePill", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(menus) as Text;
                Assert.IsNotNull(pills, "값 글자를 이름으로 찾아 잇는다");
                var pips = typeof(Overlays).GetField("musicPips", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(menus) as Image[];
                Assert.AreEqual(SettingsLayout.PipCount, pips.Length);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 굽기는_두_번_해도_한_번만_바꾼다() {
            var (go, menus) = MakeMenus();
            try {
                Assert.IsTrue(menus.BakeLayouts());
                int count = menus.clear.transform.childCount + menus.settings.transform.childCount;

                Assert.IsFalse(menus.BakeLayouts());

                Assert.AreEqual(count, menus.clear.transform.childCount + menus.settings.transform.childCount);
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
