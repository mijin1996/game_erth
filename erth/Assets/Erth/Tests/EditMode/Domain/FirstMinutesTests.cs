using System.IO;
using Erth.Domain.Service;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Domain {
    /// <summary>첫 5분 안내: 짧은 목표 · 보상 두 단어 · 화살표 대상 · 움직이기 그림 · 세 줄 프롤로그 (명세 add-first-minutes-guide).</summary>
    public class FirstMinutesTests {
        private static readonly GuideStep[] Steps = {
            GuideStep.Grandma, GuideStep.Flower, GuideStep.House, GuideStep.Forest, GuideStep.Raid, GuideStep.Fields,
            GuideStep.Plant, GuideStep.Sleep1, GuideStep.Water, GuideStep.Sleep2, GuideStep.Harvest, GuideStep.Cook,
            GuideStep.Shop, GuideStep.Sell
        };

        [Test]
        public void 모든_단계의_목표는_열두_글자_안팎_한_줄이다() {
            foreach (var step in Steps) {
                string line = GuideService.GoalLine(step, 4);
                Assert.IsNotEmpty(line, step.ToString());
                Assert.LessOrEqual(line.Length, 13, step + ": " + line);
                Assert.IsFalse(line.Contains("\n"), step.ToString());
            }
        }

        [Test]
        public void 개수가_있는_목표는_지금_개수를_함께_보여_준다() {
            Assert.AreEqual("밭 만들기 2/4", GuideService.GoalLine(GuideStep.Fields, 2));
            Assert.AreEqual("심고 물 주기 0/4", GuideService.GoalLine(GuideStep.Plant, 0));
            Assert.AreEqual("작물 거두기 4/4", GuideService.GoalLine(GuideStep.Harvest, 9));   // 목표를 넘겨도 4/4
        }

        [Test]
        public void 첫_밤은_집_앞에서_잠자기_한_줄이다() {
            Assert.AreEqual("집 앞에서 잠자기", GuideService.GoalLine(GuideStep.Sleep1, 0));
            Assert.AreEqual("집 앞에서 잠자기", GuideService.GoalLine(GuideStep.Sleep2, 0));
        }

        [Test]
        public void 모든_단계의_보상_말은_큰_두_단어다() {
            foreach (var step in Steps) {
                var parts = GuideService.RewardWord(step).Split(' ');
                Assert.AreEqual(2, parts.Length, step + ": " + GuideService.RewardWord(step));
                Assert.IsNotEmpty(parts[0], step.ToString());
            }
            Assert.AreEqual("꽃밭 +1", GuideService.RewardWord(GuideStep.Flower));
        }

        [Test]
        public void 갈_곳이_있는_단계만_화살표_대상을_가진다() {
            Assert.AreEqual(GuideTarget.Grandma, GuideService.TargetOf(GuideStep.Grandma));
            Assert.AreEqual(GuideTarget.Ruin, GuideService.TargetOf(GuideStep.Forest));
            Assert.AreEqual(GuideTarget.Home, GuideService.TargetOf(GuideStep.Sleep1));
            Assert.AreEqual(GuideTarget.Home, GuideService.TargetOf(GuideStep.Sleep2));
            Assert.AreEqual(GuideTarget.Campfire, GuideService.TargetOf(GuideStep.Cook));
            Assert.AreEqual(GuideTarget.None, GuideService.TargetOf(GuideStep.Flower));
            Assert.AreEqual(GuideTarget.None, GuideService.TargetOf(GuideStep.Done));
            Assert.AreEqual(GuideTarget.None, GuideService.TargetOf(GuideStep.Off));
        }

        [Test]
        public void 진행_점은_끝낸_수만큼_채운다() {
            Assert.AreEqual(new string('○', GuideService.Count), GuideService.Dots(GuideStep.Grandma));
            Assert.AreEqual(new string('●', 3) + new string('○', GuideService.Count - 3), GuideService.Dots(GuideStep.Forest));
            Assert.AreEqual(GuideService.Count, GuideService.Dots(GuideStep.Done).Length);
            Assert.AreEqual(new string('●', GuideService.Count), GuideService.Dots(GuideStep.Done));
        }

        [Test]
        public void 움직이기_그림은_이미_본_사람과_이어_하기에는_안_나온다() {
            Assert.IsTrue(GuideService.ShouldHintMove(isNewGame: true, helpSeen: false));
            Assert.IsFalse(GuideService.ShouldHintMove(isNewGame: true, helpSeen: true));
            Assert.IsFalse(GuideService.ShouldHintMove(isNewGame: false, helpSeen: false));
        }

        [Test]
        public void 프롤로그_대화는_게임_데이터에서_세_줄이다() {
            var intro = TestConfig.Load().Story.FindDialogue("intro");
            Assert.IsNotNull(intro);
            Assert.AreEqual(3, intro.Lines.Count);
            foreach (var line in intro.Lines) {
                Assert.LessOrEqual(line.Text.Length, 60, line.Text);
            }
        }

        [Test]
        public void 프롤로그_대화는_웹_미리보기에서도_세_줄이다() {
            var html = File.ReadAllText(Application.dataPath + "/../../erth 웹 플레이 — 1권 숲의 이야기.html");
            int id = html.IndexOf("\"id\": \"intro\"", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(id, 0, "웹에 intro 대화가 없음");
            int open = html.IndexOf('[', id), close = html.IndexOf(']', open);
            var lines = html.Substring(open, close - open);
            Assert.AreEqual(3, System.Text.RegularExpressions.Regex.Matches(lines, "\"speaker\"").Count);
        }

        [Test]
        public void 화살표_기본_크기는_작다() {
            Assert.LessOrEqual(Erth.UI.FirstMinutesHud.DefaultArrowSize.x, 24f);
            Assert.LessOrEqual(Erth.UI.FirstMinutesHud.DefaultArrowSize.y, 24f);
            Assert.Greater(Erth.UI.FirstMinutesHud.DefaultArrowSize.x, 0f);
        }

        [Test]
        public void 화살표는_말풍선과_말_걸기_글자보다_위에_놓인다() {
            float marker = 1.3f;
            float top = Erth.Story.Npc.BubbleTop(marker);
            Assert.Greater(top, marker + Erth.Story.Npc.BubbleLift);
            Assert.Greater(top, marker + Erth.Story.Npc.PromptLift);
        }
    }
}
