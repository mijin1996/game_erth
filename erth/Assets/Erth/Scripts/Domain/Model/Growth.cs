using System;
using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>재능 5갈래. 저장 칸 순서이므로 번호를 바꾸지 않고 뒤에만 더한다.</summary>
    public enum TalentId { Sword, Bow, Magic, Farming, Crafting }

    /// <summary>경험치를 주는 행동.</summary>
    public enum XpSource { AshSlime, SeasonMonster, Elite, Boss, Harvest, Fishing, Cook, Build }

    /// <summary>
    /// 성장 상태 (불변): 누적 XP, 재능별 행동 횟수, 집중 재능(-1 = 없음).
    /// 레벨은 값으로 저장하지 않고 XP · 횟수에서 계산한다 (값이 어긋날 일이 없다).
    /// </summary>
    public sealed record GrowthState {
        public const int TalentCount = 5;
        public const int NoFocus = -1;

        public static readonly GrowthState None = new GrowthState(0, new int[TalentCount], NoFocus);

        private readonly int[] actions;

        private GrowthState(int xp, int[] actions, int focus) {
            Xp = xp;
            this.actions = actions;
            Focus = focus;
        }

        public int Xp { get; }
        public int Focus { get; }

        public int ActionsOf(TalentId id) {
            return actions[(int)id];
        }

        public IReadOnlyList<int> Actions => actions;

        public GrowthState WithXp(int xp) {
            return new GrowthState(Math.Max(0, xp), actions, Focus);
        }

        public GrowthState WithActions(TalentId id, int count) {
            var copy = (int[])actions.Clone();
            copy[(int)id] = Math.Max(0, count);
            return new GrowthState(Xp, copy, Focus);
        }

        public GrowthState WithFocus(int focus) {
            return new GrowthState(Xp, actions, focus >= 0 && focus < TalentCount ? focus : NoFocus);
        }

        /// <summary>저장에서 읽은 값을 범위 안으로 고쳐 만든다 (칸이 없거나 짧아도 된다).</summary>
        public static GrowthState Restore(int xp, IReadOnlyList<int> actions, int focus) {
            var list = new int[TalentCount];
            for (int i = 0; i < TalentCount && actions != null && i < actions.Count; i++) {
                list[i] = Math.Max(0, actions[i]);
            }
            return new GrowthState(Math.Max(0, xp), list, focus >= 0 && focus < TalentCount ? focus : NoFocus);
        }
    }
}
