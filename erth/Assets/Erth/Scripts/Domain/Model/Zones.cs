using System.Collections.Generic;

namespace Erth.Domain.Model {
    public enum ZoneGoal { Kill, Elite, Spring }

    /// <summary>숲 구역 하나. 범위는 칸 좌표, Target 은 마릿수(Spring 은 초).</summary>
    public sealed record ZoneSpec(string Id, string Name, ZoneGoal Goal, int Target, int X0, int Y0, int X1, int Y1, int Gold) {
        public float CenterX => (X0 + X1) / 2f;
        public float CenterY => (Y0 + Y1) / 2f;

        public bool Contains(float tx, float ty) => tx >= X0 && tx < X1 && ty >= Y0 && ty < Y1;
    }

    /// <summary>List 의 첫 구역이 나머지를 연다. Reward = 모두 끝내면 받는 옷.</summary>
    public sealed record ZonesSpec(IReadOnlyList<ZoneSpec> List, WardrobeGift Reward);

    public sealed record ZoneProgress(string Id, float Value = 0f, bool IsDone = false);

    public sealed record ZoneState(IReadOnlyList<ZoneProgress> Zones) {
        public static ZoneState None { get; } = new ZoneState(new ZoneProgress[0]);

        public ZoneProgress Of(string id) {
            foreach (var z in Zones) {
                if (z.Id == id) {
                    return z;
                }
            }
            return new ZoneProgress(id);
        }

        public ZoneState With(ZoneProgress progress) {
            var list = new List<ZoneProgress>(Zones);
            list.RemoveAll(z => z.Id == progress.Id);
            list.Add(progress);
            return this with { Zones = list };
        }
    }
}
