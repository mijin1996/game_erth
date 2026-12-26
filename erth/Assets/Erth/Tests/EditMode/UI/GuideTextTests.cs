using System;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class GuideTextTests {
        private static readonly GuideFacts Nothing = new GuideFacts(false, 0, 0, 0, 0, 0, false, 0, 0, 0, false, 1);

        [Test]
        public void 할_일_패널_글에는_괄호가_없다() {
            foreach (GuideStep step in Enum.GetValues(typeof(GuideStep))) {
                string text = GuideText.Objective(step, Nothing, "F", "E", "V 마법", "딸기");
                string hint = GuideText.Hint(step);

                Assert.IsFalse(text.Contains("(") || text.Contains(")"), step + ": " + text);
                Assert.IsFalse(hint.Contains("(") || hint.Contains(")"), step + " 안내: " + hint);
            }
        }

        [Test]
        public void 이야기_쪽과_각_권의_목표_글에도_괄호가_없다() {
            var cfg = TestConfig.Load();
            var all = new System.Collections.Generic.List<string>();
            foreach (var page in cfg.Story.Pages) {
                all.Add(page.Objective);
            }
            foreach (var volume in cfg.Volumes) {
                foreach (var page in volume.Pages) {
                    all.Add(page.Objective);
                }
            }

            foreach (var text in all) {
                Assert.IsFalse(text.Contains("(") || text.Contains(")"), text);
            }
        }

        [Test]
        public void 괄호_안에_있던_재료와_자리는_작은_안내_줄로_옮겨졌다() {
            StringAssert.Contains("나무 6", GuideText.Hint(GuideStep.House));
            StringAssert.Contains("나무 8", GuideText.Hint(GuideStep.Shop));
            StringAssert.Contains("돌 4", GuideText.Hint(GuideStep.Shop));
            StringAssert.Contains("모닥불 왼쪽", GuideText.Hint(GuideStep.Grandma));
            StringAssert.Contains("손님", GuideText.Hint(GuideStep.Sell));
            Assert.AreEqual("", GuideText.Hint(GuideStep.Water));
        }

        [Test]
        public void 진행_숫자와_눌러야_할_키는_목표_글에_들어간다() {
            var facts = Nothing with { Fields = 2 };

            StringAssert.Contains("2/4", GuideText.Objective(GuideStep.Fields, facts, "F", "E", "V 마법", "딸기"));
            StringAssert.Contains("F", GuideText.Objective(GuideStep.Sell, facts, "F", "E", "V 마법", "딸기"));
            StringAssert.Contains("딸기", GuideText.Objective(GuideStep.Plant, facts, "F", "E", "V 마법", "딸기"));
        }

        [Test]
        public void 안내_줄은_작은_글자로_목표_아래에_붙는다() {
            Assert.AreEqual("집 짓기", GuideText.WithHint("집 짓기", ""));
            StringAssert.StartsWith("집 짓기\n", GuideText.WithHint("집 짓기", "나무 6개"));
            StringAssert.Contains("나무 6개", GuideText.WithHint("집 짓기", "나무 6개"));
        }

        [Test]
        public void 주민_머리_위_안내는_한글이고_말풍선_자리_위로_뜬다() {
            Assert.AreEqual("말 걸기", Erth.Story.Npc.PromptText);
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(Erth.Story.Npc.PromptText, "[A-Za-z]"), "영문 글자 없음");
            Assert.Greater(Erth.Story.Npc.PromptLift, Erth.Story.Npc.BubbleLift, "말풍선 자리보다 위");
        }
    }
}
