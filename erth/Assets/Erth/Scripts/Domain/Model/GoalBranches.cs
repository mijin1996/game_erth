using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>목표 갈래. 값 순서는 저장에 쓰이므로 뒤에만 더한다.</summary>
    public enum BranchId { None, Farm, Battle, Trade }

    /// <summary>목표를 채우는 일. Build 는 Target 건물을 지은 수, 나머지는 고른 뒤 한 횟수.</summary>
    public enum GoalType { None, Harvest, Cook, Purify, Combo, Sell, Deliver, Build }

    public sealed record BranchGoal(GoalType Type, string Target, int Count, int Reward, string Text);

    public sealed record BranchSpec(BranchId Id, string Name, IReadOnlyList<BranchGoal> Goals);

    /// <summary>한 갈래의 진행: 몇 번째 목표까지 왔고 지금 목표를 몇 번 했나.</summary>
    public sealed record BranchProgress(int Step, int Count);

    /// <summary>고른 갈래와 갈래별 진행 (불변). Progress 는 Farm · Battle · Trade 순서.</summary>
    public sealed record BranchState(BranchId Selected, IReadOnlyList<BranchProgress> Progress) {
        public const int BranchCount = 3;
        private static readonly BranchProgress START = new BranchProgress(0, 0);

        public static readonly BranchState None = new BranchState(BranchId.None, new[] { START, START, START });

        public BranchProgress Of(BranchId id) {
            int i = (int)id - 1;
            return i >= 0 && i < Progress.Count ? Progress[i] : START;
        }

        public BranchState Select(BranchId id) {
            return this with { Selected = id };
        }

        public BranchState With(BranchId id, BranchProgress progress) {
            var list = new BranchProgress[BranchCount];
            for (int i = 0; i < list.Length; i++) {
                list[i] = i == (int)id - 1 ? progress : Of((BranchId)(i + 1));
            }
            return this with { Progress = list };
        }
    }
}
