using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    /// <summary>Game 의 주민 호감 30 · 80 보상 (명세 add-neighbor-rewards). 규칙은 NeighborService.</summary>
    public sealed partial class Game {
        /// <summary>머리 위 표시: 말을 걸면 받을 보상이 있는 주민.</summary>
        public bool HasReward(string id) {
            return PresentSpec(id) is NeighborSpec s && NeighborService.HasPendingReward(neighbors, s, Data.Furniture);
        }

        // 받을 보상이 있으면 대사로 건네고 true (소식 · 평소 대화보다 먼저)
        private bool TryNeighborReward(NeighborSpec spec) {
            if (NeighborService.ClaimReward(neighbors, spec, Data.Furniture) is not Result<RewardClaim, NeighborError>.Success ok) {
                return false;
            }
            var claim = ok.Data;
            neighbors = claim.State;
            string line;
            if (claim.Kind == RewardKind.Thanks) {
                for (int i = 0; i < claim.Count; i++) {
                    Life = LifeService.Gain(Life, claim.Item);
                }
                string item = LifeService.NameOf(claim.Item);
                line = $"우리 꽤 친해졌지? 내가 아끼는 {item}, 받아 줘!";
                Hud.Toast($"{spec.Name}의 답례: {item} ×{claim.Count}");
            } else {
                var furniture = HomeService.Find(Data.Furniture, claim.FurnitureId);
                if (HomeService.Grant(Data.Furniture, home, claim.FurnitureId) is Result<HomeState, HomeError>.Success granted) {
                    home = granted.Data;
                }
                line = $"우린 이제 둘도 없는 사이야. 이 {furniture.Name}, 네 집에 놓아 줘!";
                Hud.Toast($"{spec.Name}의 선물: {furniture.Name} — 집에서 놓아 봐요");
            }
            Dialogue.Show(new[] { new DialogueLine(spec.Name, line) }, null);
            Sfx.Play(Erth.Fx.SoundBank.Reward);
            Save();
            return true;
        }
    }
}
