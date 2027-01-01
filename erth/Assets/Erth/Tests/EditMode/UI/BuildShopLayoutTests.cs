using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class BuildShopLayoutTests {
        private static readonly Vector2 LandscapeScreen = new Vector2(640f, 360f), PortraitScreen = new Vector2(360f, 640f);

        private static List<(string, Rect)> Parts(BuildShopLayout L, int tabCount = 4, int cardCount = 4, int rows = 3) {
            var list = new List<(string, Rect)> { ("리본", L.Ribbon), ("닫기", L.Close), ("탭 줄", L.TabLine), ("이전 쪽", L.PrevPage), ("쪽 번호", L.PageLabel), ("다음 쪽", L.NextPage),
                ("가진 재료", L.Have), ("고른 건물 상자", L.Preview), ("이름", L.Name), ("효과 둘째 줄", L.Line2), ("나눔선", L.Divider), ("재료 제목", L.Heading), ("짓기 버튼", L.Button) };
            for (int i = 0; i < tabCount; i++) {
                list.Add(("탭 " + i, L.Tab(i)));
            }
            for (int i = 0; i < cardCount; i++) {
                list.Add(("카드 " + i, L.Card(i)));
            }
            for (int i = 0; i < rows; i++) {
                list.Add(("재료 줄 " + i, L.Row(i)));
            }
            return list;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 모든_조각은_창_안에_있고_서로_겹치지_않는다(bool portrait) {
            var L = portrait ? BuildShopLayout.Portrait : BuildShopLayout.Landscape;
            var window = new Rect(0f, 0f, L.Window.x, L.Window.y);
            var parts = Parts(L);

            foreach (var (name, rect) in parts) {
                Assert.GreaterOrEqual(rect.x, window.x, name);
                Assert.GreaterOrEqual(rect.y, window.y, name);
                Assert.LessOrEqual(rect.xMax, window.xMax, name);
                Assert.LessOrEqual(rect.yMax, window.yMax, name);
            }
            for (int i = 0; i < parts.Count; i++) {
                for (int j = i + 1; j < parts.Count; j++) {
                    Assert.IsFalse(parts[i].Item2.Overlaps(parts[j].Item2), parts[i].Item1 + " 과 " + parts[j].Item1);
                }
            }
        }

        [Test]
        public void 가로_화면은_640x360이고_세로_화면은_360x640_안에_다_들어온다() {
            Assert.AreEqual(new Vector2(640f, 360f), BuildShopLayout.Landscape.Window);
            Assert.AreEqual(1f, BuildShopLayout.Landscape.FitScale(LandscapeScreen));
            Assert.LessOrEqual(BuildShopLayout.Portrait.Window.x, PortraitScreen.x);
            Assert.LessOrEqual(BuildShopLayout.Portrait.Window.y, PortraitScreen.y);
        }

        [Test]
        public void 세로_화면은_캔버스_폭에_맞춰_창을_키우되_캔버스_밖으로_나가지_않는다() {
            var phone = new Vector2(640f, 1138f);   // 360×640 폰 화면에 640×360 기준 해상도를 통째로 넣은 캔버스
            var L = BuildShopLayout.Portrait;
            float scale = L.FitScale(phone);

            Assert.Greater(scale, 1.5f);
            Assert.LessOrEqual(L.Window.x * scale, phone.x);
            Assert.LessOrEqual(L.Window.y * scale, phone.y);
            Assert.LessOrEqual(L.Window.x * L.FitScale(PortraitScreen), PortraitScreen.x, "좁은 캔버스에서도 안 잘린다");
        }

        [Test]
        public void 폭이_높이보다_작으면_쌓인_세로_자리를_쓴다() {
            Assert.IsTrue(BuildShopLayout.For(PortraitScreen).IsPortrait);
            Assert.IsFalse(BuildShopLayout.For(LandscapeScreen).IsPortrait);
            Assert.IsFalse(BuildShopLayout.For(new Vector2(500f, 500f)).IsPortrait);
        }

        [Test]
        public void 화면이_창보다_작으면_줄여서_넣고_커도_늘리지_않는다() {
            Assert.AreEqual(0.5f, BuildShopLayout.Landscape.FitScale(new Vector2(320f, 180f)), 0.001f);
            Assert.AreEqual(1f, BuildShopLayout.Landscape.FitScale(new Vector2(1280f, 720f)));
            float wide = BuildShopLayout.Landscape.FitScale(new Vector2(740f, 312f));   // 21:9 화면 — 높이가 모자라 줄어든다
            Assert.Less(wide, 1f);
            Assert.AreEqual(312f / 360f, wide, 0.001f);
        }

        [Test]
        public void 가로는_왼쪽_쪽에_목록과_재료_오른쪽_쪽에_자세한_내용이_접힘선을_사이에_둔다() {
            var L = BuildShopLayout.Landscape;
            for (int i = 0; i < BuildShopLayout.CardsPerPage; i++) {
                Assert.Less(L.Card(i).xMax, L.Window.x * 0.5f, "카드 " + i);
            }
            foreach (var r in new[] { L.Have, L.TabLine, L.NextPage }) {
                Assert.Less(r.xMax, L.Window.x * 0.5f);
            }
            foreach (var r in new[] { L.Preview, L.Name, L.Line2, L.Heading, L.Row(0), L.Button }) {
                Assert.Greater(r.x, L.Window.x * 0.5f + 10f);
            }
        }

        [Test]
        public void 세로는_두_쪽이_위아래로_쌓인다() {
            var L = BuildShopLayout.Portrait;
            float leftBottom = L.Have.yMax;
            foreach (var r in new[] { L.Preview, L.Name, L.Line2, L.Heading, L.Row(0), L.Button }) {
                Assert.Greater(r.y, leftBottom, "자세한 내용은 카드 · 가진 재료 아래");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 카드_안은_그림_이름_재료_순서로_내려가고_카드_밖으로_나가지_않는다(bool portrait) {
            var L = portrait ? BuildShopLayout.Portrait : BuildShopLayout.Landscape;
            for (int slot = 0; slot < BuildShopLayout.CardsPerPage; slot++) {
                var card = L.Card(slot);
                var picture = L.CardPicture(slot);
                var name = L.CardName(slot);
                Assert.GreaterOrEqual(picture.y, card.y);
                Assert.LessOrEqual(picture.yMax, name.y, "그림이 이름 위");
                Assert.AreEqual(BuildShopLayout.PictureBox, picture.size, "건물 그림 2배(32×40)가 들어가는 상자");
                for (int count = 1; count <= 3; count++) {
                    for (int i = 0; i < count; i++) {
                        var cost = L.CardCost(slot, i, count);
                        Assert.GreaterOrEqual(cost.y, name.yMax, "재료는 이름 아래");
                        Assert.GreaterOrEqual(cost.x, card.x);
                        Assert.LessOrEqual(cost.xMax, card.xMax);
                        Assert.LessOrEqual(cost.yMax, card.yMax);
                        if (i > 0) {
                            Assert.IsFalse(cost.Overlaps(L.CardCost(slot, i - 1, count)), "재료 칸끼리 겹치지 않는다");
                        }
                    }
                }
            }
        }

        [Test]
        public void 카드는_두_열_두_줄이고_열_사이_틈이_있다() {
            var L = BuildShopLayout.Landscape;

            Assert.AreEqual(L.Card(0).y, L.Card(1).y);
            Assert.AreEqual(L.Card(0).x, L.Card(2).x);
            Assert.Greater(L.Card(1).x, L.Card(0).xMax);
            Assert.Greater(L.Card(2).y, L.Card(0).yMax);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 단계_점과_단계_글은_고른_건물_상자_안에_있고_재료_줄은_세_줄이_들어간다(bool portrait) {
            var L = portrait ? BuildShopLayout.Portrait : BuildShopLayout.Landscape;
            for (int i = 0; i < 3; i++) {
                Assert.IsTrue(Contains(L.Preview, L.DotRect(i)), "점 " + i);
            }
            Assert.IsTrue(Contains(L.Preview, L.StageText));
            Assert.Less(L.StageText.xMax, L.DotRect(0).x + 0.01f, "Lv 글자는 점 앞");
            Assert.IsTrue(Contains(L.Preview, L.PreviewPicture));
            Assert.LessOrEqual(L.Row(2).yMax, L.Button.y, "재료 셋째 줄이 버튼에 닿지 않는다");
        }

        private static bool Contains(Rect outer, Rect inner) => inner.x >= outer.x && inner.y >= outer.y && inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;
    }
}
