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
        public void 건물_칸마다_이름_아래에_능력_한_줄이_있고_옮기기는_지은_건물만_보인다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var house = bar.slots[0];
                Assert.IsNotNull(house.ability);
                Assert.IsNotNull(house.move);

                house.Show("집", "체력 +2/Lv", "", false);
                Assert.AreEqual("체력 +2/Lv", house.ability.text);
                Assert.IsFalse(house.move.gameObject.activeSelf, "아직 안 지은 칸에는 옮기기가 없다");

                house.Show("집", "체력 +2/Lv", "Lv1", true);
                Assert.IsTrue(house.move.gameObject.activeSelf);
                Assert.AreEqual("Lv1", house.level.text);
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 능력_글은_이름_아래이고_칸_안에_들어간다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var slot = bar.slots[0];
                var name = (RectTransform)slot.label.transform;
                var ability = (RectTransform)slot.ability.transform;

                // 칸 높이 45 안에서 위에서부터: 그림 → 이름 → 능력 (서로 겹치지 않는다)
                Assert.LessOrEqual(name.offsetMax.y, -23f + 0.01f, "이름은 그림(위 2~22) 아래");
                Assert.LessOrEqual(ability.offsetMax.y, name.offsetMin.y + 0.01f, "능력은 이름 아래");
                Assert.GreaterOrEqual(ability.offsetMin.y, -51f - 0.01f, "칸 높이 안");
                Assert.AreEqual(8, slot.ability.fontSize);
                Assert.AreEqual(HorizontalWrapMode.Wrap, slot.ability.horizontalOverflow);
            } finally {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void 능력과_옮기기_조각은_두_번_불러도_더_만들지_않는다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var slot = bar.slots[0];
                int before = slot.transform.childCount;

                bar.EnsureSlotParts();
                bar.EnsureSlotParts();

                Assert.AreEqual(before, slot.transform.childCount);
                Assert.AreEqual(1, slot.transform.Cast<Transform>().Count(c => c.name == "Ability"));
                Assert.AreEqual(1, slot.transform.Cast<Transform>().Count(c => c.name == "Move"));
            } finally {
                Object.DestroyImmediate(host);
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
        public void 고른_건설_칸은_노란_채움이_아니라_한_단계_밝은_칸에_1px_연한_테두리다() {
            var host = new GameObject("host", typeof(RectTransform));
            try {
                var bar = Bar(host);
                var slot = bar.slots[0];
                var image = slot.GetComponent<Image>();

                slot.SetSelected(true);
                Assert.AreEqual(UiKit.Brighter(UiKit.Theme.ghostButton), image.color, "채움은 같은 색 계열로 한 단계 밝게");
                var edges = slot.transform.Cast<Transform>().Where(c => c.name == BuildSlot.SelectEdgeName).ToList();
                Assert.AreEqual(4, edges.Count);
                foreach (var edge in edges) {
                    Assert.IsTrue(edge.gameObject.activeSelf);
                    var r = (RectTransform)edge;
                    Assert.AreEqual(1f, Mathf.Max(Mathf.Abs(r.offsetMin.x), Mathf.Abs(r.offsetMin.y), Mathf.Abs(r.offsetMax.x), Mathf.Abs(r.offsetMax.y)), 0.001f, "1px");
                    Assert.Less(edge.GetComponent<Image>().color.r + edge.GetComponent<Image>().color.g, 2f * 0.95f + 0.01f);
                    Assert.Less(Mathf.Abs(edge.GetComponent<Image>().color.r - 1f) + Mathf.Abs(edge.GetComponent<Image>().color.g - 0.82f), 0.5f + 1f, "노랑이 아닌 연한 색");
                    Assert.Greater(edge.GetComponent<Image>().color.b, 0.8f, "노랑(파랑 성분 낮음)이 아님");
                }

                slot.SetSelected(false);
                Assert.IsTrue(slot.transform.Cast<Transform>().Where(c => c.name == BuildSlot.SelectEdgeName).All(c => !c.gameObject.activeSelf));
                Assert.AreEqual(1, slot.transform.Cast<Transform>().Count(c => c.name == BuildSlot.SelectEdgeName) / 4, "테두리는 한 벌만 만든다");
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
