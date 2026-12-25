using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class HudLayoutTests {
        [Test]
        public void 날짜와_행사는_Lv_토글_안에_있고_두_번_옮기지_않는다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);

                Assert.AreSame(hud.lvPanel.transform, hud.clock.transform.parent);
                Assert.AreSame(hud.lvPanel.transform, hud.eventText.transform.parent);
                Assert.Greater(((RectTransform)hud.panels[0].Root.transform).anchoredPosition.y,
                    ((RectTransform)hud.panels[1].Root.transform).anchoredPosition.y);
                Assert.IsFalse(hud.EnsureCompactLayout(), "두 번 옮기지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 목표_창은_느낌표_자리에서_열린다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);


                hud.PlaceObjective();
                var box = (RectTransform)hud.questTitle.transform.parent;
                var mark = (RectTransform)hud.objectiveButton.transform;
                Assert.AreEqual(mark.anchorMin, box.anchorMin);
                Assert.AreEqual(mark.pivot, box.pivot);
                Assert.AreEqual(mark.anchoredPosition, box.anchoredPosition);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 편집_화면의_목표_창은_게임처럼_목록_예시를_보인다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                float width = ((RectTransform)hud.questTitle.transform.parent).sizeDelta.x;

                Assert.IsTrue(hud.EnsureObjectivePreview());

                StringAssert.Contains("☑", hud.questText.text);
                Assert.AreEqual(width, ((RectTransform)hud.questTitle.transform.parent).sizeDelta.x);
                Assert.IsFalse(hud.EnsureObjectivePreview(), "두 번 바꾸지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 닫기_버튼은_창의_오른쪽_위_X_이고_놓인_뒤에는_옮기지_않는다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var b = UiKit.MakeButton(canvas.transform, "NotYet", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 26f), "아직", null);

                Assert.IsTrue(UiKit.DockClose(b));
                var r = (RectTransform)b.transform;
                Assert.AreEqual(Vector2.one, r.anchorMin);
                Assert.AreEqual(Vector2.one, r.pivot);
                Assert.AreEqual("X", b.GetComponentInChildren<UnityEngine.UI.Text>(true).text);

                r.anchoredPosition = new Vector2(-30f, -8f);
                Assert.IsFalse(UiKit.DockClose(b));
                Assert.AreEqual(new Vector2(-30f, -8f), r.anchoredPosition);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 완성한_페이지는_체크_한_줄이고_아직이면_목표가_붙는다() {
            string done = Overlays.StoryLine(true, "꽃", "꽃밭 3개 심기");
            string todo = Overlays.StoryLine(false, "꽃", "꽃밭 3개 심기");

            StringAssert.Contains("☑ 꽃", done);
            StringAssert.DoesNotContain("\n", done);
            StringAssert.Contains("□ 꽃", todo);
            StringAssert.Contains("꽃밭 3개 심기", todo);
        }

        [Test]
        public void 숲의_이야기는_네_쪽을_한_번에_보여_준다() {
            var text = Erth.Game.StoryLines(new[] { "꽃", "빵", "반딧불", "수호자" }, new[] { true, false, false, false }, 1, "빵 짓기 0/1");

            Assert.AreEqual("☑ 꽃\n<size=10>▶</size> 빵 짓기 0/1\n<size=10>□</size> 반딧불\n<size=10>□</size> 수호자", text);
        }

        [Test]
        public void 목표_배경은_글보다_넓어지지_않는다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var box = UiKit.Box(canvas.transform, "Quest", Vector2.zero, Vector2.zero, new Vector2(230f, 36f), Color.black).rectTransform;
                var title = UiKit.Label(box, "Title", Vector2.up, Vector2.zero, new Vector2(214f, 16f), 11, TextAnchor.UpperLeft, Color.white, "할 일");
                var body = UiKit.Label(box, "Text", Vector2.up, Vector2.zero, new Vector2(214f, 18f), 12, TextAnchor.UpperLeft, Color.white, "집");

                Hud.FitObjective(box, title, body, 230f, 22f);

                Assert.Less(box.sizeDelta.x, 230f);
                Assert.GreaterOrEqual(box.sizeDelta.y, 36f);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 지난_목표는_끝낸_안내와_끝낸_이야기_쪽이_순서대로다() {
            var list = Erth.Game.DoneObjectives(Erth.Domain.Service.GuideStep.House, new[] { "꽃", "빵" }, new[] { true, false });

            CollectionAssert.AreEqual(new[] { "할머니에게 말 걸기", "꽃밭 심기", "꽃" }, list);
            CollectionAssert.IsEmpty(Erth.Game.DoneObjectives(Erth.Domain.Service.GuideStep.Off, new[] { "꽃" }, new[] { false }));
        }

        [Test]
        public void 목표_창에는_이전_다음_버튼이_한_쌍_있다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);

                Assert.AreSame(hud.questTitle.transform.parent, hud.objectivePrev.transform.parent);
                Assert.AreSame(hud.questTitle.transform.parent, hud.objectiveNext.transform.parent);
                Assert.IsFalse(hud.EnsureObjectiveArrows(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 의뢰_아이콘은_접힌_선이_있는_봉투와_빨간_점이다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                var face = hud.questButton.transform;

                Assert.IsNotNull(face.Find("Mail Icon").GetComponent<UnityEngine.UI.Image>().sprite);
                Assert.IsNull(face.Find("Envelope Border"));
                Assert.IsNotNull(hud.questDot);
                Assert.IsFalse(hud.EnsureEnvelope(), "두 번 그리지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 설정_버튼은_오른쪽_아래에_하나_있다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);

                Assert.IsNotNull(hud.settingsButton);
                Assert.AreEqual(new Vector2(1f, 0f), ((RectTransform)hud.settingsButton.transform).anchorMin);
                Assert.IsFalse(hud.EnsureSettingsButton(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    
        [Test]
        public void 편지는_의뢰가_없어도_보이되_어둡다() {
            Assert.AreEqual(1f, Hud.MailAlpha(true), 0.001f);
            Assert.Less(Hud.MailAlpha(false), 0.5f);
            Assert.Greater(Hud.MailAlpha(false), 0f);
        }

        [Test]
        public void 새_의뢰_편지는_짧게_흔들리고_곧_멈춘다() {
            Assert.AreNotEqual(0f, Hud.MailShake(0.0f));
            Assert.AreEqual(0f, Hud.MailShake(0.9f));
        }
    }
}
