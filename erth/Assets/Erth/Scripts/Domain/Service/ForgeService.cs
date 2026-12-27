using System;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum ForgeError { UnknownWeapon, MaxLevel, AlreadyOrdered, NotEnoughGold, NotEnoughStone, NotEnoughRare }

    public readonly struct EnhanceCost {
        public readonly int Gold;
        public readonly int Stone;
        public readonly int Rare;

        public EnhanceCost(int gold, int stone, int rare) {
            Gold = gold;
            Stone = stone;
            Rare = rare;
        }
    }

    /// <summary>아침에 완성된 주문: 오른 무기 번호(없으면 -1)와 새 상태.</summary>
    public readonly struct ForgeDone {
        public readonly ForgeState State;
        public readonly int Weapon;

        public ForgeDone(ForgeState state, int weapon) {
            State = state;
            Weapon = weapon;
        }
    }

    /// <summary>무기 강화 +10 규칙 (순수 함수). 실패 · 파괴 없음, 공격력은 3 · 6 · 9단계에서 각 +1.</summary>
    public static class ForgeService {
        public const int MaxLevel = 10;
        private const int GoldPerLevel = 10;
        private const int StonePerLevel = 2;
        private const int RareFromLevel = 6;
        private static readonly int[] AttackSteps = { 3, 6, 9 };

        /// <summary>level 단계로 올릴 때 드는 값.</summary>
        public static EnhanceCost CostFor(int level) {
            return new EnhanceCost(GoldPerLevel * level, StonePerLevel * level, level >= RareFromLevel ? level - (RareFromLevel - 1) : 0);
        }

        public static int AttackBonus(int level) {
            int bonus = 0;
            foreach (var step in AttackSteps) {
                if (level >= step) {
                    bonus++;
                }
            }
            return bonus;
        }

        /// <summary>주문한다: 골드 · 돌은 지갑에서, 야간 재료는 많이 가진 종류부터 낸다. 모자라면 아무것도 줄지 않는다.</summary>
        public static Result<ForgeState, ForgeError> Order(ForgeState state, int weapon, WalletService wallet) {
            if (weapon < 0 || weapon >= ForgeState.WeaponSlots) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.UnknownWeapon);
            }
            if (state.HasOrder) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.AlreadyOrdered);
            }
            int next = state.LevelOf(weapon) + 1;
            if (next > MaxLevel) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.MaxLevel);
            }
            var cost = CostFor(next);
            if (wallet.Get("gold") < cost.Gold) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.NotEnoughGold);
            }
            if (wallet.Get("stone") < cost.Stone) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.NotEnoughStone);
            }
            if (state.TotalMaterials < cost.Rare) {
                return Result<ForgeState, ForgeError>.Fail(ForgeError.NotEnoughRare);
            }
            wallet.Add("gold", -cost.Gold);
            wallet.Add("stone", -cost.Stone);
            var paid = SpendRare(state, cost.Rare);
            return Result<ForgeState, ForgeError>.Ok(paid.WithPending(weapon));
        }

        /// <summary>다음 날 아침: 주문한 무기가 한 단계 오른다.</summary>
        public static ForgeDone Complete(ForgeState state) {
            if (!state.HasOrder) {
                return new ForgeDone(state, ForgeState.NoOrder);
            }
            int weapon = state.Pending;
            return new ForgeDone(state.WithLevel(weapon, state.LevelOf(weapon) + 1).WithPending(ForgeState.NoOrder), weapon);
        }

        private static ForgeState SpendRare(ForgeState state, int amount) {
            for (int i = 0; i < amount; i++) {
                int best = 0;
                for (int k = 1; k < ForgeState.MaterialKinds; k++) {
                    if (state.MaterialCount(k) > state.MaterialCount(best)) {
                        best = k;
                    }
                }
                state = state.WithMaterial(best, -1);
            }
            return state;
        }
    }
}
