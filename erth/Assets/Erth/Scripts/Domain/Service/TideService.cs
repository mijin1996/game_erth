using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>IsHigh = 밀물인가, SecondsToChange = 다음 바뀜까지 실제 초.</summary>
    public sealed record TideState(bool IsHigh, float SecondsToChange);

    /// <summary>밀물 · 썰물 (순수 함수). 게임 시각 기준이라 시계가 멈추면 물도 멈춘다.</summary>
    public static class TideService {
        public const float WarnSeconds = 30f;
        private const float HoursPerDay = 24f;
        private const int SearchSteps = 40;
        private const float DryMargin = 0.5f;
        private static readonly IReadOnlyList<GridArea> NoAreas = new GridArea[0];

        /// <summary>첫날 아침부터 이어 세는 게임 시각(시간). 하루가 넘어가도 계속 커진다.</summary>
        public static float AbsoluteHour(ClockState clock, DayClockSpec spec) {
            float hour = DayClockService.Hour(clock, spec);
            float sinceMorning = (hour - spec.MorningHour + HoursPerDay) % HoursPerDay;
            return (clock.Day - 1) * HoursPerDay + spec.MorningHour + sinceMorning;
        }

        /// <summary>period 시간마다 바뀐다. 첫 구간(0~period)은 썰물이다.</summary>
        public static bool IsHighAt(float absoluteHour, float periodHours) {
            if (periodHours <= 0f) {
                return false;
            }
            return (int)Math.Floor(absoluteHour / periodHours) % 2 != 0;
        }

        public static TideState Evaluate(ClockState clock, DayClockSpec spec, float periodHours) {
            float now = AbsoluteHour(clock, spec);
            bool high = IsHighAt(now, periodHours);
            if (periodHours <= 0f) {
                return new TideState(false, float.PositiveInfinity);
            }
            float target = ((float)Math.Floor(now / periodHours) + 1f) * periodHours;
            // 실제 초 → 게임 시각은 구간마다 속도가 달라 거꾸로 풀기 어렵다. 늘어나기만 하니 이분 탐색
            float lo = 0f, hi = spec.DaySeconds * 2f;
            for (int i = 0; i < SearchSteps; i++) {
                float mid = (lo + hi) / 2f;
                if (AbsoluteHour(DayClockService.Advance(clock, mid, spec), spec) >= target) {
                    hi = mid;
                } else {
                    lo = mid;
                }
            }
            return new TideState(high, hi);
        }

        public static bool IsWalkable(RegionSpec region, bool isHigh, float tx, float ty) {
            var land = region.Land ?? NoAreas;
            if (land.Count == 0 || Inside(land, tx, ty)) {
                return true;
            }
            return !isHigh && Inside(region.Flats ?? NoAreas, tx, ty);
        }

        /// <summary>밀물에 갯벌 위에 서 있을 때 옮겨 갈 가장 가까운 뭍. 못 찾으면 도착 지점.</summary>
        public static GridPoint NearestDry(RegionSpec region, float tx, float ty) {
            GridPoint best = region.Landing;
            float bestDistance = float.MaxValue;
            foreach (var f in region.Flats ?? NoAreas) {
                var edges = new[] {
                    new GridPoint(f.X0 - DryMargin, Clamp(ty, f.Y0, f.Y1)), new GridPoint(f.X1 + DryMargin, Clamp(ty, f.Y0, f.Y1)),
                    new GridPoint(Clamp(tx, f.X0, f.X1), f.Y0 - DryMargin), new GridPoint(Clamp(tx, f.X0, f.X1), f.Y1 + DryMargin)
                };
                foreach (var p in edges) {
                    float d = (p.X - tx) * (p.X - tx) + (p.Y - ty) * (p.Y - ty);
                    if (d < bestDistance && IsWalkable(region, true, p.X, p.Y)) {
                        bestDistance = d;
                        best = p;
                    }
                }
            }
            return best;
        }

        /// <summary>걷는 곳에서 한 칸 안에 물이 있으면 그쪽 방향(칸 단위, 낚시터). 물가가 아니면 null.</summary>
        public static GridPoint WaterDirection(RegionSpec region, bool isHigh, float tx, float ty) {
            if (!IsWalkable(region, isHigh, tx, ty)) {
                return null;
            }
            foreach (var d in new[] { new GridPoint(-1f, 0f), new GridPoint(1f, 0f), new GridPoint(0f, -1f), new GridPoint(0f, 1f) }) {
                if ((region.Land?.Count ?? 0) > 0 && !IsWalkable(region, isHigh, tx + d.X, ty + d.Y)) {
                    return d;
                }
            }
            return null;
        }

        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));

        private static bool Inside(IReadOnlyList<GridArea> areas, float tx, float ty) {
            foreach (var a in areas) {
                if (tx >= a.X0 && tx < a.X1 && ty >= a.Y0 && ty < a.Y1) {
                    return true;
                }
            }
            return false;
        }
    }
}
