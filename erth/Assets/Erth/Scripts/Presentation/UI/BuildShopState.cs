using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.UI {
    /// <summary>건설 상점의 분류 탭 — 살림 · 생산 · 방어·마법 · 꾸미기.</summary>
    public enum ShopTab { Living, Produce, Defense, Decor }

    /// <summary>분류 이름 · 순서 · 어느 건물이 어느 분류인지. 화면은 모르고 이름표만 다룬다.</summary>
    public static class BuildShopTabs {
        public const int Count = 4;
        public static readonly string[] Names = { "살림", "생산", "방어·마법", "꾸미기" };

        private static readonly string[][] Ids = {
            new[] { "house", "shop", "smith", "neighborhouse" },
            new[] { "mill", "quarry" },
            new[] { "tower", "spring", "library" },
            new[] { "fountain", "flower", "lamp", "flag", "fence", "field" }
        };

        /// <summary>옆 탭으로 — 양 끝은 반대편으로 이어진다.</summary>
        public static ShopTab Step(ShopTab current, int step) {
            int next = ((int)current + step) % Count;
            return (ShopTab)(next < 0 ? next + Count : next);
        }

        /// <summary>건물이 들어 있는 분류. 어디에도 없는 건물은 꾸미기 (새 건물이 사라지지 않게).</summary>
        public static ShopTab Of(string buildingId) {
            for (int tab = 0; tab < Count; tab++) {
                if (Array.IndexOf(Ids[tab], buildingId) >= 0) {
                    return (ShopTab)tab;
                }
            }
            return ShopTab.Decor;
        }

        /// <summary>한 분류의 건물을 정해진 순서로. 데이터에 없는 건물은 건너뛰고, 분류에 없는 건물은 꾸미기 끝에 붙인다.</summary>
        public static List<BuildingSpec> BuildingsOf(ShopTab tab, IReadOnlyList<BuildingSpec> all) {
            var list = new List<BuildingSpec>();
            foreach (var id in Ids[(int)tab]) {
                var found = Find(all, id);
                if (found != null) {
                    list.Add(found);
                }
            }
            if (tab == ShopTab.Decor) {
                foreach (var spec in all) {
                    if (!IsListed(spec.Id)) {
                        list.Add(spec);
                    }
                }
            }
            return list;
        }

        private static bool IsListed(string id) {
            foreach (var ids in Ids) {
                if (Array.IndexOf(ids, id) >= 0) {
                    return true;
                }
            }
            return false;
        }

        private static BuildingSpec Find(IReadOnlyList<BuildingSpec> all, string id) {
            foreach (var spec in all) {
                if (spec.Id == id) {
                    return spec;
                }
            }
            return null;
        }
    }

    /// <summary>건설 상점이 지금 어디를 보고 있나 — 탭 · 고른 카드. 숫자만 다룬다 (쪽은 고른 카드가 있는 쪽).</summary>
    public sealed class BuildShopState {
        public const int Columns = 2, PerPage = 4;

        public ShopTab Tab { get; private set; } = ShopTab.Living;
        public int Index { get; private set; }
        public int Page => Index / PerPage;

        public static int PageCount(int total) {
            return Math.Max(1, (total + PerPage - 1) / PerPage);
        }

        public void SelectTab(ShopTab tab) {
            Tab = tab;
            Index = 0;
        }

        public void StepTab(int step) {
            SelectTab(BuildShopTabs.Step(Tab, step));
        }

        public void Select(int index, int total) {
            if (index >= 0 && index < total) {
                Index = index;
            }
        }

        /// <summary>카드를 옮긴다 (dx 옆 · dy 줄). 없는 칸으로는 가지 않고 끝에서 멈춘다.</summary>
        public void Move(int dx, int dy, int total) {
            int next = Index + dx + dy * Columns;
            if (dx != 0 && (Index % Columns + dx < 0 || Index % Columns + dx >= Columns)) {
                return;   // 줄 끝에서 옆 줄로 넘어가지 않는다
            }
            Select(next, total);
        }

        /// <summary>쪽을 넘긴다 (pages 양수 = 다음). 넘긴 쪽의 첫 카드가 골라진다.</summary>
        public void Turn(int pages, int total) {
            int target = Math.Max(0, Math.Min(PageCount(total) - 1, Page + pages));
            if (target != Page) {
                Select(target * PerPage, total);
            }
        }
    }
}
