using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>나무·돌·골드. 두 플레이어가 함께 쓰는 공용 지갑. 잔액은 절대 음수가 되지 않는다.</summary>
    public sealed class WalletService {
        public static readonly IReadOnlyList<string> Kinds = new[] { "wood", "stone", "gold" };

        private readonly int[] amounts = new int[Kinds.Count];

        /// <summary>잔액이 바뀌면 알린다 (옵저버).</summary>
        public event Action Changed;

        private static int IndexOf(string res) {
            for (int i = 0; i < Kinds.Count; i++) {
                if (Kinds[i] == res) {
                    return i;
                }
            }
            return -1;
        }

        public int Get(string res) {
            int i = IndexOf(res);
            return i < 0 ? 0 : amounts[i];
        }

        public void Add(string res, int amount) {
            int i = IndexOf(res);
            if (i < 0 || amount == 0) {
                return;
            }
            amounts[i] = Math.Max(0, amounts[i] + amount);
            Changed?.Invoke();
        }

        public void Set(string res, int amount) {
            int i = IndexOf(res);
            if (i < 0) {
                return;
            }
            amounts[i] = Math.Max(0, amount);
            Changed?.Invoke();
        }

        public bool CanAfford(IEnumerable<Cost> cost, int multiplier = 1) {
            foreach (var c in cost) {
                if (Get(c.Res) < c.Amount * multiplier) {
                    return false;
                }
            }
            return true;
        }

        public Result<Unit, WalletError> Spend(IEnumerable<Cost> cost, int multiplier = 1) {
            if (!CanAfford(cost, multiplier)) {
                return Result<Unit, WalletError>.Fail(WalletError.NotEnough);
            }
            foreach (var c in cost) {
                Add(c.Res, -c.Amount * multiplier);
            }
            return Result<Unit, WalletError>.Ok(Unit.Value);
        }

        /// <summary>비율만큼 잃고, 잃은 양을 돌려준다 (내림).</summary>
        public int LoseFraction(string res, float fraction) {
            int lost = (int)Math.Floor(Get(res) * Math.Max(0f, Math.Min(1f, fraction)));
            Add(res, -lost);
            return lost;
        }
    }
}
