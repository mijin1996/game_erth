using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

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
        public void 목표_창은_폭이_고정이고_긴_글은_줄바꿈으로_높이만_늘어난다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var box = UiKit.Box(canvas.transform, "Quest", Vector2.zero, Vector2.zero, new Vector2(230f, 36f), Color.black).rectTransform;
                var title = UiKit.Label(box, "Title", Vector2.up, Vector2.zero, new Vector2(214f, 16f), 11, TextAnchor.UpperLeft, Color.white, "할 일");
                var body = UiKit.Label(box, "Text", Vector2.up, Vector2.zero, new Vector2(214f, 18f), 12, TextAnchor.UpperLeft, Color.white, "집");

                Hud.FitObjective(box, title, body, 230f, 22f);
                float shortHeight = box.sizeDelta.y;
                Assert.AreEqual(230f, box.sizeDelta.x, "짧은 글도 폭은 그대로");

                body.text = "할머니에게 말을 걸고 꽃밭에 꽃씨를 심어서 물을 주고 마을 사람들에게 꽃다발을 나누어 주기";
                Hud.FitObjective(box, title, body, 230f, 22f);

                Assert.AreEqual(230f, box.sizeDelta.x, "긴 글도 폭은 그대로");
                Assert.Greater(box.sizeDelta.y, shortHeight, "줄바꿈으로 높이가 늘어난다");
                Assert.GreaterOrEqual(body.rectTransform.sizeDelta.y, body.preferredHeight - 0.01f, "글이 상자 밖으로 잘리지 않는다");
                Assert.AreEqual(HorizontalWrapMode.Wrap, body.horizontalOverflow);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 위쪽_안내_글은_목표_창_왼쪽_끝_앞에서_멈춘다() {
            Assert.AreEqual(420f, Hud.ToastWidth(420f, 6f, 400f), "창이 멀면 그대로");
            Assert.AreEqual(156f, Hud.ToastWidth(420f, 6f, 84f), 0.01f);   // 가운데에서 창 왼쪽 끝까지 84 → 양쪽 78씩
            Assert.AreEqual(Hud.ToastMinWidth, Hud.ToastWidth(420f, 6f, -50f), "창이 가운데를 넘어도 최소 폭은 지킨다");
        }

        [Test]
        public void 일정_창이_열리면_목표_창은_그_아래로_밀리고_닫으면_제자리로_돌아온다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                hud.EnsureParts();
                var lv = (RectTransform)hud.lvPanel.transform;
                var goal = (RectTransform)hud.questTitle.transform.parent;
                goal.anchorMin = goal.anchorMax = lv.anchorMin;
                goal.pivot = lv.pivot;
                goal.anchoredPosition = lv.anchoredPosition;   // 같은 자리에 겹쳐 놓았다
                hud.requestBox.SetActive(false);
                hud.lvPanel.SetActive(true);
                goal.gameObject.SetActive(true);
                hud.RememberPanelHomes();

                hud.ArrangePanels(true);
                Assert.IsFalse(Overlap(lv, goal), "두 창이 겹치지 않는다");
                Assert.Less(goal.anchoredPosition.y, lv.anchoredPosition.y, "목표 창이 아래로");

                hud.ArrangePanels(false);
                Assert.AreEqual(lv.anchoredPosition, goal.anchoredPosition, "일정을 닫으면 제자리");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        private static bool Overlap(RectTransform a, RectTransform b) {
            var ca = new Vector3[4];
            var cb = new Vector3[4];
            a.GetWorldCorners(ca);
            b.GetWorldCorners(cb);
            return ca[0].x < cb[2].x && cb[0].x < ca[2].x && ca[0].y < cb[2].y && cb[0].y < ca[2].y;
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
    
        private static (GameObject go, GameObject canvas, Hud hud) MakeHud() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            var hud = go.AddComponent<Hud>();
            hud.canvas = canvas.AddComponent<Canvas>();
            hud.CreateLayout(canvas.transform);
            return (go, canvas, hud);
        }

        [Test]
        public void 기록_버튼은_설정_버튼_바로_왼쪽에_같은_크기로_있고_책_그림이_있다() {
            var (go, canvas, hud) = MakeHud();
            try {
                Assert.IsNotNull(hud.recordButton);
                Assert.AreEqual(Hud.RecordButtonName, hud.recordButton.name);
                var record = (RectTransform)hud.recordButton.transform;
                var settings = (RectTransform)hud.settingsButton.transform;
                Assert.AreEqual(settings.anchorMin, record.anchorMin);
                Assert.AreEqual(settings.sizeDelta, record.sizeDelta);
                Assert.AreEqual(settings.anchoredPosition.y, record.anchoredPosition.y, 0.001f);
                float gap = settings.anchoredPosition.x - record.anchoredPosition.x - record.sizeDelta.x;   // 오른쪽 기준 앵커: 왼쪽일수록 더 음수
                Assert.AreEqual(Hud.RecordGap, gap, 0.001f, "두 버튼 사이 틈");
                Assert.IsNotNull(record.Find(Hud.RecordIconName), "책 그림");
                Assert.IsFalse(hud.EnsureRecordButton(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 씬에_놓은_기록_버튼은_위치와_크기를_덮어쓰지_않는다() {
            var (go, canvas, hud) = MakeHud();
            try {
                var record = (RectTransform)hud.recordButton.transform;
                record.anchoredPosition = new Vector2(-99f, 77f);
                record.sizeDelta = new Vector2(30f, 25f);
                var first = hud.recordButton;
                hud.recordButton = null;   // 실행 때 필드가 비어도 이름으로 찾아 쓴다

                bool created = hud.EnsureRecordButton();
                hud.EnsureParts();

                Assert.IsFalse(created);
                Assert.AreSame(first, hud.recordButton);
                Assert.AreEqual(new Vector2(-99f, 77f), record.anchoredPosition);
                Assert.AreEqual(new Vector2(30f, 25f), record.sizeDelta);
                Assert.AreEqual(1, canvas.transform.GetComponentsInChildren<Button>(true).Count(b => b.name == Hud.RecordButtonName));
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 기록_버튼은_일시정지_창을_거치지_않고_게임_중에_바로_연다() {
            Assert.IsFalse(Overlays.CanOpenRecordFrom(isRunning: false, isPaused: false, hasBlocker: false));
            Assert.IsFalse(Overlays.CanOpenRecordFrom(isRunning: true, isPaused: true, hasBlocker: false), "일시정지 중에는 안 연다");
            Assert.IsFalse(Overlays.CanOpenRecordFrom(isRunning: true, isPaused: false, hasBlocker: true), "대화 · 건설 · 가림 창 중에는 안 연다");
            Assert.IsTrue(Overlays.CanOpenRecordFrom(isRunning: true, isPaused: false, hasBlocker: false));
        }

        [Test]
        public void 편지는_의뢰가_없어도_흐려지지_않고_씬에_구운_색_그대로다() {
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            Assert.IsNull(typeof(Hud).GetMethod("MailAlpha", flags), "편지를 흐리게 하는 규칙은 없다");
            Assert.IsNull(typeof(Hud).GetField("MailDimAlpha", flags));
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try {
                var hud = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Hud>(true)).First();
                foreach (var group in hud.questButton.GetComponentsInParent<CanvasGroup>(true).Concat(hud.questButton.GetComponentsInChildren<CanvasGroup>(true))) {
                    Assert.AreEqual(1f, group.alpha, 0.0001f, "씬에 흐린 알파가 저장돼 있다: " + group.name);
                }
                foreach (var image in hud.questButton.GetComponentsInChildren<Image>(true).Where(i => i.name == "Mail Icon")) {
                    Assert.AreEqual(1f, image.color.a, 0.0001f);
                }
            } finally {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 새_의뢰_편지는_짧게_흔들리고_곧_멈춘다() {
            Assert.AreNotEqual(0f, Hud.MailShake(0.0f));
            Assert.AreEqual(0f, Hud.MailShake(0.9f));
        }

        [Test]
        public void 갈라진_화면에서는_2P_체력_칸이_오른쪽_화면_왼쪽_위로_간다() {
            Assert.AreEqual(Hud.PlayerPanelHome(1), Hud.PlayerPanelPos(1, false), "합쳐졌을 땐 1P 아래");
            Assert.AreEqual(new Vector2(0.5f, 1f), Hud.PlayerPanelAnchor(1, true));
            Assert.Greater(Hud.PlayerPanelPos(1, true).x, 0f, "가운데 선에서 조금 띄운다");
            Assert.AreEqual(Hud.PlayerPanelHome(0), Hud.PlayerPanelPos(0, true), "1P 는 그대로");
        }
    }
}
