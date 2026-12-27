using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum TravelError { UnknownRegion, Locked, AlreadyThere, NotDaytime, Invasion }

    /// <summary>지역 이동 규칙 (순수 함수). 시각 · 침공은 부르는 쪽이 넘겨 준다.</summary>
    public static class RegionService {
        public static bool IsUnlocked(RegionsSpec specs, RegionState state, string id) {
            return specs.Find(id) != null && (id == RegionState.HomeId || state.Contains(id));
        }

        public static RegionState Unlock(RegionsSpec specs, RegionState state, string id) {
            return specs.Find(id) == null ? state : state.Unlock(id);
        }

        /// <summary>집에서 떠나는 길만 시각 · 침공을 따진다. 집으로 돌아오는 길은 막지 않는다.</summary>
        public static Result<RegionState, TravelError> Travel(RegionsSpec specs, RegionState state, string toId, DayPhase phase, bool isInvasion) {
            if (specs.Find(toId) == null) {
                return Result<RegionState, TravelError>.Fail(TravelError.UnknownRegion);
            }
            if (toId == state.CurrentId) {
                return Result<RegionState, TravelError>.Fail(TravelError.AlreadyThere);
            }
            if (toId == RegionState.HomeId) {
                return Result<RegionState, TravelError>.Ok(state.MoveTo(toId));
            }
            if (!IsUnlocked(specs, state, toId)) {
                return Result<RegionState, TravelError>.Fail(TravelError.Locked);
            }
            if (phase == DayPhase.Dusk || phase == DayPhase.Night) {
                return Result<RegionState, TravelError>.Fail(TravelError.NotDaytime);
            }
            if (isInvasion) {
                return Result<RegionState, TravelError>.Fail(TravelError.Invasion);
            }
            return Result<RegionState, TravelError>.Ok(state.MoveTo(toId));
        }

        /// <summary>place 에서 target 으로 가는 배를 타는 자리. 집에서는 target 의 HomeDock(없으면 집 나루터), 그 밖에서는 그 지역의 나루터.</summary>
        public static GridPoint DockFor(RegionsSpec specs, RegionSpec place, RegionSpec target) {
            if (place.Id == RegionState.HomeId) {
                return target.HomeDock ?? specs.Home.Dock;
            }
            return place.Dock;
        }

        /// <summary>바다에 괴물이 나올 자리: 뭍 한 곳 안. roll 둘은 0~1 난수.</summary>
        public static GridPoint SpawnPoint(RegionSpec region, float roll, float roll2) {
            var land = region.Land;
            if (land == null || land.Count == 0) {
                return region.Landing;
            }
            var a = land[System.Math.Min(land.Count - 1, (int)(roll * land.Count))];
            float x = a.X0 + 1f + (a.X1 - a.X0 - 2f) * System.Math.Max(0f, System.Math.Min(1f, roll2));
            float y = a.Y0 + 1f + (a.Y1 - a.Y0 - 2f) * System.Math.Max(0f, System.Math.Min(1f, 1f - roll2 * roll));
            return new GridPoint(x, y);
        }

        /// <summary>집 밖에서 노을이 되면 집으로 돌아온다.</summary>
        public static bool MustReturn(RegionState state, DayPhase phase) {
            return state.IsAway && state.CurrentId != FinalService.RegionId && !CaveService.IsRoom(state.CurrentId) && (phase == DayPhase.Dusk || phase == DayPhase.Night);
        }

        public static string Notice(TravelError error) {
            switch (error) {
                case TravelError.NotDaytime:
                    return "아침에 가요";
                case TravelError.Invasion:
                    return "지금은 마을을 지켜야 해요";
                case TravelError.Locked:
                    return "아직 갈 수 없는 곳이에요";
                case TravelError.AlreadyThere:
                    return "이미 여기예요";
                default:
                    return "그런 곳은 없어요";
            }
        }
    }
}
