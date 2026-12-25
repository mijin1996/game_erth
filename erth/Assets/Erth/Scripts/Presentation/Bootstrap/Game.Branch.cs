using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;

namespace Erth {
    /// <summary>Game 의 목표 갈래: 고르기 · 세기 · 보상 (규칙은 BranchService).</summary>
    public sealed partial class Game {
        public BranchState Branch { get; private set; } = BranchState.None;
        private bool wasBranchLocked;   // 열리는 순간에 한 번 알린다

        public bool IsBranchUnlocked => Data.Branches.Count > 0 && BranchService.IsUnlocked(GuideProgress, Story.Stage);

        private void RestoreBranch(BranchState saved) {
            Branch = saved ?? BranchState.None;
            wasBranchLocked = false;
        }

        public void SelectBranch(BranchId id) {
            if (BranchService.Select(Branch, Data.Branches, id, IsBranchUnlocked) is not Result<BranchState, BranchError>.Success ok) {
                return;
            }
            Branch = ok.Data;
            CountGoal(GoalType.None, 0);   // 이미 지어 둔 것은 바로 넘긴다
            Save();
        }

        public void CountGoal(GoalType type, int amount = 1) {
            if (!IsBranchUnlocked || Branch.Selected == BranchId.None) {
                return;
            }
            var step = BranchService.Advance(Branch, Data.Branches, type, amount, Village.Count);
            Branch = step.State;
            foreach (var goal in step.Completed) {
                Wallet.Add("gold", goal.Reward);
                Sfx.Play(Erth.Fx.SoundBank.Reward);
                Hud.Toast($"목표 완료! {goal.Text} +{goal.Reward}골드");
            }
        }

        private void CountGoal(RequestKind kind, int amount) {
            switch (kind) {
                case RequestKind.Harvest:
                    CountGoal(GoalType.Harvest, amount);
                    break;
                case RequestKind.Cook:
                    CountGoal(GoalType.Cook, amount);
                    break;
                case RequestKind.Purify:
                    CountGoal(GoalType.Purify, amount);
                    break;
                case RequestKind.Combo:
                    CountGoal(GoalType.Combo, amount);
                    break;
            }
        }

        private void UpdateBranch() {
            if (!IsBranchUnlocked) {
                wasBranchLocked = true;
                return;
            }
            if (wasBranchLocked) {
                wasBranchLocked = false;
                Hud.Toast("이제 갈래를 골라요! 깃발을 눌러 농사 · 전투 · 장사");
            }
            CountGoal(GoalType.None, 0);   // 짓기 목표
        }

        /// <summary>갈래 칸의 현재 목표 한 줄과 진행 비율(0~1). 갈래를 안 골랐으면 안내 글 · 0.</summary>
        public string BranchLine(out float ratio) {
            ratio = 0f;
            var spec = BranchService.Find(Data.Branches, Branch.Selected);
            var goal = spec == null ? null : BranchService.CurrentGoal(Branch, Data.Branches, spec.Id);
            if (spec == null) {
                return "하고 싶은 갈래를 골라 보세요";
            }
            if (goal == null) {
                ratio = 1f;
                return "모두 끝냈어요";
            }
            int done = BranchService.Done(Branch.Of(spec.Id), goal, Village.Count);
            ratio = BranchPicker.Ratio(done, goal.Count);
            return $"{goal.Text} {done}/{goal.Count}";
        }
    }
}
