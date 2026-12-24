using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum LightError { NotDark, TooClose, TooMany }

    /// <summary>어둠과 불빛 규칙 (순수 함수, 명세 add-volume-4-festival-story). 좌표는 지역 칸 좌표.</summary>
    public static class LightService {
        // 주인공 곁 빛이 가장 밝을 때도 등불만큼은 아니다
        private const float HeroBrightest = 0.65f;
        // 등불 가장자리에서 어두워지기 시작하는 비율
        private const float FalloffStart = 0.6f;

        public static Result<LanternState, LightError> Light(RegionSpec region, LightSpec spec, LanternState state, GridPoint at) {
            if (!region.IsDark) {
                return Result<LanternState, LightError>.Fail(LightError.NotDark);
            }
            if (state.CountIn(region.Id) >= spec.MaxPerRegion) {
                return Result<LanternState, LightError>.Fail(LightError.TooMany);
            }
            foreach (var l in state.Lanterns) {
                if (l.RegionId == region.Id && Distance(l.At.X, l.At.Y, at.X, at.Y) < spec.MinGap) {
                    return Result<LanternState, LightError>.Fail(LightError.TooClose);
                }
            }
            return Result<LanternState, LightError>.Ok(state.With(new Lantern(region.Id, at)));
        }

        /// <summary>등불 반지름 안인가 (체력이 차고 괴물이 나오지 않는 곳).</summary>
        public static bool IsSafe(LightSpec spec, LanternState state, string regionId, float x, float y) {
            foreach (var l in state.Lanterns) {
                if (l.RegionId == regionId && Distance(l.At.X, l.At.Y, x, y) <= spec.LanternRadius) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>괴물이 나타날 수 없는 곳 = 안전한 곳.</summary>
        public static bool IsSpawnBlocked(LightSpec spec, LanternState state, string regionId, float x, float y) {
            return IsSafe(spec, state, regionId, x, y);
        }

        /// <summary>그 자리의 어둡기 0(환함)~1(캄캄). heroes 는 주인공들의 칸 좌표(없으면 null).</summary>
        public static float Darkness(LightSpec spec, LanternState state, string regionId, float x, float y, IReadOnlyList<GridPoint> heroes) {
            float dark = 1f;
            foreach (var l in state.Lanterns) {
                if (l.RegionId != regionId) {
                    continue;
                }
                float d = Distance(l.At.X, l.At.Y, x, y) / spec.LanternRadius;
                float lit = d <= FalloffStart ? 0f : Math.Min(1f, (d - FalloffStart) / (1f - FalloffStart));
                dark = Math.Min(dark, lit);
            }
            if (heroes != null) {
                foreach (var h in heroes) {
                    float d = Distance(h.X, h.Y, x, y) / spec.HeroRadius;
                    dark = Math.Min(dark, 1f - HeroBrightest * Math.Max(0f, 1f - d));
                }
            }
            return dark;
        }

        public static string Notice(LightError error) {
            switch (error) {
                case LightError.NotDark:
                    return "여기는 어둡지 않아요";
                case LightError.TooClose:
                    return "너무 가까워요 — 조금 더 가서 켜요";
                default:
                    return "등불이 너무 많아요";
            }
        }

        private static float Distance(float ax, float ay, float bx, float by) {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
