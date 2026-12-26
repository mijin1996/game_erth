using System.Collections.Generic;
using System.Linq;
using Erth.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>씬 값을 실제 플레이 값으로 굽는 규칙: 다른 값만 맞추고, 굽고 나면 다시 읽어도 같으며, 펼쳐 둔 창의 자리는 그대로.</summary>
    public class UiLayoutBakeTests {
        private GameObject canvas;
        private RectTransform panel, button, label, twin0, twin1;

        [SetUp]
        public void SetUp() {
            canvas = new GameObject("BakeTestCanvas", typeof(RectTransform), typeof(Canvas));
            panel = Child(canvas.transform, "Pause Panel", new Vector2(1500f, -700f), new Vector2(0f, 0f));
            button = Child(panel, "Resume", new Vector2(10f, 20f), new Vector2(100f, 30f));
            label = Child(button, "Text", Vector2.zero, new Vector2(100f, 30f));
            label.gameObject.AddComponent<Text>().fontSize = 14;
            twin0 = Child(panel, "Twin", new Vector2(1f, 1f), new Vector2(5f, 5f));
            twin1 = Child(panel, "Twin", new Vector2(2f, 2f), new Vector2(6f, 6f));
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(canvas);
        }

        private static RectTransform Child(Transform parent, string name, Vector2 pos, Vector2 size) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        private UiLayoutSnapshot Read() {
            return UiLayoutSnapshot.Capture(new[] { canvas.transform });
        }

        private HashSet<string> Spread() {
            return new HashSet<string> { UiLayoutSnapshot.PathOf(panel) };
        }

        // 실행 때 코드가 덮어쓰는 일을 흉내: 버튼 · 글자 · 창 뿌리의 자리를 바꾼다
        private void PlayOverrides() {
            panel.anchoredPosition = Vector2.zero;   // 제자리로 (펼침 자리 해제)
            button.anchorMin = button.anchorMax = button.pivot = new Vector2(0.5f, 0.5f);
            button.anchoredPosition = new Vector2(0f, 90f);
            button.sizeDelta = new Vector2(220f, 34f);
            label.GetComponent<Text>().fontSize = 16;
        }

        [Test]
        public void 같은_이름_형제도_길이_겹치지_않는다() {
            var snap = Read();

            Assert.AreNotEqual(UiLayoutSnapshot.PathOf(twin0), UiLayoutSnapshot.PathOf(twin1));
            Assert.AreEqual(snap.rects.Count, snap.rects.Select(r => r.path).Distinct().Count());
        }

        [Test]
        public void 값이_같으면_차이도_맞출_것도_없다() {
            var same = UiLayoutBake.Compare(Read(), Read(), Spread());

            Assert.IsEmpty(same);
            Assert.IsEmpty(UiLayoutBake.Apply(SceneManager.GetActiveScene(), same));
        }

        [Test]
        public void 굽고_나면_다시_읽은_값이_플레이_값과_같다() {
            var scene = Read();
            PlayOverrides();
            var play = Read();
            RestoreSceneValues(scene);
            var changes = UiLayoutBake.Compare(Read(), play, Spread());

            var applied = UiLayoutBake.Apply(SceneManager.GetActiveScene(), changes);

            Assert.AreEqual(2, applied.Count, "버튼과 글자만 다르다");
            Assert.IsEmpty(UiLayoutBake.Compare(Read(), play, Spread()), "굽고 다시 읽으면 같다");
            Assert.AreEqual(new Vector2(0f, 90f), button.anchoredPosition);
            Assert.AreEqual(16, label.GetComponent<Text>().fontSize);
        }

        [Test]
        public void 두_번_구워도_두_번째는_바꿀_것이_없다() {
            var scene = Read();
            PlayOverrides();
            var play = Read();
            RestoreSceneValues(scene);
            UiLayoutBake.Apply(SceneManager.GetActiveScene(), UiLayoutBake.Compare(Read(), play, Spread()));

            var again = UiLayoutBake.Compare(Read(), play, Spread());

            Assert.IsEmpty(again);
            Assert.IsEmpty(UiLayoutBake.Apply(SceneManager.GetActiveScene(), again));
        }

        [Test]
        public void 펼쳐_둔_창의_자리는_굽지_않는다() {
            var scene = Read();
            PlayOverrides();
            var play = Read();
            RestoreSceneValues(scene);

            UiLayoutBake.Apply(SceneManager.GetActiveScene(), UiLayoutBake.Compare(Read(), play, Spread()));

            Assert.AreEqual(new Vector2(1500f, -700f), panel.anchoredPosition, "펼침 자리는 그대로");
        }

        [Test]
        public void 펼침_목록에_없으면_창_자리도_다른_값으로_본다() {
            var scene = Read();
            PlayOverrides();
            var play = Read();
            RestoreSceneValues(scene);

            var changes = UiLayoutBake.Compare(Read(), play, new HashSet<string>());

            Assert.IsTrue(changes.Any(c => c.path == UiLayoutSnapshot.PathOf(panel)));
        }

        [Test]
        public void 켜짐과_꺼짐은_차이로_보지_않는다() {
            var scene = Read();
            panel.gameObject.SetActive(false);

            Assert.IsEmpty(UiLayoutBake.Compare(scene, Read(), Spread()));
        }

        [Test]
        public void 플레이에서만_생기는_칸은_씬에_없다고_알려_준다() {
            var scene = Read();
            Child(panel, "Window Frame", Vector2.zero, Vector2.zero);
            var play = Read();

            CollectionAssert.AreEqual(new[] { UiLayoutSnapshot.PathOf(panel.Find("Window Frame")) }, play.PathsMissingIn(scene));
        }

        [Test]
        public void 구울_때의_기준_해상도는_640x360_이다() {
            Assert.IsTrue(UiLayoutBake.IsBakeSize(new Vector2(640f, 360f)));
            Assert.IsFalse(UiLayoutBake.IsBakeSize(new Vector2(800f, 360f)));
            Assert.IsTrue(UiLayoutBake.IsBakeSize(Vector2.zero), "꺼진 캔버스는 크기가 없다");
        }

        [Test]
        public void 플레이_씬의_펼침_창을_모두_찾고_칸_길이_겹치지_않는다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var roots = UiLayoutBake.SpreadRoots(scene);
                var snap = UiLayoutSnapshot.Capture(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas).Select(c => c.transform));

                Assert.GreaterOrEqual(roots.Count, 9, "일시정지 · 설정 · 도감 · 끝 · 잠자기 · 정산 · 큰 목표 · 이야기책 · 상점 · 옷장");
                foreach (var path in roots) {
                    Assert.IsNotNull(snap.Find(path), path);
                }
                Assert.AreEqual(snap.rects.Count, snap.rects.Select(r => r.path).Distinct().Count());
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private void RestoreSceneValues(UiLayoutSnapshot scene) {
            foreach (var r in canvas.GetComponentsInChildren<RectTransform>(true)) {
                var e = scene.Find(UiLayoutSnapshot.PathOf(r));
                if (e == null) {
                    continue;
                }
                r.anchorMin = e.anchorMin;
                r.anchorMax = e.anchorMax;
                r.pivot = e.pivot;
                r.anchoredPosition = e.anchoredPosition;
                r.sizeDelta = e.sizeDelta;
                r.localScale = e.localScale;
                var t = r.GetComponent<Text>();
                if (t != null) {
                    t.fontSize = e.fontSize;
                }
            }
        }
    }
}
