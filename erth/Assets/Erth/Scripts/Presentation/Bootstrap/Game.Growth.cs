using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth {
    public partial class Game {
        /// <summary>경험치 · 재능 (규칙은 GrowthService). 저장에 남는다.</summary>
        public GrowthState Growth { get; private set; } = GrowthState.None;

        public int PlayerLevel => GrowthService.LevelOf(Growth.Xp);

        /// <summary>레벨로 늘어난 최대 체력. 저장에는 빼고 적고, 불러올 때 다시 더한다.</summary>
        private int LevelHp => GrowthService.HpBonus(PlayerLevel);

        private void RestoreGrowth(GrowthState saved) {
            Growth = saved ?? GrowthState.None;
        }

        public int TalentLevelOf(TalentId id) {
            return GrowthService.TalentLevel(Growth, id);
        }

        /// <summary>무기에 맞는 재능의 공격력 보너스 (화살은 궁술, 그 밖은 검술).</summary>
        public int TalentAttackBonus(bool isRanged) {
            return GrowthService.AttackBonus(TalentLevelOf(isRanged ? TalentId.Bow : TalentId.Sword));
        }

        public float TalentManaRegen => GrowthService.ManaRegenBonus(TalentLevelOf(TalentId.Magic));

        public void GainXp(XpSource source) {
            int xp = DifficultyService.Xp(DifficultyRule, GrowthService.XpFor(source));
            var gain = GrowthService.AddXp(Growth, xp);
            Growth = gain.State;
            if (gain.LevelsGained <= 0) {
                return;
            }
            int hp = GrowthService.HpBonus(gain.Level) - GrowthService.HpBonus(gain.Level - gain.LevelsGained);
            if (hp > 0) {
                foreach (var p in Players) {
                    p.SetMaxHp(p.MaxHp + hp, true);
                }
            }
            Hud.Toast(hp > 0 ? $"레벨 {gain.Level}! 최대 체력 +{hp}" : $"레벨 {gain.Level}!");
            Sfx.Play(Erth.Fx.SoundBank.Upgrade);
        }

        public void RecordTalent(TalentId id) {
            var step = GrowthService.Record(Growth, id);
            Growth = step.State;
            if (step.LeveledUp) {
                Hud.Toast($"{GrowthService.NameOf(id)} Lv{step.Level}!");
            }
        }

        /// <summary>몬스터를 쓰러뜨림: XP 와 (플레이어가 한 공격이면) 재능.</summary>
        public void OnEnemyDefeated(EnemySpec def, bool isBoss, bool isGolden, TalentId? credit) {
            GainXp(GrowthService.SourceOf(def.Id, isBoss, isGolden));
            if (credit.HasValue) {
                RecordTalent(credit.Value);
            }
        }

        /// <summary>기록 창의 재능 칸: 집중 재능을 직접 고른다 (-1 = 집중 없음).</summary>
        public void SelectTalentFocus(int talentIndex) {
            if (GrowthService.SelectFocus(Growth, talentIndex) is Result<GrowthState, GrowthError>.Success ok) {
                Growth = ok.Data;
                Save();
            }
        }

        /// <summary>일시정지의 재능 버튼: 집중 재능을 다음으로.</summary>
        public void CycleTalentFocus() {
            if (GrowthService.SelectFocus(Growth, GrowthService.NextFocus(Growth)) is Result<GrowthState, GrowthError>.Success ok) {
                Growth = ok.Data;
                Save();
            }
        }
    }
}
