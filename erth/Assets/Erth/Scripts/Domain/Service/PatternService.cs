using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum PatternError { Locked, NoSuchPattern, NotEnoughGold }

    public sealed record PatternWear(PatternState State, int Paid);

    /// <summary>무늬 규칙 (순수 함수, 명세 add-volume-4-festival-story): 광대를 정화하면 열리고, 처음 입을 때 값을 낸다.</summary>
    public static class PatternService {
        public const string RegionId = "festival";

        public static bool IsOpen(RegionState regions) => regions.HasCleared(RegionId);

        /// <summary>콘에게 말 걸 때 바꿀 다음 번호: 없음(-1) → 0 → … → 마지막 → 없음.</summary>
        public static int NextIndex(PatternState state, int count) {
            int next = state.Worn + 1;
            return next >= count ? PatternState.NoneWorn : next;
        }

        /// <summary>index 를 입는다 (-1 은 벗기, 공짜). 안 산 무늬는 값을 낸다.</summary>
        public static Result<PatternWear, PatternError> Wear(IReadOnlyList<PatternSpec> specs, PatternState state, int index, int gold, RegionState regions) {
            if (!IsOpen(regions)) {
                return Result<PatternWear, PatternError>.Fail(PatternError.Locked);
            }
            if (index == PatternState.NoneWorn) {
                return Result<PatternWear, PatternError>.Ok(new PatternWear(state with { Worn = PatternState.NoneWorn }, 0));
            }
            if (index < 0 || index >= specs.Count || index >= 31) {
                return Result<PatternWear, PatternError>.Fail(PatternError.NoSuchPattern);
            }
            if (state.Has(index)) {
                return Result<PatternWear, PatternError>.Ok(new PatternWear(state with { Worn = index }, 0));
            }
            int price = specs[index].Price;
            if (gold < price) {
                return Result<PatternWear, PatternError>.Fail(PatternError.NotEnoughGold);
            }
            return Result<PatternWear, PatternError>.Ok(new PatternWear(new PatternState(state.Owned | 1 << index, index), price));
        }

        public static string Notice(PatternError error) {
            switch (error) {
                case PatternError.Locked:
                    return "콘: 광대를 물리치면 무늬를 그려 줄게!";
                case PatternError.NotEnoughGold:
                    return "골드가 모자라요";
                default:
                    return "그런 무늬는 없어요";
            }
        }
    }
}
