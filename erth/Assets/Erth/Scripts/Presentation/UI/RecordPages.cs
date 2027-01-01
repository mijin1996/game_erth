using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>오른쪽 쪽에 보이는 고른 칸의 자세한 내용.</summary>
    public sealed class BookDetail {
        public string Title = "";
        public string[] Lines = new string[0];   // 그림 옆 짧은 줄 (세 줄까지)
        public string Body = "";                 // 가름선 아래 긴 글
        public string NoteTitle = "", Note = "";  // 아래 말풍선 상자
    }

    /// <summary>왼쪽 쪽의 칸 하나 (격자 칸이거나 목록 줄).</summary>
    public sealed class BookTile {
        public string Label = "";      // 못 얻은 칸은 비워 두고 자물쇠 그림을 보인다
        public string Hint = "";       // 얻는 곳 · 진행 한 줄
        public string Short = "";      // 작은 칸용 짧은 조건 (있으면 이것을, 없으면 Hint 를 줄여 쓴다)
        public bool IsLocked, IsMarked, IsNow;
        public ItemId? Item;
        public TalentId? Talent;
        public string AccentHex = "";  // 그림이 없는 칸의 색
        public float Ratio = -1f;      // 0~1 이면 줄 아래 막대
        public BookDetail Detail = new BookDetail();

        public const int ShortHintMax = 8;   // 격자 칸(폭 40)에 두 줄로 들어가는 글자 수 (한 줄 네 글자)
        private static readonly string[] Particles = { "를", "을", "은", "는", "이", "가" };

        /// <summary>
        /// 작은 칸에 보일 얻는 곳의 짧은 뜻 — 첫 마디만, 따옴표가 있으면 그 안의 이름, 없으면 첫 낱말의 조사를 뗀다
        /// ("하루를 만나면" → "하루", "'마을의 씨앗' 완성 시" → "마을의 씨앗"). 그래도 길면 줄임표.
        /// </summary>
        public string ShortHint {
            get {
                if (Short.Length > 0) {
                    return Short;
                }
                int cut = Hint.IndexOf(" · ", StringComparison.Ordinal);
                string first = cut < 0 ? Hint : Hint.Substring(0, cut);
                int open = first.IndexOf('\'');
                int close = open >= 0 ? first.IndexOf('\'', open + 1) : -1;
                string word;
                if (close > open + 1) {
                    word = first.Substring(open + 1, close - open - 1);
                } else {
                    word = first;   // 조사가 붙은 낱말로 시작하면("하루를 ...") 그 낱말만
                    string head = first.Split(' ')[0];
                    foreach (var particle in Particles) {
                        if (head.Length > 2 && head.EndsWith(particle, StringComparison.Ordinal)) {
                            word = head.Substring(0, head.Length - 1);
                            break;
                        }
                    }
                }
                return word.Length > ShortHintMax ? word.Substring(0, ShortHintMax) + "…" : word;
            }
        }
    }

    /// <summary>한 탭이 책에 올리는 내용 한 벌. Columns 가 5 이면 격자, 1 이면 목록.</summary>
    public sealed class BookPage {
        public RecordTab Tab;
        public string Title = "", CountText = "";
        public int FoundCount;        // 탭 전체에서 얻은 수 — 새 항목(N) 판단에 쓴다
        public string[] Chips = new string[0];
        public int Chip, Columns = RecordBookLayout.Columns, StartSelected;
        public BookTile[] Tiles = new BookTile[0];
    }

    public sealed class StoryPageInfo {
        public readonly string Title, Objective;
        public readonly bool IsDone;

        public StoryPageInfo(string title, string objective, bool isDone) {
            Title = title;
            Objective = objective;
            IsDone = isDone;
        }
    }

    public sealed class StoryGroup {
        public readonly string Name;
        public readonly List<StoryPageInfo> Pages;

        public StoryGroup(string name, List<StoryPageInfo> pages) {
            Name = name;
            Pages = pages;
        }
    }

    /// <summary>탭별 책 내용을 만든다. 게임 상태는 읽기만 하고 규칙은 Domain 서비스에서 가져온다 (카드 글은 CodexCards 를 그대로 쓴다).</summary>
    public static class RecordPages {
        public const string UnknownTitle = "아직 몰라요";   // 못 얻은 칸의 이름 자리 — 칸에는 자물쇠 그림이 뜬다
        private static readonly string[] CollectionChips = { "작물", "요리", "물고기", "기타" };
        private static readonly int[] CollectionStart = { 0, 8, 13, 22 };   // CodexCards.Collection 순서: 작물 8 · 요리 5 · 물고기 9 · 기념 4

        private static BookTile FromCard(CodexCard card, string kind) {
            var tile = new BookTile {
                Label = card.IsLocked ? "" : card.Title,
                Hint = card.Line,
                Short = card.Short,
                IsLocked = card.IsLocked,
                Item = card.Item,
                AccentHex = card.AccentHex,
            };
            // 수집은 "밭 · 봄" 한 줄 그대로, 마법은 "설명 · 마나" 를 줄로 나눈다
            string[] parts = card.IsLocked || kind.Length > 0 ? new[] { card.Line } : card.Line.Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries);
            tile.Detail = new BookDetail {
                Title = card.IsLocked ? UnknownTitle : card.Title,
                Lines = kind.Length == 0 ? parts : new[] { kind }.Concat(parts).ToArray(),
                NoteTitle = card.IsLocked ? "얻으면" : "",
                Note = card.IsLocked ? "이름과 그림이 보여요" : "",
            };
            return tile;
        }

        /// <summary>수집 탭: 작물 · 요리 · 물고기 · 기념 + 야간 재료. chip 은 분류 번호.</summary>
        public static BookPage Collection(int found, int keepsakes, ForgeState forge, int chip) {
            var all = CodexCards.Collection(found, keepsakes);
            var night = CodexCards.Night(forge);
            chip = Math.Max(0, Math.Min(CollectionChips.Length - 1, chip));
            int from = CollectionStart[chip];
            var slice = chip == 3 ? all.Skip(from).Concat(night) : all.Skip(from).Take(CollectionStart[chip + 1] - from);
            var cards = slice.ToList();
            var tiles = cards.Select(c => FromCard(c, CollectionChips[chip])).ToArray();
            int inChip = cards.Count(c => c.IsFound);
            int total = all.Count(c => c.IsFound) + night.Count(c => c.IsFound);
            return new BookPage {
                Tab = RecordTab.Collection, Title = "수집 도감", Chips = CollectionChips, Chip = chip,
                Tiles = tiles, CountText = $"{inChip} / {tiles.Length}", FoundCount = total,
            };
        }

        /// <summary>마법 탭: 속성 마법 · 조합 마법 두 분류.</summary>
        public static BookPage Magic(IReadOnlyList<ElementSpec> elements, ISet<string> learned, Func<int, string> pageTitle,
            IReadOnlyList<ComboSpec> combos, Func<string, string> elementName, ISet<string> foundCombos, int chip) {
            var spells = CodexCards.Elements(elements, learned, pageTitle);
            var mixes = CodexCards.Combos(combos, elementName, foundCombos);
            chip = Math.Max(0, Math.Min(1, chip));
            var cards = chip == 0 ? spells : mixes;
            var tiles = cards.Select(c => FromCard(c, "")).ToArray();
            return new BookPage {
                Tab = RecordTab.Magic, Title = "마법 도감", Chips = new[] { "속성", "조합" }, Chip = chip,
                Tiles = tiles, CountText = $"{cards.Count(c => c.IsFound)} / {tiles.Length}",
                FoundCount = spells.Count(c => c.IsFound) + mixes.Count(c => c.IsFound),
            };
        }

        /// <summary>이야기 탭: 권(분류)마다 쪽 칸. 끝낸 쪽은 ✓, 첫 안 끝낸 쪽이 '지금 읽는 쪽'.</summary>
        public static BookPage Story(IReadOnlyList<StoryGroup> groups, int chip, string footer, string zones) {
            chip = Math.Max(0, Math.Min(groups.Count - 1, chip));
            var pages = groups[chip].Pages;
            int now = pages.FindIndex(p => !p.IsDone);
            var tiles = new BookTile[pages.Count];
            for (int i = 0; i < tiles.Length; i++) {
                var info = pages[i];
                bool isNow = i == now;
                string state = info.IsDone ? "다 읽은 이야기" : isNow ? "지금 읽는 이야기" : "아직 먼 이야기";
                tiles[i] = new BookTile {
                    Label = info.Title, Hint = state, IsMarked = info.IsDone, IsNow = isNow,
                    Detail = new BookDetail {
                        Title = info.Title, Lines = new[] { state },
                        Body = string.IsNullOrEmpty(zones) ? info.Objective : info.Objective + "\n\n" + zones,
                        NoteTitle = footer.Length > 0 ? "지금 세상" : "", Note = footer,
                    },
                };
            }
            int done = pages.Count(p => p.IsDone);
            return new BookPage {
                Tab = RecordTab.Story, Title = "이야기", Columns = 1, CountText = $"{done} / {tiles.Length}",
                Chips = groups.Count > 1 ? groups.Select(g => g.Name).ToArray() : new string[0], Chip = chip,
                Tiles = tiles, StartSelected = Math.Max(0, now < 0 ? tiles.Length - 1 : now),
                FoundCount = groups.Sum(g => g.Pages.Count(p => p.IsDone)),
            };
        }

        /// <summary>목표 탭: 갈래마다 한 줄. 고른 갈래가 처음 골라진다. 동굴 · 야간 재료 · 강화는 오른쪽 쪽 아래에.</summary>
        public static BookPage Goal(IReadOnlyList<BranchSpec> specs, BranchState state, Func<string, int> built, bool isUnlocked,
            RecordStatus.CaveStatus cave, string materials, string forge) {
            string status = $"{cave.Title} · {cave.Line}\n야간 재료  {materials}\n강화  {forge.Replace("\n", "  ")}";
            var tiles = new BookTile[specs.Count];
            for (int i = 0; i < tiles.Length; i++) {
                var row = GoalScreen.RowOf(specs[i], state, built);
                tiles[i] = new BookTile {
                    Label = row.Title, Hint = row.Line, IsMarked = row.IsSelected, IsLocked = !isUnlocked, Ratio = row.Ratio,
                    Detail = new BookDetail {
                        Title = specs[i].Name, Lines = new[] { row.Line }, Body = status,
                        NoteTitle = "고르기", Note = isUnlocked ? GoalScreen.PickNote : GoalScreen.LockedNote,
                    },
                };
            }
            int selected = Array.FindIndex(specs.ToArray(), s => s.Id == state.Selected);
            return new BookPage { Tab = RecordTab.Goal, Title = "목표", Columns = 1, Tiles = tiles, StartSelected = Math.Max(0, selected) };
        }

        /// <summary>재능 탭: 주력 없음 + 재능 다섯. 주력인 칸이 처음 골라진다.</summary>
        public static BookPage Talent(GrowthState state) {
            int cells = GrowthState.TalentCount + 1;
            int focus = TalentScreen.FocusCell(state);
            const string note = "주력으로 고른 재능은 경험을 2배로 받아요";
            var tiles = new BookTile[cells];
            for (int i = 0; i < cells; i++) {
                bool isFocus = i == focus;
                var id = i == 0 ? (TalentId?)null : (TalentId)(i - 1);
                tiles[i] = new BookTile {
                    Label = id == null ? "주력 없음" : $"{GrowthService.NameOf(id.Value)}  Lv {GrowthService.TalentLevel(state, id.Value)}",
                    Hint = isFocus && id != null ? "주력 재능" : "", IsMarked = isFocus, Talent = id,
                    Detail = new BookDetail {
                        Title = id == null ? "주력 없음" : GrowthService.NameOf(id.Value),
                        Lines = id == null ? new[] { "경험이 재능마다 따로 쌓여요" } : new[] { $"Lv {GrowthService.TalentLevel(state, id.Value)}", isFocus ? "주력 재능" : "" },
                        NoteTitle = "주력", Note = note,
                    },
                };
            }
            return new BookPage { Tab = RecordTab.Talent, Title = "재능", Columns = 1, Tiles = tiles, StartSelected = focus };
        }
    }
}
