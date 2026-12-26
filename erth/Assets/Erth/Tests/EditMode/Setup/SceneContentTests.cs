using Erth.Art;
using System;
using System.Linq;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.Tests.Setup {
    /// <summary>▶ 때 보이는 것은 편집 화면에도 놓여 있고, 그림은 프로젝트 창의 파일이어야 한다.</summary>
    public class SceneContentTests {
        [Test]
        public void 타이틀의_주인공은_편집_화면에_보인다() {
            InScene<TitleScreen>("Assets/Scenes/Title.unity", title => {
                AssertVisibleAsset(title.heroImage, "주인공");
            });
        }

        [Test]
        public void 캐릭터_미리보기_단계점_선택지가_편집_화면에_있다() {
            var spec = TestConfig.Load().Look;
            InScene<CharacterCreator>("Assets/Scenes/Character.unity", creator => {
                AssertVisibleAsset(creator.preview, "미리보기");
                Assert.AreEqual(CreatorSteps.All.Count, creator.dotsArea.childCount, "단계 점");
                var options = creator.optionsArea.GetComponentsInChildren<LookOption>(true);
                for (int i = 0; i < Look.PartCount; i++) {
                    var part = (LookPart)i;
                    Assert.AreEqual(Look.CountOf(part, spec), options.Count(o => o.part == part), part + " 선택지");
                }
            });
        }

        [Test]
        public void 프롤로그의_그림과_대화창_조각이_편집_화면에_있다() {
            InScene<PrologueScreen>("Assets/Scenes/Prologue.unity", screen => {
                AssertVisibleAsset(screen.heroImage, "주인공");
                AssertVisibleAsset(screen.fireImage, "모닥불");
                AssertVisibleAsset(screen.grandmaImage, "할머니");
                Assert.IsNotNull(screen.dialogue, "대화창");
                AssertDialoguePieces(screen.dialogue);
            });
        }

        [Test]
        public void 플레이_씬에_대화창_조각이_놓여_있다() {
            InScene<DialogueBox>("Assets/Scenes/Play.unity", AssertDialoguePieces);
        }

        private static void AssertDialoguePieces(DialogueBox box) {
            Assert.IsNotNull(box.panel, "상자");
            Assert.IsNotNull(box.body, "글");
            Assert.IsNotNull(box.portrait, "그림");
            Assert.IsNotNull(box.speakerTag, "이름표");
            Assert.IsNotNull(box.speaker, "이름 글");
            Assert.IsNotNull(box.nextButton, "Next");
            Assert.IsNotNull(box.skipButton, "Skip");
        }

        [Test]
        public void 건설_막대는_플레이_씬에_놓여_있고_그림은_파일이다() {
            var buildings = TestConfig.Load().Buildings;
            InScene<BuildBarView>("Assets/Scenes/Play.unity", view => {
                CollectionAssert.AreEqual(buildings.Select(b => b.Id), view.slots.Select(s => s.buildingId));
                foreach (var slot in view.slots) {
                    AssertVisibleAsset(slot.icon, slot.buildingId);
                }
            });
        }

        [Test]
        public void 건설_막대를_접으면_한_줄만_남고_다시_펴진다() {
            var screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            try {
                var view = BuildBarView.Create(screen.transform, TestConfig.Load().Buildings);
                var grid = view.slots[0].transform.parent.gameObject;

                view.SetCollapsed(true);

                Assert.IsFalse(grid.activeSelf, "건물 칸");
                Assert.IsFalse(view.detail.gameObject.activeSelf, "설명");
                Assert.IsTrue(view.info.gameObject.activeSelf, "할 일 · 비용");
                Assert.AreEqual(20f, view.bar.sizeDelta.y);
                Assert.AreEqual("∧", view.toggle.GetComponentInChildren<Text>().text);

                view.SetCollapsed(false);

                Assert.IsTrue(grid.activeSelf);
                Assert.AreEqual(BuildBarView.Height, view.bar.sizeDelta.y);
                Assert.AreEqual("∨", view.toggle.GetComponentInChildren<Text>().text);
            } finally {
                UnityEngine.Object.DestroyImmediate(screen);
            }
        }

        [TestCase(512f, 288f, true)]
        [TestCase(512f, 384f, true)]
        [TestCase(640f, 360f, false)]
        public void 건설_막대는_화면_안에_들고_이름이_칸을_넘지_않는다(float width, float height, bool touch) {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Erth/Fonts/Galmuri11.ttf");
            UiKit.SetFont(font);
            var screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            try {
                screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)screen.transform).sizeDelta = new Vector2(width, height);
                var view = BuildBarView.Create(screen.transform, TestConfig.Load().Buildings);
                view.SetTouch(touch);
                Canvas.ForceUpdateCanvases();

                Assert.IsNotEmpty(view.slots);
                var area = (RectTransform)screen.transform;
                foreach (var slot in view.slots) {
                    var rect = (RectTransform)slot.transform;
                    var corners = new Vector3[4];
                    rect.GetWorldCorners(corners);
                    foreach (var c in corners) {
                        var p = area.InverseTransformPoint(c);
                        Assert.IsTrue(area.rect.Contains(new Vector2(p.x, p.y)), slot.buildingId + " 화면 밖");
                    }
                    Assert.LessOrEqual(slot.label.preferredWidth, rect.rect.width, slot.buildingId + " 이름 넘침");
                }
            } finally {
                UnityEngine.Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void 타이틀에는_주인공만_있고_모닥불과_할머니가_움직일_그림을_갖는다() {
            InScene<TitleScreen>("Assets/Scenes/Title.unity", title => {
                var names = title.gameObject.scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Image>(true)).Select(i => i.name).ToList();
                CollectionAssert.DoesNotContain(names, "Haru");
                Assert.AreEqual(3, title.fireFrames.Length);
                Assert.AreEqual(2, title.grandmaFrames.Length);
                AssertVisibleAsset(title.fireImage, "모닥불");
                AssertVisibleAsset(title.grandmaImage, "할머니");
                Assert.IsNotEmpty(title.sparks, "불씨");
            });
        }

        [Test]
        public void 타이틀_주인공은_쉬는_동안_제자리에서_할머니와_같은_박자다() {
            var title = new GameObject("title").AddComponent<TitleScreen>();
            title.heroImage = new GameObject("hero", typeof(RectTransform)).AddComponent<Image>();
            title.grandmaImage = new GameObject("grandma", typeof(RectTransform)).AddComponent<Image>();
            var frames = new[] { WorldArt.Grandma(0), WorldArt.Grandma(1) };
            title.grandmaFrames = frames;
            title.SetHero(frames);
            var home = title.heroImage.rectTransform.anchoredPosition;

            for (float t = 0f; t < 1.9f; t += 0.1f) {
                title.Animate(t);

                Assert.AreEqual(home, title.heroImage.rectTransform.anchoredPosition, "주인공이 떠오름");
                Assert.AreSame(title.grandmaImage.sprite, title.heroImage.sprite, "할머니와 박자가 다름");
            }
            title.Animate(1f);
            Assert.AreSame(frames[1], title.heroImage.sprite);

            UnityEngine.Object.DestroyImmediate(title.heroImage.gameObject);
            UnityEngine.Object.DestroyImmediate(title.grandmaImage.gameObject);
            UnityEngine.Object.DestroyImmediate(title.gameObject);
        }

        [Test]
        public void 타이틀_주인공은_누른_곳으로_걸어가서_멈춘다() {
            var title = new GameObject("title").AddComponent<TitleScreen>();
            title.heroImage = new GameObject("hero", typeof(RectTransform)).AddComponent<Image>();
            var rect = title.heroImage.rectTransform;
            rect.anchoredPosition = new Vector2(0f, -120f);
            title.walkSpeed = 50f;

            title.WalkTo(new Vector2(-100f, -120f));
            title.Move(1f);

            Assert.AreEqual(new Vector2(-50f, -120f), rect.anchoredPosition);
            Assert.AreEqual(-1f, rect.localScale.x, "가는 쪽(왼쪽)을 봄");
            Assert.IsTrue(title.IsWalking);

            title.Move(5f);

            Assert.AreEqual(new Vector2(-100f, -120f), rect.anchoredPosition);
            Assert.IsFalse(title.IsWalking);
            Assert.AreEqual(-1f, rect.localScale.x, "멈춘 뒤에도 그쪽");

            UnityEngine.Object.DestroyImmediate(title.heroImage.gameObject);
            UnityEngine.Object.DestroyImmediate(title.gameObject);
        }

        [Test]
        public void 범위_밖을_누르면_가장_가까운_곳으로_간다() {
            var title = new GameObject("title").AddComponent<TitleScreen>();
            title.heroImage = new GameObject("hero", typeof(RectTransform)).AddComponent<Image>();
            title.walkArea = new Rect(-100f, -150f, 200f, 50f);

            title.WalkTo(new Vector2(500f, 500f));
            title.Move(1000f);

            Assert.AreEqual(new Vector2(100f, -100f), title.heroImage.rectTransform.anchoredPosition);

            UnityEngine.Object.DestroyImmediate(title.heroImage.gameObject);
            UnityEngine.Object.DestroyImmediate(title.gameObject);
        }

        // 연결이 끊긴 그림은 실행하면 흰 사각형으로 보인다
        [TestCase("Assets/Scenes/Title.unity")]
        [TestCase("Assets/Scenes/Character.unity")]
        [TestCase("Assets/Scenes/Play.unity")]
        public void 씬이_가리키는_파일이_모두_있다(string scene) {
            var missing = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(scene), "guid: ([0-9a-f]{32})")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct()
                .Where(g => !g.StartsWith("0000000000000000") && AssetDatabase.GUIDToAssetPath(g).Length == 0).ToList();

            CollectionAssert.IsEmpty(missing);
        }

        private static void AssertVisibleAsset(Image image, string who) {
            Assert.IsNotNull(image.sprite, who + " 그림 없음");
            Assert.IsTrue(AssetDatabase.Contains(image.sprite), who + " 그림이 프로젝트 파일이 아님");
            Assert.AreEqual(1f, image.color.a, who + " 투명");
        }

        private static void InScene<T>(string path, Action<T> check) where T : Component {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try {
                var found = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<T>(true)).First(c => c != null);
                check(found);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
