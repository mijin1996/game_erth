using NUnit.Framework;
using Erth.Data.Mapper;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests {
    public sealed class GoalBranchTests {
        private static readonly BranchSpec[] SPECS = {
            new BranchSpec(BranchId.Farm, "농사", new[] {
                new BranchGoal(GoalType.Harvest, "", 8, 20, "거두기"),
                new BranchGoal(GoalType.Build, "field", 8, 30, "밭"),
                new BranchGoal(GoalType.Cook, "", 1, 30, "요리")
            }),
            new BranchSpec(BranchId.Battle, "전투", new[] { new BranchGoal(GoalType.Purify, "", 10, 20, "정화") })
        };

        private static BranchState Select(BranchState state, BranchId id) {
            return ((Result<BranchState, BranchError>.Success)BranchService.Select(state, SPECS, id, true)).Data;
        }

        private static BranchStep Count(BranchState state, GoalType type, int amount, int built = 0) {
            return BranchService.Advance(state, SPECS, type, amount, _ => built);
        }

        [Test]
        public void 안내가_끝나고_이야기책이_열려야_고를_수_있다() {
            Assert.IsFalse(BranchService.IsUnlocked(new GuideState(GuideStep.Sell, 1), StoryStage.Book));
            Assert.IsFalse(BranchService.IsUnlocked(new GuideState(GuideStep.Off, 1), StoryStage.FindForest));
            Assert.IsTrue(BranchService.IsUnlocked(new GuideState(GuideStep.Done, 1), StoryStage.Book));
            Assert.IsTrue(BranchService.IsUnlocked(new GuideState(GuideStep.Off, 1), StoryStage.Done));
        }

        [Test]
        public void 잠겨_있거나_없는_갈래는_고를_수_없다() {
            var locked = BranchService.Select(BranchState.None, SPECS, BranchId.Farm, false);
            var unknown = BranchService.Select(BranchState.None, SPECS, BranchId.Trade, true);

            Assert.AreEqual(BranchError.Locked, ((Result<BranchState, BranchError>.Failure)locked).Error);
            Assert.AreEqual(BranchError.Unknown, ((Result<BranchState, BranchError>.Failure)unknown).Error);
        }

        [Test]
        public void 버튼을_누를_때마다_다음_갈래로_돌아간다() {
            Assert.AreEqual(BranchId.Farm, BranchService.NextId(BranchState.None, SPECS));
            Assert.AreEqual(BranchId.Battle, BranchService.NextId(Select(BranchState.None, BranchId.Farm), SPECS));
            Assert.AreEqual(BranchId.Farm, BranchService.NextId(Select(BranchState.None, BranchId.Battle), SPECS));
            Assert.AreEqual(BranchId.None, BranchService.NextId(BranchState.None, new BranchSpec[0]));
        }

        [Test]
        public void 고른_갈래만_센다() {
            var farm = Select(BranchState.None, BranchId.Farm);

            var next = Count(Count(farm, GoalType.Harvest, 5).State, GoalType.Purify, 3).State;

            Assert.AreEqual(5, next.Of(BranchId.Farm).Count);
            Assert.AreEqual(0, next.Of(BranchId.Battle).Count);
        }

        [Test]
        public void 아무것도_고르지_않으면_세지_않는다() {
            var step = Count(BranchState.None, GoalType.Harvest, 8);

            Assert.AreEqual(BranchState.None, step.State);
            Assert.IsEmpty(step.Completed);
        }

        [Test]
        public void 갈래를_바꿨다가_돌아와도_진행이_남는다() {
            var state = Count(Select(BranchState.None, BranchId.Farm), GoalType.Harvest, 5).State;

            state = Count(Select(state, BranchId.Battle), GoalType.Purify, 2).State;
            state = Select(state, BranchId.Farm);

            Assert.AreEqual(5, state.Of(BranchId.Farm).Count);
            Assert.AreEqual(2, state.Of(BranchId.Battle).Count);
        }

        [Test]
        public void 목표를_채우면_다음_목표로_넘어가고_넘친_수는_버린다() {
            var step = Count(Select(BranchState.None, BranchId.Farm), GoalType.Harvest, 9);

            Assert.AreEqual(20, step.Completed[0].Reward);
            Assert.AreEqual(1, step.State.Of(BranchId.Farm).Step);
            Assert.AreEqual(0, step.State.Of(BranchId.Farm).Count);
        }

        [Test]
        public void 짓기_목표는_지금_지은_수로_판단해_이어서_넘긴다() {
            var state = Count(Select(BranchState.None, BranchId.Farm), GoalType.Harvest, 8).State;

            var step = Count(state, GoalType.None, 0, built: 8);

            Assert.AreEqual(1, step.Completed.Count);
            Assert.AreEqual(GoalType.Cook, BranchService.CurrentGoal(step.State, SPECS, BranchId.Farm).Type);
        }

        [Test]
        public void 다_끝낸_갈래는_목표가_없고_더_세지_않는다() {
            var state = Count(Select(BranchState.None, BranchId.Battle), GoalType.Purify, 10).State;

            var step = Count(state, GoalType.Purify, 10);

            Assert.IsNull(BranchService.CurrentGoal(state, SPECS, BranchId.Battle));
            Assert.IsEmpty(step.Completed);
        }

        [Test]
        public void 공유_데이터에_갈래_셋이_있다() {
            var branches = TestConfig.Load().Branches;

            Assert.AreEqual(3, branches.Count);
            foreach (var branch in branches) {
                Assert.AreEqual(4, branch.Goals.Count);
                foreach (var goal in branch.Goals) {
                    Assert.AreNotEqual(GoalType.None, goal.Type, goal.Text);
                    Assert.Greater(goal.Count, 0);
                }
            }
        }

        [Test]
        public void 저장한_갈래는_그대로_읽힌다() {
            var state = Count(Select(BranchState.None, BranchId.Farm), GoalType.Harvest, 5).State;

            var loaded = Sample(state).ToDto().ToModel().Branch;

            Assert.AreEqual(BranchId.Farm, loaded.Selected);
            Assert.AreEqual(5, loaded.Of(BranchId.Farm).Count);
        }

        [Test]
        public void 갈래_칸이_없는_옛_저장은_고르지_않은_상태다() {
            var dto = Sample(null).ToDto();
            dto.branchSteps = null;
            dto.branchCounts = null;

            var loaded = dto.ToModel().Branch ?? BranchState.None;

            Assert.AreEqual(BranchId.None, loaded.Selected);
            Assert.AreEqual(0, loaded.Of(BranchId.Trade).Step);
        }

        [Test]
        public void 모르는_번호와_음수는_안전하게_읽는다() {
            var dto = Sample(Select(BranchState.None, BranchId.Farm)).ToDto();
            dto.branch = 99;
            dto.branchSteps = new[] { -1 };
            dto.branchCounts = new[] { -5 };

            var loaded = dto.ToModel().Branch;

            Assert.AreEqual(BranchId.None, loaded.Selected);
            Assert.AreEqual(new BranchProgress(0, 0), loaded.Of(BranchId.Farm));
        }

        private static SaveState Sample(BranchState branch) {
            return new SaveState("나", Look.Default, 0, 0, 0, new PlacedBuildingState[0],
                new StorySnapshot(StoryStage.Book, new bool[4], 0f, false, false, false, 0f),
                false, 0f, 6, 6, 0, 0, new string[0], Branch: branch);
        }
    }
}
