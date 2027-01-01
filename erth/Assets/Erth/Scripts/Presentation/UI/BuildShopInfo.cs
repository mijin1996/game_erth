using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.UI {
    /// <summary>재료 한 줄 — 가진 수 · 필요 수.</summary>
    public readonly struct ShopCost {
        public string Res { get; }
        public int Have { get; }
        public int Need { get; }

        public ShopCost(string res, int have, int need) {
            Res = res;
            Have = have;
            Need = need;
        }

        public bool IsEnough => Have >= Need;
        public int Missing => Math.Max(0, Need - Have);
        public string Name => Res == "wood" ? "나무" : Res == "stone" ? "돌" : Res == "gold" ? "금" : Res;
    }

    /// <summary>카드 한 장의 내용.</summary>
    public sealed class ShopCard {
        public string Id = "";
        public string Name = "";
        public ShopCost[] Costs = new ShopCost[0];
        public bool IsMax;      // 최대 단계라 더 지을 수 없음
        public bool IsShort;    // 재료가 모자람 (그림을 흐리게)
    }

    /// <summary>오른쪽 쪽에 채울 내용.</summary>
    public sealed class ShopDetail {
        public string Name = "";
        public string Line1 = "", Line2 = "";
        public string Stage = "";      // 단계 점이 없는 건물(꾸미기 · 이웃집)은 "놓은 것 2개"
        public int DotsFilled, DotsTotal;   // 단계 점 — 최대 단계까지
        public ShopCost[] Rows = new ShopCost[0];
        public string ButtonText = "";
        public bool CanBuild;
        public bool IsUpgrade;
    }

    /// <summary>건설 상점의 카드 · 자세한 내용 · 글을 게임 값에서 계산한다 (화면 없이).</summary>
    public static class BuildShopInfo {
        public const string BuildText = "짓기", UpgradeText = "강화", MaxText = "최대 단계예요";

        private static readonly Dictionary<string, (string one, string two)> Effects = new Dictionary<string, (string, string)> {
            { "house", ("최대 체력이 늘어나요.", "더 높은 단계로 올리면 더 늘어요.") },
            { "shop", ("옷을 사고 팔 수 있어요.", "더 높은 단계로 올리면 더 다양해요.") },
            { "smith", ("무기를 단련해서 공격력이 올라요.", "더 높은 단계로 올리면 더 세져요.") },
            { "tower", ("활을 쓰고 적을 알아서 쏴요.", "더 높은 단계로 올리면 더 세져요.") },
            { "spring", ("마을 안에서 체력이 차올라요.", "더 높은 단계로 올리면 더 빨라요.") },
            { "library", ("마법이 세지고 마나가 늘어요.", "더 높은 단계로 올리면 더 세져요.") },
            { "mill", ("나무를 벨 때 더 많이 얻어요.", "더 높은 단계로 올리면 더 많아요.") },
            { "quarry", ("돌을 캘 때 더 많이 얻어요.", "더 높은 단계로 올리면 더 많아요.") },
            { "neighborhouse", ("새 이웃이 이사 와요.", "마을이 더 북적여요.") },
            { "field", ("작물을 심고 거둘 수 있어요.", "여러 개 놓을 수 있어요.") }
        };

        /// <summary>쉬운 말 효과 두 줄. 정해 둔 문장이 없으면 데이터의 짧은 설명을 쓴다.</summary>
        public static (string one, string two) Effect(BuildingSpec spec) {
            if (Effects.TryGetValue(spec.Id, out var text)) {
                return text;
            }
            string two = spec.Charm > 0 ? $"마을 매력이 {spec.Charm} 올라요." : "여러 개 놓을 수 있어요.";
            return spec.IsDeco ? (DecoLine(spec), two) : (spec.Desc, "더 높은 단계로 올리면 더 세져요.");
        }

        private static string DecoLine(BuildingSpec spec) {
            return spec.Id switch {
                "fountain" => "마을이 한결 예뻐져요.",
                "flower" => "꽃이 피어 마을이 밝아져요.",
                "lamp" => "밤에 불빛이 켜져요.",
                "flag" => "마을이 활기차 보여요.",
                "fence" => "마을을 둘러 꾸며요.",
                _ => spec.Desc
            };
        }

        /// <summary>지금 짓거나 올릴 때 드는 재료와 가진 수. 최대 단계면 비어 있다.</summary>
        public static ShopCost[] Costs(BuildingSpec spec, int level, Func<string, int> have) {
            if (IsMaxed(spec, level)) {
                return new ShopCost[0];
            }
            var cost = spec.CostAt(spec.IsDeco ? 0 : level);
            var list = new ShopCost[cost.Count];
            for (int i = 0; i < list.Length; i++) {
                list[i] = new ShopCost(cost[i].Res, have(cost[i].Res), cost[i].Amount);
            }
            return list;
        }

        public static bool IsMaxed(BuildingSpec spec, int level) {
            return !spec.IsDeco && level >= spec.MaxLevel;
        }

        public static ShopCard Card(BuildingSpec spec, int level, Func<string, int> have) {
            var costs = Costs(spec, level, have);
            bool isShort = false;
            foreach (var c in costs) {
                isShort |= !c.IsEnough;
            }
            return new ShopCard { Id = spec.Id, Name = spec.Name, Costs = costs, IsMax = IsMaxed(spec, level), IsShort = isShort };
        }

        public static ShopDetail Detail(BuildingSpec spec, int level, int count, Func<string, int> have) {
            var (one, two) = Effect(spec);
            var rows = Costs(spec, level, have);
            var detail = new ShopDetail { Name = spec.Name, Line1 = one, Line2 = two, Rows = rows };
            if (spec.IsDeco) {
                detail.Stage = count > 0 ? $"놓은 것 {count}개" : "";
            } else {
                detail.DotsTotal = spec.MaxLevel;
                detail.DotsFilled = Math.Min(level, spec.MaxLevel);
            }
            bool isBuilt = !spec.IsDeco && level > 0;
            detail.IsUpgrade = isBuilt && !IsMaxed(spec, level);
            if (IsMaxed(spec, level)) {
                detail.ButtonText = MaxText;
                return detail;
            }
            var lacking = Lacking(rows);
            detail.CanBuild = lacking.Count == 0;
            detail.ButtonText = detail.CanBuild ? (detail.IsUpgrade ? UpgradeText : BuildText) : ShortText(lacking);
            return detail;
        }

        private static List<ShopCost> Lacking(ShopCost[] rows) {
            var list = new List<ShopCost>();
            foreach (var r in rows) {
                if (!r.IsEnough) {
                    list.Add(r);
                }
            }
            return list;
        }

        /// <summary>'돌이 3개 모자라요' · 여럿이면 '돌 3개 · 금 2개 모자라요'.</summary>
        public static string ShortText(IReadOnlyList<ShopCost> lacking) {
            if (lacking.Count == 1) {
                return $"{lacking[0].Name}{Particle(lacking[0].Name)} {lacking[0].Missing}개 모자라요";
            }
            var parts = new List<string>();
            foreach (var c in lacking) {
                parts.Add($"{c.Name} {c.Missing}개");
            }
            return string.Join(" · ", parts) + " 모자라요";
        }

        // 받침이 있으면 '이', 없으면 '가'
        private static string Particle(string word) {
            char last = word[word.Length - 1];
            bool hasFinal = last >= 0xAC00 && last <= 0xD7A3 && (last - 0xAC00) % 28 != 0;
            return hasFinal ? "이" : "가";
        }
    }
}
