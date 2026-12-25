using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>진행 뒤의 상태. IsJustDone = 이번에 끝남, IsAllDone = 이번으로 모두 끝남.</summary>
    public sealed record ZoneStep(ZoneState State, bool IsJustDone = false, bool IsAllDone = false);

    /// <summary>숲 구역 규칙 (순수 함수).</summary>
    public static class ZoneService {
        public const float SpringWaveEvery = 20f;
        /// <summary>아직 열리지 않은 구역의 이름 — ??? 는 미완성처럼 보인다.</summary>
        public const string LockedName = "잠긴 곳";

        public static ZoneSpec At(IReadOnlyList<ZoneSpec> specs, float tx, float ty) {
            return specs.FirstOrDefault(z => z.Contains(tx, ty));
        }

        public static bool IsOpen(IReadOnlyList<ZoneSpec> specs, ZoneState state, string id) {
            return specs.Count > 0 && (specs[0].Id == id || state.Of(specs[0].Id).IsDone);
        }

        public static ZoneStep Kill(IReadOnlyList<ZoneSpec> specs, ZoneState state, ZoneSpec zone, bool isElite) {
            bool counts = zone.Goal == ZoneGoal.Kill || zone.Goal == ZoneGoal.Elite && isElite;
            return counts ? Add(specs, state, zone, 1f) : new ZoneStep(state);
        }

        public static ZoneStep Hold(IReadOnlyList<ZoneSpec> specs, ZoneState state, ZoneSpec zone, float seconds) {
            return zone.Goal == ZoneGoal.Spring ? Add(specs, state, zone, seconds) : new ZoneStep(state);
        }

        /// <summary>둘 다 쓰러지면 끝내지 못한 샘은 처음부터.</summary>
        public static ZoneState ResetSpring(IReadOnlyList<ZoneSpec> specs, ZoneState state) {
            foreach (var z in specs) {
                if (z.Goal == ZoneGoal.Spring && !state.Of(z.Id).IsDone) {
                    state = state.With(new ZoneProgress(z.Id));
                }
            }
            return state;
        }

        /// <summary>샘 지키기가 before 초에서 after 초가 될 때 괴물이 올 차례인가 (시작 · 20초 · 40초).</summary>
        public static bool IsWaveDue(ZoneSpec zone, float before, float after) {
            if (after >= zone.Target || after <= before) {
                return false;
            }
            return before <= 0f || Math.Floor(after / SpringWaveEvery) > Math.Floor(before / SpringWaveEvery);
        }

        public static string Label(ZoneSpec zone, float value) {
            int now = (int)value;
            switch (zone.Goal) {
                case ZoneGoal.Elite: return $"엘리트 {now}/{zone.Target}";
                case ZoneGoal.Spring: return $"샘 지키기 {now}/{zone.Target}초";
                default: return $"괴물 {now}/{zone.Target}";
            }
        }

        /// <summary>이야기책의 한 줄. 닫힌 구역은 잠긴 곳.</summary>
        public static string Summary(IReadOnlyList<ZoneSpec> specs, ZoneState state) {
            var parts = specs.Select(z => {
                if (!IsOpen(specs, state, z.Id)) {
                    return LockedName;
                }
                var p = state.Of(z.Id);
                return p.IsDone ? $"{z.Name} ✔" : $"{z.Name} {(int)p.Value}/{z.Target}";
            });
            return "구역  " + string.Join(" · ", parts);
        }

        private static ZoneStep Add(IReadOnlyList<ZoneSpec> specs, ZoneState state, ZoneSpec zone, float amount) {
            var p = state.Of(zone.Id);
            if (p.IsDone || !IsOpen(specs, state, zone.Id)) {
                return new ZoneStep(state);
            }
            float value = Math.Min(zone.Target, p.Value + amount);
            bool done = value >= zone.Target;
            var next = state.With(new ZoneProgress(zone.Id, value, done));
            return new ZoneStep(next, done, done && specs.All(z => next.Of(z.Id).IsDone));
        }
    }
}
