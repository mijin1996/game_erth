using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class BuildShopViewTests {
        private GameObject canvasGo;
        private static readonly IReadOnlyList<BuildingSpec> All = TestConfig.Load().Buildings;

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(canvasGo);
        }

        private BuildShopView NewView(Vector2 size) {
            canvasGo = new GameObject("canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;   // 편집 화면 시험에서도 화면 크기를 정할 수 있게
            ((RectTransform)canvasGo.transform).sizeDelta = size;
            return BuildShopView.Build(canvasGo.transform);
        }

        private static System.Func<string, int> Have(int wood, int stone, int gold) {
            return res => res == "wood" ? wood : res == "stone" ? stone : gold;
        }

        private static BuildShopContent Content(BuildShopState state, int wood = 12, int stone = 5, int gold = 20, System.Func<string, int> level = null, System.Func<string, int> count = null) {
            return BuildShopContent.Of(state, All, level ?? (id => 0), count ?? (id => 0), Have(wood, stone, gold));
        }

        private static Rect Box(RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        private static Text TextOf(Component c, string child) => c.transform.Find(child).GetComponent<Text>();

        // ---------- 만들기 · 보이기
        [Test]
        public void 창은_꺼진_채로_만들어지고_탭_넷_카드_넷이_있다() {
            var view = NewView(new Vector2(640f, 360f));

            Assert.IsFalse(view.IsShown);
            Assert.AreEqual(4, view.Tabs.Length);
            Assert.AreEqual(4, view.Cards.Length);
            CollectionAssert.AreEqual(new[] { "살림", "생산", "방어·마법", "꾸미기" }, view.Tabs.Select(t => t.GetComponentInChildren<Text>().text).ToArray());
            Assert.AreEqual("건설 상점", view.Title.text);
        }

        [Test]
        public void 다시_만들어도_씬에_놓인_창을_그대로_쓴다() {
            var first = NewView(new Vector2(640f, 360f));
            var second = BuildShopView.Build(canvasGo.transform);

            Assert.AreSame(first.Root, second.Root);
            Assert.AreEqual(1, canvasGo.transform.GetComponentsInChildren<Transform>(true).Count(t => t.name == BuildShopView.RootName));
        }

        [Test]
        public void 씬에서_옮겨_둔_가로_자리는_열어도_덮어쓰지_않는다() {
            var view = NewView(new Vector2(640f, 360f));
            var tab = (RectTransform)view.Tabs[0].transform;
            tab.anchoredPosition += new Vector2(7f, 3f);
            var moved = tab.anchoredPosition;

            view.Show(Content(new BuildShopState()), new Vector2(640f, 360f));

            Assert.AreEqual(moved, tab.anchoredPosition);
        }

        [Test]
        public void 살림_탭은_집_상점_대장간_이웃집_카드를_이름과_재료_숫자로_보인다() {
            var view = NewView(new Vector2(640f, 360f));

            view.Show(Content(new BuildShopState()), new Vector2(640f, 360f));

            CollectionAssert.AreEqual(new[] { "집", "상점", "대장간", "이웃집" }, view.Cards.Select(c => TextOf(c, "Name").text).ToArray());
            var smith = view.Cards[2].transform;
            Assert.AreEqual("4", TextOf(smith.Find("Cost 0"), "Amount").text);
            Assert.AreEqual("8", TextOf(smith.Find("Cost 1"), "Amount").text);
            Assert.AreEqual("10", TextOf(smith.Find("Cost 2"), "Amount").text);
            foreach (var cost in new[] { "Cost 0", "Cost 1", "Cost 2" }) {
                var icon = smith.Find(cost).Find("Icon").GetComponent<Image>();
                Assert.IsNotNull(icon.sprite, cost + " 재료 아이콘");
                Assert.Greater(icon.color.a, 0.99f, cost + " 아이콘이 보인다");
            }
        }

        [Test]
        public void 재료가_모자란_숫자만_빨갛고_그림은_흐리다() {
            var view = NewView(new Vector2(640f, 360f));

            view.Show(Content(new BuildShopState(), 12, 5, 20), new Vector2(640f, 360f));

            var smith = view.Cards[2].transform;
            var good = TextOf(smith.Find("Cost 0"), "Amount").color;
            var bad = TextOf(smith.Find("Cost 1"), "Amount").color;
            Assert.AreNotEqual(good, bad);
            Assert.Greater(bad.r, bad.g, "빨강");
            Assert.Greater(good.g, good.r, "초록");
            Assert.AreEqual(good, TextOf(smith.Find("Cost 2"), "Amount").color);
            Assert.Less(smith.Find("Picture").GetComponent<Image>().color.a, 1f, "모자라면 그림이 흐리다");
            Assert.AreEqual(1f, view.Cards[0].transform.Find("Picture").GetComponent<Image>().color.a, "집은 충분해서 또렷");
        }

        [Test]
        public void 고른_카드는_노란_채움_그림이고_나머지는_기본_카드다() {
            var view = NewView(new Vector2(640f, 360f));
            var state = new BuildShopState();
            state.Select(2, 4);

            view.Show(Content(state), new Vector2(640f, 360f));

            Assert.AreEqual("ui_shop_card_sel", view.Cards[2].image.sprite.name);
            Assert.AreEqual("ui_shop_card", view.Cards[0].image.sprite.name);
            Assert.AreEqual("ui_book_chip_sel", view.Tabs[0].image.sprite.name, "고른 탭도 노란 채움");
            Assert.AreEqual("ui_book_chip", view.Tabs[1].image.sprite.name);
        }

        [Test]
        public void 카드_그림은_건물_그림의_두_배로_그려진다() {
            var view = NewView(new Vector2(640f, 360f));

            view.Show(Content(new BuildShopState()), new Vector2(640f, 360f));

            var picture = view.Cards[0].transform.Find("Picture").GetComponent<Image>();
            Assert.AreEqual(picture.sprite.rect.size * BuildShopLayout.CardPictureScale, picture.rectTransform.sizeDelta);
        }

        // ---------- 오른쪽 쪽
        [Test]
        public void 모자람_상태의_대장간은_돌_줄이_빨갛고_버튼이_회색_이유_글이다() {
            var view = NewView(new Vector2(640f, 360f));
            var state = new BuildShopState();
            state.Select(2, 4);

            view.Show(Content(state, 12, 5, 20), new Vector2(640f, 360f));

            Assert.AreEqual("대장간", view.Name.text);
            Assert.AreEqual("무기를 단련해서 공격력이 올라요.", view.Line1.text);
            Assert.AreEqual("12 / 4", view.RowAmounts[0].text);
            Assert.AreEqual("5 / 8", view.RowAmounts[1].text);
            Assert.AreEqual("20 / 10", view.RowAmounts[2].text);
            Assert.AreEqual("ui_shop_mark_ok", view.RowAmounts[0].transform.parent.Find("Mark").GetComponent<Image>().sprite.name);
            Assert.AreEqual("ui_shop_mark_no", view.RowAmounts[1].transform.parent.Find("Mark").GetComponent<Image>().sprite.name);
            Assert.Greater(view.RowAmounts[1].color.r, view.RowAmounts[1].color.g);
            Assert.AreEqual("돌이 3개 모자라요", view.Action.GetComponentInChildren<Text>().text);
            Assert.IsFalse(view.Action.interactable);
            Assert.AreEqual("ui_shop_button_off", view.Action.image.sprite.name);
            CollectionAssert.AreEqual(new[] { "Lv", }, new[] { view.Stage.text });
            Assert.IsTrue(view.Dots.All(d => d.gameObject.activeSelf && d.sprite.name == "ui_shop_dot_off"), "아직 안 지어 점 셋이 모두 비어 있다");
        }

        [Test]
        public void 충분한_상태는_짓기_버튼이_초록으로_눌린다() {
            var view = NewView(new Vector2(640f, 360f));
            var state = new BuildShopState();
            state.Select(2, 4);

            view.Show(Content(state, 12, 8, 20), new Vector2(640f, 360f));

            Assert.AreEqual("짓기", view.Action.GetComponentInChildren<Text>().text);
            Assert.IsTrue(view.Action.interactable);
            Assert.AreEqual("ui_shop_button_on", view.Action.image.sprite.name);
        }

        [Test]
        public void 지은_건물은_점이_채워지고_버튼이_강화다() {
            var view = NewView(new Vector2(640f, 360f));

            view.Show(Content(new BuildShopState(), 99, 99, 99, id => id == "house" ? 2 : 0), new Vector2(640f, 360f));

            Assert.AreEqual("강화", view.Action.GetComponentInChildren<Text>().text);
            Assert.AreEqual(new[] { "ui_shop_dot_on", "ui_shop_dot_on", "ui_shop_dot_off" }, view.Dots.Select(d => d.sprite.name).ToArray());
        }

        [Test]
        public void 꾸미기_탭은_두_쪽으로_넘어가고_쪽_번호와_이전_다음이_맞다() {
            var view = NewView(new Vector2(640f, 360f));
            var state = new BuildShopState();
            state.SelectTab(ShopTab.Decor);

            view.Show(Content(state), new Vector2(640f, 360f));

            Assert.AreEqual("1/2", view.PageText.text);
            Assert.IsFalse(view.Prev.interactable);
            Assert.IsTrue(view.Next.interactable);
            Assert.AreEqual(4, view.Cards.Count(c => c.gameObject.activeSelf));
            state.Turn(1, 6);
            view.Show(Content(state), new Vector2(640f, 360f));
            Assert.AreEqual("2/2", view.PageText.text);
            Assert.AreEqual(2, view.Cards.Count(c => c.gameObject.activeSelf), "여섯 장 중 둘째 쪽은 두 장");
            Assert.AreEqual("울타리", TextOf(view.Cards[0], "Name").text);
            Assert.IsTrue(view.Dots.All(d => !d.gameObject.activeSelf), "꾸미기는 단계 점이 없다");
        }

        [Test]
        public void 한_쪽짜리_분류는_쪽_넘김을_감춘다() {
            var view = NewView(new Vector2(640f, 360f));
            var state = new BuildShopState();
            state.SelectTab(ShopTab.Produce);

            view.Show(Content(state), new Vector2(640f, 360f));

            Assert.IsFalse(view.Prev.gameObject.activeSelf);
            Assert.IsFalse(view.Next.gameObject.activeSelf);
            Assert.AreEqual(2, view.Cards.Count(c => c.gameObject.activeSelf));
        }

        [Test]
        public void 가진_재료_줄은_나무_돌_금_순서다() {
            var view = NewView(new Vector2(640f, 360f));

            view.Show(Content(new BuildShopState(), 12, 5, 20), new Vector2(640f, 360f));

            CollectionAssert.AreEqual(new[] { "12", "5", "20" }, view.HaveAmounts.Select(t => t.text).ToArray());
            Assert.AreEqual("가진 재료", view.HaveLabel.text);
        }

        // ---------- 화면 크기 · 겹침
        private static readonly string[] Decor = { "Tab Line", "Frame", "Dim" };

        private List<(string, Rect)> ActiveParts(BuildShopView view) {
            var list = new List<(string, Rect)>();
            foreach (var t in view.Tabs) {
                list.Add((t.name, Box((RectTransform)t.transform)));
            }
            foreach (var c in view.Cards.Where(c => c.gameObject.activeSelf)) {
                list.Add((c.name, Box((RectTransform)c.transform)));
            }
            foreach (var part in new Component[] { view.Close, view.Action, view.Title, view.Name, view.Line2, view.Heading }) {
                list.Add((part.name, Box((RectTransform)part.transform)));
            }
            foreach (var row in view.RowAmounts.Select(a => a.transform.parent).Where(r => r.gameObject.activeSelf)) {
                list.Add((row.name, Box((RectTransform)row)));
            }
            list.Add(("Have", Box((RectTransform)view.Window.Find("Have"))));
            list.Add(("Preview", Box((RectTransform)view.Window.Find("Preview"))));
            return list;
        }

        [TestCase(640f, 360f)]
        [TestCase(360f, 640f)]
        public void 기본_배치는_창이_화면_안에_들어오고_조각끼리_겹치지_않는다(float w, float h) {
            var screen = new Vector2(w, h);
            var view = NewView(screen);
            var state = new BuildShopState();
            state.Select(2, 4);

            view.Show(Content(state, 12, 5, 20), screen);

            var canvasRect = Box((RectTransform)canvasGo.transform);
            var window = Box(view.Window);
            Assert.GreaterOrEqual(window.xMin, canvasRect.xMin - 0.01f);
            Assert.GreaterOrEqual(window.yMin, canvasRect.yMin - 0.01f);
            Assert.LessOrEqual(window.xMax, canvasRect.xMax + 0.01f);
            Assert.LessOrEqual(window.yMax, canvasRect.yMax + 0.01f);
            var parts = ActiveParts(view);
            foreach (var (name, rect) in parts) {
                Assert.GreaterOrEqual(rect.xMin, window.xMin - 0.01f, name);
                Assert.LessOrEqual(rect.xMax, window.xMax + 0.01f, name);
                Assert.GreaterOrEqual(rect.yMin, window.yMin - 0.01f, name);
                Assert.LessOrEqual(rect.yMax, window.yMax + 0.01f, name);
            }
            for (int i = 0; i < parts.Count; i++) {
                for (int j = i + 1; j < parts.Count; j++) {
                    if (parts[i].Item1 == "Title" && parts[j].Item1 == "Close" || parts[i].Item1 == "Close" && parts[j].Item1 == "Title") {
                        continue;   // 제목 글자 자리는 리본 폭 전체
                    }
                    Assert.IsFalse(parts[i].Item2.Overlaps(parts[j].Item2), parts[i].Item1 + " 과 " + parts[j].Item1);
                }
            }
        }

        [Test]
        public void 세로_화면에서는_가진_재료_아래에_자세한_내용이_쌓인다() {
            var screen = new Vector2(360f, 640f);
            var view = NewView(screen);

            view.Show(Content(new BuildShopState()), screen);

            Assert.IsTrue(view.Layout.IsPortrait);
            var have = Box((RectTransform)view.Window.Find("Have"));
            Assert.Less(Box((RectTransform)view.Window.Find("Preview")).yMax, have.yMin + 0.01f, "월드 좌표는 위가 +y — 상자가 아래에 있다");
            Assert.Less(Box((RectTransform)view.Action.transform).yMax, have.yMin);
        }

        [Test]
        public void 세로에서_가로로_돌아오면_가로_자리로_되돌아온다() {
            var view = NewView(new Vector2(640f, 360f));
            var landscape = new Vector2(640f, 360f);
            view.Show(Content(new BuildShopState()), landscape);
            var home = ((RectTransform)view.Cards[1].transform).anchoredPosition;

            view.Show(Content(new BuildShopState()), new Vector2(360f, 640f));
            Assert.AreNotEqual(home, ((RectTransform)view.Cards[1].transform).anchoredPosition);
            view.Show(Content(new BuildShopState()), landscape);

            Assert.AreEqual(home, ((RectTransform)view.Cards[1].transform).anchoredPosition);
        }

        [Test]
        public void 화면이_창보다_작으면_창이_줄어_잘리지_않는다() {
            var screen = new Vector2(500f, 240f);
            var view = NewView(screen);

            view.Show(Content(new BuildShopState()), screen);

            var canvasRect = Box((RectTransform)canvasGo.transform);
            var window = Box(view.Window);
            Assert.LessOrEqual(window.height, canvasRect.height + 0.01f);
            Assert.LessOrEqual(window.width, canvasRect.width + 0.01f);
        }

        [Test]
        public void 닫으면_창이_꺼진다() {
            var view = NewView(new Vector2(640f, 360f));
            view.Show(Content(new BuildShopState()), new Vector2(640f, 360f));
            Assert.IsTrue(view.IsShown);

            view.Hide();

            Assert.IsFalse(view.IsShown);
        }
    }
}
