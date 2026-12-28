using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.UI;
using Erth.Village;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class BuildSlotTests {
        private static BuildingSpec Spec(string id, string name, string desc) {
            return new BuildingSpec(id, name, 2, new List<Cost>(), 3, BuildingEffect.MaxHp, "", 2f, 0f, 0f, 0, desc);
        }

        private static BuildBarView Bar(GameObject host) {
            return BuildBarView.Create(host.transform, new[] { Spec("house", "집", "체력 +2/Lv"), Spec("shop", "상점", "옷 사기 · 팔기") });
        }

        [Test]
        public void 건물_칸에는_능력_줄이_없고_옮기기는_지은_건물만_보인다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var house = bar.slots[0];
                Assert.IsNotNull(house.move);
                Assert.IsNull(house.transform.Find("Ability"), "칸에는 그림 + 이름 + 재고만");

                house.Show("집", "", false);
                Assert.IsFalse(house.move.gameObject.activeSelf, "아직 안 지은 칸에는 옮기기가 없다");

                house.Show("집", "Lv1", true);
                Assert.IsTrue(house.move.gameObject.activeSelf);
                Assert.AreEqual("Lv1", house.level.text);
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 막대에는_제목_줄과_설명_줄이_없다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);

                Assert.IsNull(bar.bar.Find("Info"));
                Assert.IsNull(bar.bar.Find("Detail"));
                foreach (var t in bar.bar.GetComponentsInChildren<Text>(true)) {
                    Assert.IsFalse(t.text.Contains("F =") || t.text.Contains("Q =") || t.text.Contains("Z ="), "키 안내 없음: " + t.name);
                }
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 씬에_남은_제목_설명_능력_줄은_숨기고_두_번_하지_않는다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                bar.info = UiKit.Label(bar.bar, "Info", Vector2.zero, Vector2.zero, Vector2.one, 11, TextAnchor.UpperLeft, Color.white, "제재소 짓기");
                bar.detail = UiKit.Label(bar.bar, "Detail", Vector2.zero, Vector2.zero, Vector2.one, 10, TextAnchor.UpperLeft, Color.white, "F = 설치/강화");
                var ability = UiKit.Label(bar.slots[0].transform, "Ability", Vector2.zero, Vector2.zero, Vector2.one, 8, TextAnchor.UpperLeft, Color.white, "체력 +2/Lv");

                Assert.IsTrue(bar.EnsureSlotParts());

                Assert.IsFalse(bar.info.gameObject.activeSelf);
                Assert.IsFalse(bar.detail.gameObject.activeSelf);
                Assert.IsFalse(ability.gameObject.activeSelf);
                Assert.IsFalse(bar.EnsureSlotParts(), "두 번 하지 않는다");
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 설명_창은_막대_바로_위_가운데에_뜨고_막대_칸을_가리지_않는다() {
            var screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            try {
                screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)screen.transform).sizeDelta = new Vector2(640f, 360f);
                var bar = BuildBarView.Create(screen.transform, new[] { Spec("house", "집", "체력 +2/Lv") });
                bar.SetTouch(false);
                Assert.IsFalse(bar.IsPopupOpen, "처음엔 닫혀 있다");

                bar.ShowPopup(BuildInfo.Of(Spec("house", "집", "체력 +2/Lv"), 0, 0, r => 0), null);
                Canvas.ForceUpdateCanvases();

                Assert.IsTrue(bar.IsPopupOpen);
                Assert.AreEqual("집", bar.popup.title.text);
                var popup = (RectTransform)bar.popup.transform;
                Assert.GreaterOrEqual(popup.anchoredPosition.y, bar.bar.anchoredPosition.y + bar.bar.sizeDelta.y, "막대 위");
                Assert.AreEqual(0f, popup.anchoredPosition.x, 0.001f, "가운데");
                var area = (RectTransform)screen.transform;
                var corners = new Vector3[4];
                popup.GetWorldCorners(corners);
                foreach (var c in corners) {
                    var p = area.InverseTransformPoint(c);
                    Assert.IsTrue(area.rect.Contains(new Vector2(p.x, p.y)), "화면 안");
                }

                bar.ClosePopup();
                Assert.IsFalse(bar.IsPopupOpen);
                Assert.IsFalse(bar.WantsPopup);
            } finally {
                Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void 글꼴_없이_저장된_설명_창도_열면_글자가_그려진다() {
            var screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            try {
                screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)screen.transform).sizeDelta = new Vector2(640f, 360f);
                var bar = BuildBarView.Create(screen.transform, new[] { Spec("house", "집", "체력 +2/Lv") });
                bar.EnsurePopup();
                foreach (var t in bar.popup.GetComponentsInChildren<Text>(true)) {
                    t.font = null;   // 편집 화면에서 글꼴을 정하기 전에 구워진 씬의 상태
                }
                var game = Font.CreateDynamicFontFromOSFont("Arial", 14);
                UiKit.SetFont(game);

                bar.ShowPopup(BuildInfo.Of(Spec("house", "집", "체력 +2/Lv"), 0, 0, r => 0), null);

                foreach (var t in bar.popup.GetComponentsInChildren<Text>(true)) {
                    Assert.IsNotNull(t.font, t.name + " 글꼴이 비면 글자가 안 보인다");
                }
            } finally {
                UiKit.SetFont(null);
                Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void 막대_왼쪽_위의_큰_옮기기_버튼은_쓰지_않고_숨긴다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                bar.move = UiKit.MakeButton(bar.bar, "Move", new Vector2(0f, 1f), Vector2.zero, new Vector2(46f, 16f), "옮기기", null);

                Assert.IsTrue(bar.EnsureMove());
                Assert.IsFalse(bar.move.gameObject.activeSelf);
                Assert.IsFalse(bar.EnsureMove(), "두 번 하지 않는다");
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 옮길_건물은_같은_종류_중_커서에_가장_가까운_것이다() {
            var placed = new List<PlacedBuilding> {
                new PlacedBuilding("flower", 2, 2, 1, 1), new PlacedBuilding("flower", 10, 10, 1, 1), new PlacedBuilding("house", 11, 10, 1, 3)
            };

            Assert.AreSame(placed[1], BuildMode.Nearest(placed, "flower", 9, 9));
            Assert.AreSame(placed[0], BuildMode.Nearest(placed, "flower", 0, 0));
            Assert.IsNull(BuildMode.Nearest(placed, "lamp", 0, 0));
        }

        [Test]
        public void 고른_건설_칸은_노란_채움과_어두운_글이고_띠도_테두리도_없다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var slot = bar.slots[0];
                var image = slot.GetComponent<Image>();

                slot.SetSelected(true);
                Assert.AreEqual(UiKit.SelectFill, image.color);
                Assert.AreEqual(0, slot.transform.Cast<Transform>().Count(c => c.name.Contains("Band")), "띠 없음");
                Assert.AreEqual(0, slot.transform.Cast<Transform>().Count(c => c.name.Contains("Edge")), "테두리 없음");

                slot.SetSelected(false);
                Assert.AreEqual(UiKit.Theme.ghostButton, image.color);
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 건설_화살표_그림에는_금색이_없다() {
            var color = Erth.Art.WorldArt.ArrowColor;
            var gold = Erth.Art.Pal.Gold;

            Assert.IsFalse(color.r == gold.r && color.g == gold.g && color.b == gold.b, "노란 화살표");
            Assert.Greater(color.b, 200, "연한 푸른 흰색");
        }
    }
}
