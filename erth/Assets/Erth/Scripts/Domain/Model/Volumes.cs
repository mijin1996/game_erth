using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>이야기책 한 권(2권부터). 1권(숲)은 story.pages 이고, OpensAfter 가 이 권을 여는 앞 권이다.</summary>
    public sealed record VolumeSpec(string Id, string Name, string OpensAfter, IReadOnlyList<PageSpec> Pages);

    /// <summary>한 권의 진행. Catch 는 밤 물고기 수, IsOpened 는 "열림" 연출을 이미 보여 줬는가.</summary>
    public sealed record VolumeProgress(string Id, IReadOnlyList<bool> Pages, int Catch = 0, bool IsOpened = false);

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
