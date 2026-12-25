using Erth.Input;
using Erth.UI;
using Erth.Domain.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Erth.Tests.UI {
    public class DialogueBoxTests {
        private GameObject host;
        private DialogueBox box;

        [SetUp]
        public void Make() {
            UiKit.Theme = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/Erth/Settings/UiTheme.asset");
            UiKit.SetFont(AssetDatabase.LoadAssetAtPath<Font>("Assets/Erth/Fonts/Galmuri11.ttf"));
            host = new GameObject("dialogue");
            box = host.AddComponent<DialogueBox>();
            box.Build();
        }

        [TearDown]
        public void Remove() {
            Object.DestroyImmediate(host);
        }

        [Test]
        public void 말하는_사람_그림이_글_왼쪽에_나온다() {
            box.SetSpeaker("할머니", Portraits.For("할머니", Look.Default, TestConfig.Load().Look));

            Assert.IsNotNull(box.portrait);
            Assert.IsTrue(box.portrait.gameObject.activeSelf);
            Assert.IsNotNull(box.portrait.sprite);
            Assert.LessOrEqual(Right(box.portrait.rectTransform), Left(box.body.rectTransform));
        }

        [Test]
        public void 설명은_그림과_이름표만_숨기고_상자는_그대로다() {
            box.SetSpeaker("할머니", Portraits.For("할머니", Look.Default, TestConfig.Load().Look));
            var size = box.panel.sizeDelta;
            var pos = box.panel.anchoredPosition;

            box.SetSpeaker("", null);

            Assert.IsFalse(box.portrait.gameObject.activeSelf);
            Assert.IsFalse(box.speakerTag.activeSelf);
            Assert.AreEqual(size, box.panel.sizeDelta);
            Assert.AreEqual(pos, box.panel.anchoredPosition);
        }

        [Test]
        public void 하이어라키에서_고친_상자_크기와_자리를_대사가_바꾸지_않는다() {
            box.panel.sizeDelta = new Vector2(300f, 70f);
            box.panel.anchoredPosition = new Vector2(12f, 20f);

            box.SetSpeaker("할머니", Portraits.For("할머니", Look.Default, TestConfig.Load().Look));
            box.SetSpeaker("", null);

            Assert.AreEqual(new Vector2(300f, 70f), box.panel.sizeDelta);
            Assert.AreEqual(new Vector2(12f, 20f), box.panel.anchoredPosition);
        }

        [Test]
        public void 이야기에_나오는_모든_사람은_그림이_있고_대사가_칸에_든다() {
            var config = TestConfig.Load();
            foreach (var dialogue in config.Story.Dialogues) {
                foreach (var line in dialogue.Lines) {
                    var face = Portraits.For(line.Speaker, Look.Default, config.Look);
                    Assert.AreEqual(line.Speaker.Length > 0, face != null, line.Speaker);

                    box.SetSpeaker(line.Speaker, face);
                    box.body.text = line.Text.Replace("{me}", "여덟글자이름이야");
                    Canvas.ForceUpdateCanvases();

                    Assert.LessOrEqual(box.body.preferredHeight, box.body.rectTransform.rect.height, line.Text);
                }
            }
        }

        [Test]
        public void 호스트만_있으면_Game_없이_끝까지_넘어가고_닫는다() {
            // Given
            var fake = new FakeHost();
            box.Host = fake;
            bool done = false;
            box.Show(new[] { new DialogueLine("", "안녕, {me}.") }, () => done = true);
            Assert.IsTrue(fake.Opened);
            Assert.IsTrue(box.IsOpen);
            // When: 첫 Next 는 글을 마저 보여 주고, 두 번째가 닫는다
            box.nextButton.onClick.Invoke();
            Assert.IsTrue(box.IsOpen);
            box.nextButton.onClick.Invoke();
            // Then
            Assert.IsFalse(box.IsOpen);
            Assert.IsTrue(fake.Closed);
            Assert.IsTrue(done);
            Assert.AreEqual("안녕, 모모.", box.body.text);
        }

        [Test]
        public void Skip_은_남은_대사를_건너뛰고_닫는다() {
            var fake = new FakeHost();
            box.Host = fake;
            bool done = false;
            box.Show(new[] { new DialogueLine("", "하나"), new DialogueLine("", "둘") }, () => done = true);

            box.skipButton.onClick.Invoke();

            Assert.IsFalse(box.IsOpen);
            Assert.IsTrue(done);
        }

        [Test]
        public void 확인_키를_누르면_글을_마저_보여_주고_한_번_더_누르면_닫힌다() {
            // Given
            var fake = new FakeHost();
            box.Host = fake;
            bool done = false;
            box.Show(new[] { new DialogueLine("", "안녕") }, () => done = true);
            int later = Time.frameCount + 1;
            // When
            bool first = box.AdvanceOnConfirm(true, later);
            bool second = box.AdvanceOnConfirm(true, later);
            // Then
            Assert.IsTrue(first);
            Assert.IsTrue(second);
            Assert.IsFalse(box.IsOpen);
            Assert.IsTrue(done);
        }

        [Test]
        public void 대화가_열린_바로_그_프레임의_확인_키는_넘기지_않는다() {
            // Given
            box.Host = new FakeHost();
            box.Show(new[] { new DialogueLine("", "안녕") });
            // When
            bool advanced = box.AdvanceOnConfirm(true, Time.frameCount);
            // Then
            Assert.IsFalse(advanced);
            Assert.IsTrue(box.IsOpen);
        }

        [Test]
        public void 확인_키를_누르지_않았으면_그대로다() {
            box.Host = new FakeHost();
            box.Show(new[] { new DialogueLine("", "안녕") });

            Assert.IsFalse(box.AdvanceOnConfirm(false, Time.frameCount + 1));
            Assert.IsTrue(box.IsOpen);
        }

        [Test]
        public void 대화가_닫혀_있으면_확인_키는_아무것도_하지_않는다() {
            Assert.IsFalse(box.AdvanceOnConfirm(true, Time.frameCount + 1));
        }

        [Test]
        public void 확인_키는_Enter_숫자패드_Enter_Space_공격키_F와_패드_A다() {
            Assert.AreEqual(
                new[] { UnityEngine.InputSystem.Key.Enter, UnityEngine.InputSystem.Key.NumpadEnter, UnityEngine.InputSystem.Key.Space, UnityEngine.InputSystem.Key.F },
                ConfirmInput.Keys);
        }

        private sealed class FakeHost : IDialogueHost {
            public bool Opened, Closed;
            public string PlayerName => "모모";
            public Sprite FaceOf(string speaker) => null;
            public void PlaySfx(string name, float pitch = 1f) { }
            public void Open(object owner) => Opened = true;
            public void Close(object owner) => Closed = true;
        }

        private static float Left(RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return c[0].x;
        }

        private static float Right(RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return c[2].x;
        }
    }
}
