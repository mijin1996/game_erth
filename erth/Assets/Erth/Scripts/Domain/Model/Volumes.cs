using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>이야기책 한 권(2권부터). 1권(숲)은 story.pages 이고, OpensAfter 가 이 권을 여는 앞 권이다.</summary>
    public sealed record VolumeSpec(string Id, string Name, string OpensAfter, IReadOnlyList<PageSpec> Pages);

    /// <summary>한 권의 진행. Catch 는 밤 물고기 수, Sold 는 판 수, Dishes 는 만든 요리 종류(비트), IsOpened 는 "열림" 연출을 이미 보여 줬는가.</summary>
    public sealed record VolumeProgress(string Id, IReadOnlyList<bool> Pages, int Catch = 0, bool IsOpened = false, int Sold = 0, int Dishes = 0);

    /// <summary>저울 시세: 갈래마다 값 비율(%). 하루에 비싼 · 보통 · 싼 갈래가 하나씩이다.</summary>
    public sealed record ScaleSpec(int HighPercent, int MidPercent, int LowPercent) {
        public static ScaleSpec Default { get; } = new ScaleSpec(150, 100, 70);
    }

    /// <summary>장 조건을 따질 때 필요한 세상 모습: 지역 표식, 지은 건물 수(id → 수), 사귄 주민 수.</summary>
    public sealed record VolumeWorld(RegionState Regions, System.Func<string, int> CountBuilt = null, int Friends = 0) {
        public int Built(string id) => CountBuilt == null ? 0 : CountBuilt(id);
    }

    public sealed record VolumeState(IReadOnlyList<VolumeProgress> List) {
        public static VolumeState None { get; } = new VolumeState(new VolumeProgress[0]);

        public VolumeState With(VolumeProgress progress) {
            var list = new List<VolumeProgress>(List);
            list.RemoveAll(v => v.Id == progress.Id);
            list.Add(progress);
            return this with { List = list };
        }
    }
}
