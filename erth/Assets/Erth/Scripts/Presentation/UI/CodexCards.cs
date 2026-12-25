using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>도감 카드 한 칸의 내용 (그리는 일은 CodexGrid). 못 찾은 칸은 이름 대신 "아직"과 단서 한 줄.</summary>
    public sealed class CodexCard {
        public string Title, Line;
        public bool IsFound;
        public ItemId? Item;           // 그림이 있는 물건 (행사 기념 · 마법은 없음)
        public string AccentHex = "#e8c060";   // 그림이 없는 칸의 색
        public bool HasIcon = true;
    }

    /// <summary>조작 카드: 키 조각 글자 + 한 줄 설명.</summary>
    public sealed class ControlCard {
        public string Key, Line;

        /// <summary>같은 격자로 그리기 위한 카드 (그림 없이 키 이름이 제목).</summary>
        public CodexCard ToCard() {
            return new CodexCard { Title = Key, Line = Line, IsFound = true, HasIcon = false };
        }
    }

    /// <summary>도감에 올릴 카드 목록. 규칙은 Domain 서비스에서 가져오고 여기서는 모양만 정한다.</summary>
    public static class CodexCards {
        private static readonly string[] Seasons = { "봄", "여름", "가을", "겨울" };
        private const string UnknownTitle = "아직";
        private const string KeepsakeAccent = "#e8c060";
        private const int KeepsakeCount = 4;

        /// <summary>이야기책 한 권의 쪽 카드 — 끝낸 쪽은 금색 제목과 "끝냈어요", 아직인 쪽은 흐리게 목표 한 줄.</summary>
        public static List<CodexCard> StoryPages(IEnumerable<(string title, string objective, bool done)> pages) {
            var cards = new List<CodexCard>();
            foreach (var (title, objective, done) in pages) {
                cards.Add(new CodexCard { Title = title, Line = done ? "끝냈어요" : objective, IsFound = done, HasIcon = false });
            }
            return cards;
        }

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
                    Title = has ? LifeService.NameOf(id) : UnknownTitle,
                    Line = ClueOf(id),   // 얻은 뒤에도 어디서 얻는지 남겨 둔다
                    IsFound = has,
                    Item = id,
                });
            }
            for (int season = 0; season < KeepsakeCount; season++) {
                bool has = SeasonEventService.Has(keepsakes, season);
                cards.Add(new CodexCard {
                    Title = has ? SeasonEventService.KeepsakeName(season) : UnknownTitle,
                    Line = $"{SeasonEventService.EventName(season)} · {Seasons[season]}",
                    IsFound = has,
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

        /// <summary>조작 카드. 같은 키보드 2P 는 로컬 협동이 켜졌을 때만.</summary>
        public static List<ControlCard> Controls(bool hasLocalCoop) {
            var cards = new List<ControlCard> {
                new ControlCard { Key = "WASD", Line = "이동" },
                new ControlCard { Key = "Space", Line = "점프" },
                new ControlCard { Key = "C", Line = "구르기" },
                new ControlCard { Key = "F", Line = "공격 · 말 걸기 · 밭 · 상점" },
                new ControlCard { Key = "V", Line = "마법" },
                new ControlCard { Key = "E", Line = "속성 바꾸기 · 요리" },
                new ControlCard { Key = "Q", Line = "무기 바꾸기" },
                new ControlCard { Key = "Z", Line = "건설" },
                new ControlCard { Key = "Esc", Line = "메뉴" },
                new ControlCard { Key = "마우스", Line = "왼쪽 공격 · 오른쪽 마법" },
                new ControlCard { Key = "패드", Line = "X 공격 · A 점프 · B 구르기" },
            };
            if (hasLocalCoop) {
                cards.Add(new ControlCard { Key = "2P", Line = "방향키 · Enter 공격 · ' 마법" });
            }
            return cards;
        }

        /// <summary>속성 마법 카드. 배우면 이름 · 설명 · 마나, 아니면 배우는 조건.</summary>
        public static List<CodexCard> Elements(IReadOnlyList<ElementSpec> elements, ISet<string> learned, Func<int, string> pageTitle) {
            var cards = new List<CodexCard>();
            foreach (var e in elements) {
                bool has = learned.Contains(e.Id);
                string how = e.UnlockType == UnlockType.Page ? $"'{pageTitle(e.UnlockValue)}' 완성" : "하루를 만나면";
                cards.Add(new CodexCard {
                    Title = has ? e.Spell : UnknownTitle,
                    Line = has ? $"{e.Desc} · 마나 {e.ManaCost}" : how,
                    IsFound = has,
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
                    Title = has ? c.Name : UnknownTitle,
                    Line = $"{elementName(c.A)} + {elementName(c.B)}",
                    IsFound = has,
                    AccentHex = c.Colors.Count > 0 ? c.Colors[0] : KeepsakeAccent,
                });
            }
            return cards;
        }
    }
}
