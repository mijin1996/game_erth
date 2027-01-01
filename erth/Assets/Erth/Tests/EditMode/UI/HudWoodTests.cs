using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>상시 화면(HUD)의 나무 틀 — 입히기 · 되풀이 · 위치 유지 · 글자색 · 리본 · 막대 · 화면 안.</summary>
    public class HudWoodTests {
        private GameObject go, canvasGo;

        private Hud NewHud(bool wood) {
            go = new GameObject("hud");
            canvasGo = new GameObject("canvas", typeof(RectTransform));
            var hud = go.AddComponent<Hud>();
            hud.canvas = canvasGo.AddComponent<Canvas>();
            hud.CreateLayout(canvasGo.transform);
            if (!wood) {
                // 옛 씬처럼 어두운 상자 그림으로 되돌린다
                foreach (var img in canvasGo.GetComponentsInChildren<Image>(true)) {
                    if (img.name == HudWood.RibbonName) {
                        Object.DestroyImmediate(img.gameObject);
                    } else if (img.gameObject == hud.toast.transform.parent.gameObject) {
                        Object.DestroyImmediate(img);
                    } else if (HudWood.IsSkinned(img)) {
                        img.sprite = UiKit.Theme.Panel;
                    }
                }
                foreach (var t in canvasGo.GetComponentsInChildren<Text>(true)) {
                    if (t.GetComponentInParent<Button>(true) == null) {
                        t.color = t == hud.questTitle ? UiKit.Gold : UiKit.Paper;
                    }
                }
            }
            return hud;
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(canvasGo);
        }

        private static Image Back(Component c) => c.transform.GetComponent<Image>();

        [Test]
        public void 새로_만든_HUD의_상자는_나무_틀이고_막대는_막대_틀이다() {
            var hud = NewHud(true);

            foreach (var p in hud.panels) {
                Assert.AreEqual(HudWood.FrameKey, Back(p.Root.transform).sprite.name, "체력 칸");
                Assert.AreEqual(HudWood.BarKey, Back(p.Hp.transform.parent).sprite.name, "체력 막대 틀");
                Assert.AreEqual(HudWood.BarKey, Back(p.Mana.transform.parent).sprite.name, "마나 막대 틀");
            }
            Assert.AreEqual(HudWood.FrameKey, Back(hud.woodText.transform.parent).sprite.name, "자원");
            Assert.AreEqual(HudWood.FrameKey, Back(hud.requestBox.transform).sprite.name, "편지");
            Assert.AreEqual(HudWood.FrameKey, Back(hud.questTitle.transform.parent).sprite.name, "목표");
            Assert.AreEqual(HudWood.BarKey, Back(hud.bossFill.transform.parent).sprite.name, "수호자 막대 틀");
            Assert.AreEqual(HudWood.ButtonKey, Back(hud.settingsButton.transform).sprite.name, "설정 버튼");
            Assert.AreEqual(HudWood.ButtonKey, Back(hud.recordButton.transform).sprite.name, "기록 버튼");
        }

        [Test]
        public void 입히기는_위치_크기_켜짐을_그대로_두고_되풀이하면_바뀌는_것이_없다() {
            var hud = NewHud(false);
            var before = canvasGo.GetComponentsInChildren<RectTransform>(true)
                .Select(r => (r.name, r.anchoredPosition, r.sizeDelta, r.gameObject.activeSelf)).ToList();

            int first = HudWood.SkinAll(hud, null);
            int second = HudWood.SkinAll(hud, null);

            Assert.Greater(first, 0);
            Assert.AreEqual(0, second, "다시 눌러도 같다");
            // 리본 한 조각만 새로 생긴다 — 있던 것은 그대로
            var after = canvasGo.GetComponentsInChildren<RectTransform>(true)
                .Where(r => r.name != HudWood.RibbonName)
                .Select(r => (r.name, r.anchoredPosition, r.sizeDelta, r.gameObject.activeSelf)).ToList();
            Assert.AreEqual(before, after);
        }

        [Test]
        public void 하이어라키에서_다른_그림으로_바꾼_칸은_입히지_않는다() {
            var hud = NewHud(false);
            var mine = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            mine.name = "my_panel";
            var box = Back(hud.panels[0].Root.transform);
            box.sprite = mine;

            HudWood.SkinAll(hud, null);

            Assert.AreEqual("my_panel", box.sprite.name);
            Object.DestroyImmediate(mine);
        }

        [Test]
        public void 종이_위_글자는_짙은_갈색이고_밝은_종이색_글자는_남지_않는다() {
            var hud = NewHud(false);
            HudWood.SkinAll(hud, null);

            Assert.AreEqual(HudWood.Ink, hud.woodText.color);
            Assert.AreEqual(HudWood.Ink, hud.clock.color);
            Assert.AreEqual(HudWood.Ink, hud.requestRows[0].color);
            foreach (var t in hud.woodText.transform.parent.GetComponentsInChildren<Text>(true)) {
                Assert.Less(t.color.grayscale, 0.5f, t.name + " 은 종이 위에서 읽혀야 한다");
            }
        }

        [Test]
        public void 목표_제목은_빨간_리본_위_흰_글자이고_리본은_한_번만_생긴다() {
            var hud = NewHud(false);

            HudWood.SkinAll(hud, null);
            HudWood.SkinAll(hud, null);

            var box = hud.questTitle.transform.parent;
            var ribbons = box.Cast<Transform>().Where(t => t.name == HudWood.RibbonName).ToList();
            Assert.AreEqual(1, ribbons.Count);
            Assert.AreEqual(HudWood.RibbonKey, ribbons[0].GetComponent<Image>().sprite.name);
            Assert.Less(ribbons[0].GetSiblingIndex(), hud.questTitle.transform.GetSiblingIndex(), "리본이 글자 뒤에");
            Assert.AreEqual(Color.white, hud.questTitle.color);
        }

        [Test]
        public void 목표_줄은_종이_위에서_끝낸_줄_초록_지금_짙은_갈색_남은_줄_흐린_갈색이다() {
            var done = GoalList.RowColor(GoalKind.Done, true);
            var now = GoalList.RowColor(GoalKind.Current, true);
            var next = GoalList.RowColor(GoalKind.Upcoming, true);

            Assert.AreEqual(HudWood.Ink, now);
            Assert.AreNotEqual(done, now);
            Assert.Greater(done.g, done.r, "초록");
            Assert.Greater(done.g, done.b);
            Assert.AreNotEqual(next, now);
            foreach (var c in new[] { done, now, next }) {
                Assert.Less(c.grayscale, 0.6f, "종이(밝은 색) 위에서 읽힌다");
            }
            Assert.AreEqual(UiKit.Good, GoalList.RowColor(GoalKind.Done, false), "어두운 창은 그대로");
            Assert.AreEqual(GoalList.MarkSize(GoalKind.Done) > GoalList.MarkSize(GoalKind.Current), true, "☑ □ 크기 맞춤 규칙 유지");
        }

        [Test]
        public void 막대_틀을_입혀도_채움은_값_비율이고_틀_안에_있고_30퍼센트_이하는_빨갛다() {
            var hud = NewHud(false);
            HudWood.SkinAll(hud, null);
            var hp = hud.panels[0].Hp;

            Hud.ShowHp(hp, 5, 10);
            Assert.AreEqual(0.5f, hp.fillAmount, 0.001f);
            Assert.AreEqual(UiKit.Good, hp.color);
            Hud.ShowHp(hp, 3, 10);
            Assert.AreEqual(UiKit.Bad, hp.color);
            Hud.ShowHp(hp, 0, 10);
            Assert.AreEqual(0f, hp.fillAmount);
            Assert.AreEqual(Image.Type.Filled, hp.type);
            Assert.IsTrue(hp.enabled && hp.gameObject.activeInHierarchy, "체력 막대는 숨지 않는다");
            Assert.Greater(hp.color.a, 0.99f);
            // 채움은 틀의 자식이라 틀 위에 그려진다
            Assert.AreEqual(hp.transform.parent, hp.rectTransform.parent);
        }

        [Test]
        public void 체력_칸은_나무_틀을_입혀도_기준_화면_안에_있다() {
            var hud = NewHud(false);
            HudWood.SkinAll(hud, null);
            hud.PlacePlayerPanels();

            foreach (var p in hud.panels) {
                var r = (RectTransform)p.Root.transform;
                Assert.IsTrue(Hud.IsInsideScreen(r.anchoredPosition, r.sizeDelta, UiKit.ReferenceResolution), r.name);
            }
        }

        [Test]
        public void 입히기는_아무것도_숨기거나_끄지_않는다() {
            var hud = NewHud(false);
            var active = canvasGo.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => t.gameObject.activeSelf);

            HudWood.SkinAll(hud, null);

            foreach (var kv in active) {
                Assert.AreEqual(kv.Value, kv.Key.gameObject.activeSelf, kv.Key.name);
            }
            foreach (var img in canvasGo.GetComponentsInChildren<Image>(true).Where(i => HudWood.IsSkinned(i))) {
                Assert.AreEqual(1f, img.color.a, img.name + " 틀은 반투명이 아니다");
            }
        }

        [Test]
        public void 알림_바탕은_글이_있을_때만_보이고_글과_함께_흐려진다() {
            var hud = NewHud(false);
            HudWood.SkinAll(hud, null);
            var back = Back(hud.toast.transform.parent);
            Assert.AreEqual(HudWood.PaperKey, back.sprite.name);

            hud.toast.text = "";
            HudWood.ShowToastBack(back, hud.toast);
            Assert.IsFalse(back.enabled);

            hud.toast.text = "새 이웃이 왔어요";
            hud.toast.color = new Color(1f, 1f, 1f, 0.5f);
            HudWood.ShowToastBack(back, hud.toast);
            Assert.IsTrue(back.enabled);
            Assert.AreEqual(0.5f, back.color.a, 0.001f);
        }

        [Test]
        public void 읽기_좋은_색은_어두운_창_색을_종이_위_색으로_바꾸고_투명도는_둔다() {
            var gold = new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.4f);

            Assert.AreEqual(HudWood.Ink, HudWood.Readable(UiKit.Paper, true));
            Assert.AreEqual(HudWood.InkGood, HudWood.Readable(UiKit.Good, true));
            Assert.AreEqual(HudWood.InkBad, HudWood.Readable(UiKit.Bad, true));
            Assert.AreEqual(0.4f, HudWood.Readable(gold, true).a, 0.001f);
            Assert.AreEqual(UiKit.Paper, HudWood.Readable(UiKit.Paper, false), "어두운 창은 그대로");
            var custom = new Color(0.1f, 0.2f, 0.3f);
            Assert.AreEqual(custom, HudWood.Readable(custom, true), "모르는 색은 그대로");
        }
    }
}
