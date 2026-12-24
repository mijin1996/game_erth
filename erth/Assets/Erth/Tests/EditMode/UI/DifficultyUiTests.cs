using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests {
    public class DifficultyUiTests {
        [Test]
        public void 새_게임에서_고른_난이도를_플레이_씬에_넘긴다() {
            GameSession.RequestNew("미진", Look.Default, DifficultyId.Story);
            Assert.AreEqual(DifficultyId.Story, GameSession.Difficulty);
            GameSession.RequestNew("미진", Look.Default);
            Assert.AreEqual(DifficultyId.Normal, GameSession.Difficulty);
            GameSession.Clear();
        }

        [Test]
        public void 버튼_글자는_이야기의_좋은_점을_알려_준다() {
            var table = DifficultyService.Defaults;
            Assert.AreEqual("난이도: 보통", CharacterCreator.DifficultyLabel(DifficultyService.Find(table, DifficultyId.Normal)));
            Assert.AreEqual("난이도: 이야기 (쉬움 · 파손 없음)", CharacterCreator.DifficultyLabel(DifficultyService.Find(table, DifficultyId.Story)));
        }

        [Test]
        public void 도전_버튼_글자는_경험치_보너스를_알려_준다() {
            var challenge = DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Challenge);
            Assert.AreEqual("난이도: 도전 (어려움 · 경험치 +25%)", CharacterCreator.DifficultyLabel(challenge));
        }

        [TestCase("Assets/Erth/Fonts/Galmuri11.ttf")]
        [TestCase("Assets/Erth/Fonts/Galmuri11-Bold.ttf")]
        public void 설정의_난이도_글자가_버튼을_넘지_않는다(string fontPath) {
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            Assert.IsNotNull(font, fontPath);
            UiKit.SetFont(font);
            var go = new GameObject("overlays");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var overlays = go.AddComponent<Overlays>();
                overlays.CreateLayout(canvas.transform);
                var button = overlays.difficultyButton;
                var text = button.GetComponentInChildren<Text>(true);
                Assert.AreSame(font, text.font);
                float room = ((RectTransform)button.transform).rect.width;
                foreach (var spec in DifficultyService.Defaults) {
                    text.text = CharacterCreator.DifficultyLabel(spec);
                    Assert.Greater(text.preferredWidth, 0f, "글자 폭을 재지 못함");
                    Assert.LessOrEqual(text.preferredWidth, room, text.text);
                }
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 설정_화면에_난이도_버튼이_있다() {
            var go = new GameObject("overlays");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var overlays = go.AddComponent<Overlays>();
                overlays.CreateLayout(canvas.transform);
                Assert.IsNotNull(overlays.difficultyButton);
                Assert.AreSame(overlays.shakeButton.transform.parent, overlays.difficultyButton.transform.parent);
                Assert.IsFalse(overlays.EnsureDifficultyButton(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
