using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>진행한 결과와 이번에 끝낸 목표.</summary>
    public sealed record BranchStep(BranchState State, IReadOnlyList<BranchGoal> Completed);

    /// <summary>목표 갈래 규칙 (순수 함수, 명세 add-goal-branches).</summary>
    public static class BranchService {
        /// <summary>첫 1시간 안내가 끝났고(없는 옛 저장 포함) 이야기책이 열린 뒤.</summary>
        public static bool IsUnlocked(GuideState guide, StoryStage stage) {
            return !GuideService.IsActive(guide) && stage >= StoryStage.Book;
        }

        public static Result<BranchState, BranchError> Select(BranchState state, IReadOnlyList<BranchSpec> specs,
            BranchId id, bool isUnlocked) {
            if (!isUnlocked) {
                return Result<BranchState, BranchError>.Fail(BranchError.Locked);
            }
            return Find(specs, id) == null
                ? Result<BranchState, BranchError>.Fail(BranchError.Unknown)
                : Result<BranchState, BranchError>.Ok(state.Select(id));
        }

        /// <summary>버튼 하나로 고를 때의 다음 갈래. 갈래가 없으면 None.</summary>
        public static BranchId NextId(BranchState state, IReadOnlyList<BranchSpec> specs) {
            for (int i = 0; i < specs.Count; i++) {
                if (specs[i].Id == state.Selected) {
                    return specs[(i + 1) % specs.Count].Id;
                }
            }
            return specs.Count > 0 ? specs[0].Id : BranchId.None;
        }

        /// <summary>그 갈래의 지금 목표. 다 끝냈거나 없는 갈래면 null.</summary>
        public static BranchGoal CurrentGoal(BranchState state, IReadOnlyList<BranchSpec> specs, BranchId id) {
            var spec = Find(specs, id);
            int step = state.Of(id).Step;
            return spec == null || step >= spec.Goals.Count ? null : spec.Goals[step];
        }

        /// <summary>
        /// 고른 갈래에 한 일을 세고, 채운 목표는 이어서 넘긴다. 넘친 수는 다음 목표로 넘기지 않는다.
        /// </summary>
        /// <param name="built">건물 id → 지금 지은 수.</param>
        public static BranchStep Advance(BranchState state, IReadOnlyList<BranchSpec> specs, GoalType type, int amount,
            Func<string, int> built) {
            var completed = new List<BranchGoal>();
            var id = state.Selected;
            var goal = CurrentGoal(state, specs, id);
            if (goal != null && goal.Type == type && goal.Type != GoalType.Build && amount > 0) {
                var p = state.Of(id);
                state = state.With(id, new BranchProgress(p.Step, Math.Min(goal.Count, p.Count + amount)));
            }
            while (goal != null && Done(state.Of(id), goal, built) >= goal.Count) {
                completed.Add(goal);
                state = state.With(id, new BranchProgress(state.Of(id).Step + 1, 0));
                goal = CurrentGoal(state, specs, id);
            }
            return new BranchStep(state, completed);
        }

        /// <summary>지금 목표를 얼마나 채웠나.</summary>
        public static int Done(BranchProgress progress, BranchGoal goal, Func<string, int> built) {
            return Math.Min(goal.Count, goal.Type == GoalType.Build ? built(goal.Target) : progress.Count);
        }

        public static BranchSpec Find(IReadOnlyList<BranchSpec> specs, BranchId id) {
            foreach (var spec in specs) {
                if (spec.Id == id) {
                    return spec;
                }
            }
            return null;
        }
    }
}
