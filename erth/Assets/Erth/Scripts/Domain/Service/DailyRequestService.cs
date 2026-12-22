using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>의뢰 표의 한 줄.</summary>
    public sealed record RequestSpec(RequestKind Kind, string Label, int Target, int Reward);

    /// <summary>한 번의 진행으로 끝난 의뢰들과 받을 골드.</summary>
    public sealed record RequestProgress(DailyRequestState State, IReadOnlyList<RequestKind> Completed, int Gold, bool BonusEarned);

    /// <summary>오늘의 의뢰 규칙 (순수 함수): 하루 3개 뽑기 · 진행 · 완료 · 보너스.</summary>
    public static class DailyRequestService {
        public const int SlotCount = 3;

        private static readonly RequestSpec[] SPECS = {
            new RequestSpec(RequestKind.Wood, "나무 모으기", 10, 8),
            new RequestSpec(RequestKind.Stone, "돌 모으기", 8, 8),
            new RequestSpec(RequestKind.Purify, "몬스터 정화", 15, 12),
            new RequestSpec(RequestKind.Graze, "탄 스치기", 20, 12),
            new RequestSpec(RequestKind.Combo, "조합 마법 쓰기", 2, 12),
            new RequestSpec(RequestKind.Harvest, "작물 수확", 3, 8),
            new RequestSpec(RequestKind.Fish, "물고기 잡기", 2, 8),
            new RequestSpec(RequestKind.Cook, "요리 만들기", 1, 8),
            new RequestSpec(RequestKind.Craft, "아이템 제작", 1, 8),
            new RequestSpec(RequestKind.Gift, "주민에게 선물 주기", 1, 8),
        };

        public static RequestSpec SpecOf(RequestKind kind) {
            return SPECS[(int)kind];
        }

        /// <summary>해금된 종류 가운데 서로 다른 3개를 일차로 정해 뽑는다 (같은 일차 → 같은 결과). 모자라면 있는 만큼만.</summary>
        public static DailyRequestState Roll(int day, Func<RequestKind, bool> isUnlocked, bool isCollapsed = false) {
            var pool = new List<RequestKind>();
            foreach (var spec in SPECS) {
                if (isUnlocked(spec.Kind)) {
                    pool.Add(spec.Kind);
                }
            }
            uint seed = (uint)day * 2654435761u + 12345u;
            for (int i = pool.Count - 1; i > 0; i--) {
                seed = seed * 1664525u + 1013904223u;
                int j = (int)((seed >> 8) % (uint)(i + 1));
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var slots = new List<RequestSlot>();
            for (int i = 0; i < Math.Min(SlotCount, pool.Count); i++) {
                slots.Add(new RequestSlot(pool[i], 0, false));
            }
            return new DailyRequestState(day, slots, false, isCollapsed);
        }

        /// <summary>그 종류의 의뢰에 amount만큼 진행한다. 끝난 의뢰는 골드를 주고, 3개가 모두 끝나면 보너스를 한 번 준다.</summary>
        public static RequestProgress Advance(DailyRequestState state, RequestKind kind, int amount) {
            var done = new List<RequestKind>();
            var slots = new List<RequestSlot>(state.Slots);
            int gold = 0;
            for (int i = 0; i < slots.Count; i++) {
                var slot = slots[i];
                if (slot.Kind != kind || slot.IsDone || amount <= 0) {
                    continue;
                }
                var spec = SpecOf(kind);
                int progress = Math.Min(spec.Target, slot.Progress + amount);
                bool isDone = progress >= spec.Target;
                slots[i] = new RequestSlot(kind, progress, isDone);
                if (isDone) {
                    done.Add(kind);
                    gold += spec.Reward;
                }
            }
            bool allDone = slots.Count == SlotCount && slots.TrueForAll(s => s.IsDone);
            bool bonus = allDone && !state.BonusGiven;
            return new RequestProgress(state with { Slots = slots, BonusGiven = state.BonusGiven || bonus }, done, gold, bonus);
        }
    }
}
