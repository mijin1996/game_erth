using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>농사 · 요리 · 진열 판매 규칙 (순수 함수, 상태는 새로 만들어 돌려준다).</summary>
    public static class LifeService {
        public const string FieldId = "field";
        public const int MaxFields = 24;
        public const int StallSlots = 6;
        private static readonly int ItemCount = Enum.GetValues(typeof(ItemId)).Length;

        private static readonly string[] NAMES = {
            "딸기", "감자", "토마토", "옥수수", "버섯", "호박", "눈배추", "서리무",
            "딸기잼", "감자수프", "옥수수빵", "버섯볶음", "호박파이",
            "버들치", "메기", "은어", "장어", "연어", "쏘가리", "빙어", "산천어", "도미"
        };
        // 작물: 성장일 · 씨앗값. 판매가는 작물 · 요리 모두
        private static readonly int[] GROW = { 2, 3, 2, 3, 2, 3, 2, 3 };
        private static readonly int[] SEED = { 3, 4, 3, 5, 3, 5, 4, 5 };
        private static readonly int[] PRICE = { 7, 11, 7, 13, 8, 14, 9, 13, 20, 28, 32, 22, 34, 8, 14, 9, 15, 10, 16, 12, 20, 24 };
        // 요리 → 재료 (2개)
        private static readonly ItemId[] INGREDIENT = { ItemId.Strawberry, ItemId.Potato, ItemId.Corn, ItemId.Mushroom, ItemId.Pumpkin };
        public const int IngredientCount = 2;

        public static LifeState Empty => new LifeState(new FarmPlot[0], new int[ItemCount], new ItemId[0]);

        public static string NameOf(ItemId id) => NAMES[(int)id];
        public static bool IsDish(ItemId id) => id >= ItemId.Jam && id <= ItemId.Pie;
        public static bool IsFish(ItemId id) => id >= ItemId.Minnow;
        public static int GrowDays(ItemId crop) => GROW[(int)crop];
        public static int SeedPrice(ItemId crop) => SEED[(int)crop];
        public static ItemId IngredientOf(ItemId dish) => INGREDIENT[dish - ItemId.Jam];

        /// <summary>그 계절(0 봄 ~ 3 겨울)에 심을 수 있는 작물 2종.</summary>
        public static ItemId[] CropsOf(int season) => new[] { (ItemId)(season * 2), (ItemId)(season * 2 + 1) };

        /// <summary>상점 레벨당 +10% (내림).</summary>
        public static int SellPrice(ItemId id, int shopLevel) => PRICE[(int)id] * (10 + Math.Max(0, shopLevel)) / 10;

        public static FarmPlot PlotAt(LifeState s, int x, int y) {
            foreach (var p in s.Plots) {
                if (p.X == x && p.Y == y) {
                    return p;
                }
            }
            return null;
        }

        public static bool IsRipe(FarmPlot p) => p != null && p.Days >= GrowDays(p.Crop);

        public static int CountOf(LifeState s, ItemId id) => s.Items[(int)id];

        private static LifeState WithPlot(LifeState s, int x, int y, FarmPlot plot) {
            var list = new List<FarmPlot>();
            foreach (var p in s.Plots) {
                if (p.X != x || p.Y != y) {
                    list.Add(p);
                }
            }
            if (plot != null) {
                list.Add(plot);
            }
            return s with { Plots = list };
        }

        private static LifeState Add(LifeState s, ItemId id, int amount) {
            var items = new int[ItemCount];
            for (int i = 0; i < items.Length; i++) {
                items[i] = s.Items[i];
            }
            items[(int)id] += amount;
            return s with { Items = items };
        }

        /// <summary>낚은 것처럼 그냥 얻는 것.</summary>
        public static LifeState Gain(LifeState s, ItemId id) => Add(s, id, 1);

        /// <summary>가진 것을 건넨다. 없으면 그대로.</summary>
        public static LifeState Give(LifeState s, ItemId id) => CountOf(s, id) > 0 ? Add(s, id, -1) : s;

        /// <summary>빈 칸에 심는다 (씨앗값은 부른 쪽이 낸다). 이미 심겨 있으면 그대로.</summary>
        public static LifeState Plant(LifeState s, int x, int y, ItemId crop) {
            return PlotAt(s, x, y) != null || crop >= ItemId.Jam ? s : WithPlot(s, x, y, new FarmPlot(x, y, crop));
        }

        public static LifeState Water(LifeState s, int x, int y) {
            var p = PlotAt(s, x, y);
            return p == null ? s : WithPlot(s, x, y, p with { Watered = true });
        }

        /// <summary>다 자란 것만 거둔다.</summary>
        public static LifeState Harvest(LifeState s, int x, int y) {
            var p = PlotAt(s, x, y);
            return IsRipe(p) ? Add(WithPlot(s, x, y, null), p.Crop, 1) : s;
        }

        /// <summary>밭을 옮기면 심은 것도 따라간다.</summary>
        public static LifeState MovePlot(LifeState s, int fromX, int fromY, int toX, int toY) {
            var p = PlotAt(s, fromX, fromY);
            return p == null ? s : WithPlot(WithPlot(s, fromX, fromY, null), toX, toY, p with { X = toX, Y = toY });
        }

        public static bool CanCook(LifeState s, ItemId dish) => IsDish(dish) && CountOf(s, IngredientOf(dish)) >= IngredientCount;

        public static LifeState Cook(LifeState s, ItemId dish) {
            return CanCook(s, dish) ? Add(Add(s, IngredientOf(dish), -IngredientCount), dish, 1) : s;
        }

        /// <summary>요리를 먹는다. 버프는 1개라 새로 먹으면 바뀐다.</summary>
        public static LifeState Eat(LifeState s, ItemId dish) {
            return IsDish(dish) && CountOf(s, dish) > 0 ? Add(s, dish, -1) with { Buff = (int)dish } : s;
        }

        public static LifeState Display(LifeState s, ItemId id) {
            if (s.Stall.Count >= StallSlots || CountOf(s, id) <= 0) {
                return s;
            }
            return Add(s, id, -1) with { Stall = new List<ItemId>(s.Stall) { id } };
        }

        public static LifeState ClearStall(LifeState s) {
            var result = s;
            foreach (var id in s.Stall) {
                result = Add(result, id, 1);
            }
            return result with { Stall = new ItemId[0] };
        }

        /// <summary>
        /// 하루가 끝남: 물 준 작물이 하루 자라고(autoWater 면 모두), 진열한 것이 팔리고, 음식 버프가 사라진다.
        /// gold = 판 값.
        /// </summary>
        public static (LifeState state, int gold) NextDay(LifeState s, int shopLevel, bool autoWater, Func<ItemId, int, int> priceOf = null) {
            var plots = new List<FarmPlot>();
            foreach (var p in s.Plots) {
                plots.Add(p with { Days = p.Watered || autoWater ? Math.Min(p.Days + 1, GrowDays(p.Crop)) : p.Days, Watered = false });
            }
            int gold = 0;
            foreach (var id in s.Stall) {
                int price = SellPrice(id, shopLevel);
                gold += priceOf == null ? price : priceOf(id, price);   // 저울 시세는 부른 쪽이 정한다
            }
            return (s with { Plots = plots, Stall = new ItemId[0], Buff = -1 }, gold);
        }

        /// <summary>저장에서 읽은 것을 안전한 모양으로.</summary>
        public static LifeState Restore(IReadOnlyList<FarmPlot> plots, IReadOnlyList<int> items, IReadOnlyList<int> stall, int buff) {
            var counts = new int[ItemCount];
            for (int i = 0; items != null && i < Math.Min(ItemCount, items.Count); i++) {
                counts[i] = Math.Max(0, items[i]);
            }
            var shown = new List<ItemId>();
            for (int i = 0; stall != null && i < stall.Count && shown.Count < StallSlots; i++) {
                if (stall[i] >= 0 && stall[i] < ItemCount) {
                    shown.Add((ItemId)stall[i]);
                }
            }
            return new LifeState(plots ?? new FarmPlot[0], counts, shown, buff >= (int)ItemId.Jam && buff <= (int)ItemId.Pie ? buff : -1);
        }
    }
}
