using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>작물 8 · 요리 5. 작물은 계절 순서(봄 2 · 여름 2 · 가을 2 · 겨울 2)라 번호를 바꾸지 않는다.</summary>
    public enum ItemId {
        Strawberry, Potato, Tomato, Corn, Mushroom, Pumpkin, SnowCabbage, FrostRadish,
        Jam, Soup, Bread, Stirfry, Pie,
        // 물고기: 계절마다 (낮, 밤). 저장값이라 뒤에만 더한다
        Minnow, Catfish, Sweetfish, Eel, Salmon, Perch, Smelt, Cherrysalmon,
        // 바다 낚시 (저장값이라 맨 뒤에만 더한다)
        Seafish
    }

    /// <summary>밭 한 칸에 심은 것.</summary>
    public sealed record FarmPlot(int X, int Y, ItemId Crop, int Days = 0, bool Watered = false);

    /// <summary>
    /// 생활 상태 (불변): 밭 · 가진 것 · 진열대 · 오늘 먹은 음식.
    /// Items 는 ItemId 순서의 개수, Stall 은 진열한 물건(최대 6), Buff 는 먹은 요리 번호(-1 없음).
    /// </summary>
    public sealed record LifeState(IReadOnlyList<FarmPlot> Plots, IReadOnlyList<int> Items, IReadOnlyList<ItemId> Stall, int Buff = -1);
}
