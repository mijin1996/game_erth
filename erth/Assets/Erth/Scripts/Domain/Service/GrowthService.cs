using System;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Common {
    /// <summary>Service가 내는 비즈니스 규칙 실패: 성장 · 재능.</summary>
    public enum GrowthError {
        UnknownTalent
    }
}

namespace Erth.Domain.Service {
    /// <summary>레벨업 결과: 새 상태 · 지금 레벨 · 이번에 오른 레벨 수.</summary>
    public sealed record XpGain(GrowthState State, int Level, int LevelsGained);

    /// <summary>재능 기록 결과: 새 상태 · 그 재능의 지금 레벨 · 이번에 올랐는지.</summary>
    public sealed record TalentStep(GrowthState State, int Level, bool LeveledUp);

    /// <summary>경험치 · 레벨 · 재능 규칙 (순수 함수, 명세 add-talents).</summary>
    public static class GrowthService {
        public const int MAX_LEVEL = 20;
        public const int MAX_TALENT_LEVEL = 10;
        /// <summary>레벨 L 에서 다음 레벨까지 필요한 양 = 20 × L (XP 도, 재능 행동 횟수도 같다).</summary>
        private const int STEP_PER_LEVEL = 20;
        private const int FOCUS_WEIGHT = 2;
        private const string ASH_SLIME_ID = "slime";

        // 이 레벨에 처음 닿을 때 최대 체력 +1
        private static readonly int[] HpLevels = { 2, 3, 4, 8, 12, 16, 20 };

        private const int ATTACK_BONUS_LEVEL_A = 5;
        private const int ATTACK_BONUS_LEVEL_B = 10;
        private const float MANA_REGEN_PER_LEVEL = 0.05f;
        private const float DOUBLE_HARVEST_PER_LEVEL = 0.05f;
        private const int CRAFT_SALE_PERCENT_PER_LEVEL = 3;
        private const int PERCENT = 100;

        // ---------- 레벨 ----------
        /// <summary>그 레벨에 닿는 누적 양: 20 × (1 + 2 + … + (level−1)).</summary>
        public static int XpToReach(int level) {
            return STEP_PER_LEVEL / 2 * level * (level - 1);
        }

        public static int LevelOf(int xp) {
            return LevelFrom(xp, MAX_LEVEL);
        }

        private static int LevelFrom(int total, int max) {
            int level = 1;
            while (level < max && total >= XpToReach(level + 1)) {
                level++;
            }
            return level;
        }

        public static int HpBonus(int level) {
            int bonus = 0;
            foreach (int at in HpLevels) {
                if (level >= at) {
                    bonus++;
                }
            }
            return bonus;
        }

        public static XpGain AddXp(GrowthState state, int amount) {
            int before = LevelOf(state.Xp);
            var next = state.WithXp(state.Xp + Math.Max(0, amount));
            int after = LevelOf(next.Xp);
            return new XpGain(next, after, after - before);
        }

        public static int XpFor(XpSource source) {
            switch (source) {
                case XpSource.AshSlime: return 2;
                case XpSource.SeasonMonster: return 4;
                case XpSource.Elite: return 12;
                case XpSource.Boss: return 100;
                case XpSource.Build: return 2;
                default: return 1;
            }
        }

        public static XpSource SourceOf(string enemyId, bool isBoss, bool isGolden) {
            if (isBoss) {
                return XpSource.Boss;
            }
            if (isGolden) {
                return XpSource.Elite;
            }
            return enemyId == ASH_SLIME_ID ? XpSource.AshSlime : XpSource.SeasonMonster;
        }

        // ---------- 재능 ----------
        public static int TalentLevel(GrowthState state, TalentId id) {
            return LevelFrom(state.ActionsOf(id), MAX_TALENT_LEVEL);
        }

        /// <summary>행동 한 번을 센다. 집중한 재능은 2번으로 센다.</summary>
        public static TalentStep Record(GrowthState state, TalentId id) {
            int before = TalentLevel(state, id);
            int add = state.Focus == (int)id ? FOCUS_WEIGHT : 1;
            var next = state.WithActions(id, state.ActionsOf(id) + add);
            int after = TalentLevel(next, id);
            return new TalentStep(next, after, after > before);
        }

        public static Result<GrowthState, GrowthError> SelectFocus(GrowthState state, int talentIndex) {
            bool isKnown = talentIndex == GrowthState.NoFocus || (talentIndex >= 0 && talentIndex < GrowthState.TalentCount);
            return isKnown
                ? Result<GrowthState, GrowthError>.Ok(state.WithFocus(talentIndex))
                : Result<GrowthState, GrowthError>.Fail(GrowthError.UnknownTalent);
        }

        /// <summary>버튼 하나로 고를 때의 다음 집중: 없음 → 검술 → … → 제작 → 없음.</summary>
        public static int NextFocus(GrowthState state) {
            return state.Focus + 1 >= GrowthState.TalentCount ? GrowthState.NoFocus : state.Focus + 1;
        }

        // ---------- 글자 ----------
        private static readonly string[] TalentNames = { "검술", "궁술", "마법", "농사", "제작" };

        public static string NameOf(TalentId id) {
            return TalentNames[(int)id];
        }

        /// <summary>일시정지 창의 한 줄 요약: 레벨 · 다음까지 XP.</summary>
        public static string LevelText(GrowthState state) {
            int level = LevelOf(state.Xp);
            return level >= MAX_LEVEL
                ? $"레벨 {level} (최대)"
                : $"레벨 {level} · XP {state.Xp - XpToReach(level)}/{STEP_PER_LEVEL * level}";
        }

        /// <summary>HUD 레벨 배지 — 일시정지 창과 같은 레벨 값 한 곳에서.</summary>
        public static string BadgeText(GrowthState state) {
            return $"Lv{LevelOf(state.Xp)}";
        }

        /// <summary>지금 레벨 안에서 쌓은 XP 와 다음 레벨까지 필요한 양. 최대 레벨은 (0, 0).</summary>
        public static (int into, int need) XpProgress(GrowthState state) {
            int level = LevelOf(state.Xp);
            return level >= MAX_LEVEL ? (0, 0) : (state.Xp - XpToReach(level), STEP_PER_LEVEL * level);
        }

        public static string TalentText(GrowthState state) {
            var parts = new string[GrowthState.TalentCount];
            for (int i = 0; i < parts.Length; i++) {
                var id = (TalentId)i;
                parts[i] = $"{NameOf(id)} {TalentLevel(state, id)}";
            }
            return string.Join(" · ", parts);
        }

        public static string FocusText(GrowthState state) {
            return state.Focus == GrowthState.NoFocus ? "재능 집중: 없음" : "재능 집중: " + NameOf((TalentId)state.Focus);
        }

        // ---------- 효과 ----------
        /// <summary>검술(근접) · 궁술(화살) 공통: Lv5 · Lv10 에서 +1.</summary>
        public static int AttackBonus(int talentLevel) {
            return (talentLevel >= ATTACK_BONUS_LEVEL_A ? 1 : 0) + (talentLevel >= ATTACK_BONUS_LEVEL_B ? 1 : 0);
        }

        public static float ManaRegenBonus(int talentLevel) {
            return MANA_REGEN_PER_LEVEL * talentLevel;
        }

        /// <param name="roll">0 이상 1 미만 무작위 값 (호출자가 넣는다 — 테스트에서 고정).</param>
        public static int HarvestCount(int talentLevel, float roll) {
            return roll < DOUBLE_HARVEST_PER_LEVEL * talentLevel ? 2 : 1;
        }

        /// <summary>요리 판매 골드 +3%/Lv, 올림. 정수로만 계산해 부동소수 오차가 없다.</summary>
        public static int CraftSaleGold(int gold, int talentLevel) {
            if (gold <= 0) {
                return Math.Max(0, gold);
            }
            int percent = PERCENT + CRAFT_SALE_PERCENT_PER_LEVEL * talentLevel;
            return (gold * percent + PERCENT - 1) / PERCENT;
        }
    }
}
