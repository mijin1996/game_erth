using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>오늘의 의뢰 종류. 값 순서는 저장에 쓰이므로 바꾸지 않는다.</summary>
    public enum RequestKind { Wood, Stone, Purify, Graze, Combo, Harvest, Fish, Cook, Craft, Gift }

    /// <summary>의뢰 한 칸: 종류와 진행 (불변).</summary>
    public sealed record RequestSlot(RequestKind Kind, int Progress, bool IsDone);

    /// <summary>그날의 의뢰 3개. Day = 정해진 일차 (0이면 아직 없음).</summary>
    public sealed record DailyRequestState(int Day, IReadOnlyList<RequestSlot> Slots, bool BonusGiven, bool IsCollapsed) {
        public static readonly DailyRequestState None = new DailyRequestState(0, new List<RequestSlot>(), false, false);

        public DailyRequestState WithCollapsed(bool collapsed) {
            return this with { IsCollapsed = collapsed };
        }
    }
}
