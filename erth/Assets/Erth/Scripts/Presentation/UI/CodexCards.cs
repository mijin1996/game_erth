using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>도감 카드 한 칸의 내용 (그리는 일은 CodexGrid). 못 얻은 칸(수집 · 마법)은 이름을 가리고 자물쇠와 얻는 조건 한 줄.</summary>
    public sealed class CodexCard {
        public string Title, Line;
        public string Short = "";      // 작은 칸에 보일 두 줄 이내 짧은 조건 (없으면 Line 에서 줄여 쓴다)
        public bool IsFound;
        public ItemId? Item;           // 그림이 있는 물건 (행사 기념 · 마법은 없음)
        public string AccentHex = "#e8c060";   // 그림이 없는 칸의 색
        public bool HasIcon = true;
        public bool IsLocked;          // 못 연 칸 — 자물쇠 + 열리는 조건 (이름은 가린다)
    }

    /// <summary>도감에 올릴 카드 목록. 규칙은 Domain 서비스에서 가져오고 여기서는 모양만 정한다.</summary>
    public static class CodexCards {
        private static readonly string[] Seasons = { "봄", "여름", "가을", "겨울" };
        private const string KeepsakeAccent = "#e8c060";
        private const int KeepsakeCount = 4;

        /// <summary>「숲의 이야기」 완성 창의 기록 일곱 칸 — 큰 값 위에, 이름은 아래에.</summary>
        public static List<CodexCard> ClearStats(int minutes, int kills, int grazes, int combos, int villageLevel, int charm, int foundCombos, int totalCombos) {
            var stats = new[] {
                ($"{minutes}분", "플레이 시간"), (kills.ToString(), "정화한 몬스터"), (grazes.ToString(), "스치기"), ($"{combos}회", "조합 마법"),
                ($"Lv {villageLevel}", "마을"), (charm.ToString(), "매력"), ($"{foundCombos}/{totalCombos}", "발견한 조합")
            };
            var cards = new List<CodexCard>();
            foreach (var (value, label) in stats) {
                cards.Add(new CodexCard { Title = value, Line = label, IsFound = true, HasIcon = false });
            }
            return cards;
        }

        /// <summary>수집 도감 26칸: 작물 8 · 요리 5 · 물고기 9 · 행사 기념 4.</summary>
        public static List<CodexCard> Collection(int found, int keepsakes) {
            var cards = new List<CodexCard>();
            for (var id = ItemId.Strawberry; id <= ItemId.Seafish; id++) {
                bool has = LivingService.Has(found, id);
                cards.Add(new CodexCard {
                    Title = has ? LifeService.NameOf(id) : "",
                    Line = ClueOf(id),   // 얻은 뒤에도 어디서 얻는지 남겨 둔다
                    IsFound = has,
                    IsLocked = !has,
                    Item = id,
                });
            }
            for (int season = 0; season < KeepsakeCount; season++) {
                bool has = SeasonEventService.Has(keepsakes, season);
                cards.Add(new CodexCard {
                    Title = has ? SeasonEventService.KeepsakeName(season) : "",
                    Line = $"{SeasonEventService.EventName(season)} · {Seasons[season]}",
                    IsFound = has,
                    IsLocked = !has,
                    AccentHex = KeepsakeAccent,
                });
            }
            return cards;
        }

        /// <summary>야간 재료 네 칸 (봄~겨울). 가진 것은 이름과 개수, 못 가진 것은 자물쇠와 얻는 곳.</summary>
        public static List<CodexCard> Night(ForgeState forge) {
            var cards = new List<CodexCard>();
            for (int season = 0; season < ForgeState.MaterialKinds; season++) {
                int count = forge.MaterialCount(season);
                bool has = count > 0;
                cards.Add(new CodexCard {
                    Title = has ? SeasonMonsterService.MaterialName(season) : "",
                    Line = has ? $"{count}개 · {Seasons[season]}" : $"{Seasons[season]} 밤 · 침공 · 채집",
                    IsFound = has,
                    IsLocked = !has,
                    AccentHex = KeepsakeAccent,
                });
            }
            return cards;
        }

        /// <summary>못 찾은 칸의 단서: 어디서 얻는지.</summary>
        public static string ClueOf(ItemId id) {
            if (id < ItemId.Jam) {
                return $"밭 · {Seasons[(int)id / 2]}";
            }
            if (id <= ItemId.Pie) {
                return $"요리 · {LifeService.NameOf(LifeService.IngredientOf(id))}";
            }
            if (id == ItemId.Seafish) {
                return "바다 · 물가에서 낚시";
            }
            int fish = id - ItemId.Minnow;
            return $"연못 · {Seasons[fish / 2]} {(fish % 2 == 1 ? "밤" : "낮")}";
        }

        /// <summary>속성 마법 카드. 배우면 이름 · 설명 · 마나, 아니면 배우는 조건.</summary>
        public static List<CodexCard> Elements(IReadOnlyList<ElementSpec> elements, ISet<string> learned, Func<int, string> pageTitle) {
            var cards = new List<CodexCard>();
            foreach (var e in elements) {
                bool has = learned.Contains(e.Id);
                string how = e.UnlockType == UnlockType.Page ? $"'{pageTitle(e.UnlockValue)}' 완성 시" : "하루를 만나면";
                cards.Add(new CodexCard {
                    Title = has ? e.Spell : "",
                    Line = has ? $"{e.Desc} · 마나 {e.ManaCost}" : how,
                    Short = e.UnlockType == UnlockType.Page ? $"{e.UnlockValue + 1}쪽 완성" : "하루 만남",
                    IsFound = has,
                    IsLocked = !has,
                    AccentHex = e.Colors.Count > 2 ? e.Colors[2] : KeepsakeAccent,
                });
            }
            return cards;
        }

        /// <summary>조합 마법 카드. 찾으면 이름과 재료, 못 찾았으면 재료 속성 힌트만.</summary>
        public static List<CodexCard> Combos(IReadOnlyList<ComboSpec> combos, Func<string, string> elementName, ISet<string> foundIds) {
            var cards = new List<CodexCard>();
            foreach (var c in combos) {
                bool has = foundIds.Contains(c.Id);
                cards.Add(new CodexCard {
                    Title = has ? c.Name : "",
                    Line = $"{elementName(c.A)} + {elementName(c.B)}",
                    IsFound = has,
                    IsLocked = !has,
                    AccentHex = c.Colors.Count > 0 ? c.Colors[0] : KeepsakeAccent,
                });
            }
            return cards;
        }
    }
}
