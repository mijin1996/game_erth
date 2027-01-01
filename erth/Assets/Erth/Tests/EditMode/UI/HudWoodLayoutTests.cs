using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>상시 화면(HUD)의 배치 — 체력 · 날짜 · 자원 · 편지 · 목표 · 안내 글이 어떤 조합으로 열려도 서로 겹치지 않는다.</summary>
    public class HudWoodLayoutTests {
        private GameObject go, canvasGo;

        private Hud NewHud(float width, float height) {
            go = new GameObject("hud");
            canvasGo = new GameObject("canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;   // 편집 화면 시험에서도 화면 크기를 정할 수 있게
            var space = (RectTransform)canvasGo.transform;
            space.sizeDelta = new Vector2(width, height);
            var hud = go.AddComponent<Hud>();
            hud.canvas = canvas;
            hud.CreateLayout(canvasGo.transform);
            hud.EnsureParts();
            return hud;
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(canvasGo);
        }

        private static void Open(Hud hud, bool twoPlayers, bool lv, bool mail) {
            hud.panels[1].Root.SetActive(twoPlayers);
            hud.lvPanel.SetActive(lv);
            hud.requestBox.SetActive(mail);
            hud.questTitle.transform.parent.gameObject.SetActive(true);
            hud.toast.text = "새 이웃 '보리'가 도착했어요";
            hud.toast.transform.parent.GetComponent<Image>().enabled = true;
            hud.bossBar.SetActive(false);
            Canvas.ForceUpdateCanvases();
            hud.RememberPanelHomes();
            hud.ArrangePanels(lv);
            Canvas.ForceUpdateCanvases();
            hud.FitToastWidth();
            Canvas.ForceUpdateCanvases();
        }

        private static Rect Box(RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        private static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        private static List<(string, RectTransform)> Parts(Hud hud, bool mail) {
            var list = new List<(string, RectTransform)> {
                ("1P 체력", (RectTransform)hud.panels[0].Root.transform),
                ("목표 창", (RectTransform)hud.questTitle.transform.parent),
                ("목표 아이콘", (RectTransform)hud.objectiveButton.transform),
                ("날짜 창", (RectTransform)hud.lvPanel.transform),
                ("달력 아이콘", (RectTransform)hud.lvArrow.transform.parent),
                ("편지 아이콘", (RectTransform)hud.questButton.transform),
                ("안내 글", (RectTransform)hud.toast.transform.parent),
                ("자원", (RectTransform)hud.woodText.transform.parent),
            };
            if (hud.panels[1].Root.activeSelf) {
                list.Add(("2P 체력", (RectTransform)hud.panels[1].Root.transform));
            }
            if (mail) {
                list.Add(("의뢰 창", (RectTransform)hud.requestBox.transform));
            }
            return list;
        }

        private static void AssertNoOverlap(Hud hud, bool mail, string mode) {
            var parts = Parts(hud, mail);
            for (int i = 0; i < parts.Count; i++) {
                for (int j = i + 1; j < parts.Count; j++) {
                    var (an, a) = parts[i];
                    var (bn, b) = parts[j];
                    bool goalPair = (an == "목표 창" && bn == "목표 아이콘") || (an == "날짜 창" && bn == "달력 아이콘");   // 아이콘 바로 아래/그 자리에서 열리는 짝
                    if (goalPair || !a.gameObject.activeInHierarchy || !b.gameObject.activeInHierarchy) {
                        continue;
                    }
                    Assert.IsFalse(Overlap(Box(a), Box(b)), mode + ": " + an + " 와 " + bn + " 가 겹친다 " + Box(a) + " " + Box(b));
                }
            }
        }

        [TestCase(640f, 360f, false, true, false)]
        [TestCase(640f, 360f, false, true, true)]
        [TestCase(640f, 360f, true, false, false)]
        [TestCase(640f, 360f, true, true, true)]
        [TestCase(640f, 360f, false, false, false)]
        public void 창이_어떤_조합으로_열려도_서로_겹치지_않는다(float w, float h, bool twoPlayers, bool lv, bool mail) {
            var hud = NewHud(w, h);

            Open(hud, twoPlayers, lv, mail);

            AssertNoOverlap(hud, mail, string.Format("2인 {0} · 날짜 {1} · 편지 {2}", twoPlayers, lv, mail));
        }

        [Test]
        public void 안내_글은_왼쪽_체력_칸_앞에서도_멈춘다() {
            var hud = NewHud(640f, 360f);
            Open(hud, false, false, false);
            var area = (RectTransform)hud.toast.transform.parent;
            var hp = (RectTransform)hud.panels[0].Root.transform;

            Assert.IsFalse(Overlap(Box(area), Box(hp)));
            Assert.GreaterOrEqual(area.rect.width, Hud.ToastMinWidth);
        }

        [Test]
        public void 둘이서_하면_2P_체력_칸이_보이고_목표_아이콘은_그_아래에_닫으면_제자리로_돌아온다() {
            var hud = NewHud(640f, 360f);
            var goalButton = (RectTransform)hud.objectiveButton.transform;
            hud.panels[1].Root.SetActive(false);
            hud.RememberPanelHomes();
            var home = goalButton.anchoredPosition;

            Open(hud, true, false, false);
            Assert.Less(goalButton.anchoredPosition.y, home.y, "아래로 밀린다");

            hud.panels[1].Root.SetActive(false);
            hud.ArrangePanels(false);
            Assert.AreEqual(home, goalButton.anchoredPosition);
        }

        [Test]
        public void 새로_만든_HUD에서_체력_막대는_보이고_쓰러짐_막대는_숨어_있다() {
            var hud = NewHud(640f, 360f);

            Assert.IsTrue(hud.panels[0].Hp.enabled && hud.panels[0].Hp.gameObject.activeInHierarchy);
            foreach (var p in hud.panels) {
                Assert.IsFalse(p.Down.gameObject.activeSelf, "쓰러지기 전에는 막대 테두리가 보이지 않는다");
            }
        }

        [Test]
        public void 메뉴는_옛_높이의_안내_칸만_올리고_직접_옮긴_자리는_그대로_둔다() {
            var hud = NewHud(640f, 360f);
            var area = (RectTransform)hud.toast.transform.parent;
            area.anchoredPosition = new Vector2(0f, -72f);   // 옛 씬 값

            Assert.Greater(HudWood.SkinAll(hud, null), 0);
            Assert.AreEqual(Hud.ToastPos, area.anchoredPosition, "겹치지 않는 높이로");

            area.anchoredPosition = new Vector2(30f, -90f);   // 직접 옮긴 값
            HudWood.SkinAll(hud, null);
            Assert.AreEqual(new Vector2(30f, -90f), area.anchoredPosition);
        }
    }
}
