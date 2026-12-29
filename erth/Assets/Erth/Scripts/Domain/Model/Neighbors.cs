using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>주민 하나의 데이터: 생일(계절 0 봄~3 겨울 · 그 계절의 날), 좋아하는 것, 소식 문구, 답례. Role 은 하는 일, Perk 는 이 주민이 와서 새로 쓸 수 있게 되는 것(둘 다 없으면 빈 글).</summary>
    public sealed record NeighborSpec(string Id, string Name, int Season, int Day, ItemId Likes,
        IReadOnlyList<string> News, int ThanksGold, WardrobeGift Clothes, string Role = "", string Perk = "");

    /// <summary>주민과의 사이. TalkedDay · GiftDay 는 마지막으로 대화 · 선물한 일차 (0 = 없음). IsThanksGot · IsFurnitureGot 은 호감 30 · 80 보상을 받았는지.</summary>
    public sealed record Friend(string Id, int Affinity = 0, int TalkedDay = 0, int GiftDay = 0, bool IsBirthdayGifted = false,
        bool IsThanksGot = false, bool IsFurnitureGot = false, bool IsWelcomed = false, bool IsHoused = false);

    /// <summary>Day 일차의 소식 주민(News)과 들었는지, 주민별 호감.</summary>
    public sealed record NeighborState(int Day, string News, bool IsNewsHeard, IReadOnlyList<Friend> Friends) {
        public static NeighborState None { get; } = new NeighborState(0, null, false, new Friend[0]);

        public Friend Of(string id) {
            foreach (var f in Friends) {
                if (f.Id == id) {
                    return f;
                }
            }
            return new Friend(id);
        }

        public NeighborState With(Friend friend) {
            var list = new List<Friend>(Friends);
            list.RemoveAll(f => f.Id == friend.Id);
            list.Add(friend);
            return this with { Friends = list };
        }
    }
}
