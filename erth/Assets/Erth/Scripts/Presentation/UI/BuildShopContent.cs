using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.UI {
    /// <summary>건설 상점 화면에 채울 내용 전부 — 탭 · 카드 · 고른 건물의 자세한 내용 · 가진 재료. 화면은 이것만 보고 그린다.</summary>
    public sealed class BuildShopContent {
        public static readonly string[] Resources = { "wood", "stone", "gold" };

        public ShopTab Tab;
        public int Selected;               // 이 분류 안에서 고른 카드 번호
        public int Page, PageCount = 1;
        public ShopCard[] Cards = new ShopCard[0];   // 이 분류의 카드 전부 (한 쪽에 4장씩 보인다)
        public ShopDetail Detail = new ShopDetail();
        public int[] Have = new int[3];    // 나무 · 돌 · 금

        public ShopCard SelectedCard => Selected >= 0 && Selected < Cards.Length ? Cards[Selected] : null;

        /// <summary>지금 보는 쪽에 올라가는 카드 (쪽 안 번호 → 카드).</summary>
        public ShopCard CardAt(int slot) {
            int index = Page * BuildShopState.PerPage + slot;
            return index < Cards.Length ? Cards[index] : null;
        }

        public static BuildShopContent Of(BuildShopState state, IReadOnlyList<BuildingSpec> all, Func<string, int> levelOf, Func<string, int> countOf, Func<string, int> have) {
            var specs = BuildShopTabs.BuildingsOf(state.Tab, all);
            var content = new BuildShopContent { Tab = state.Tab, Selected = state.Index, Page = state.Page, PageCount = BuildShopState.PageCount(specs.Count) };
            content.Cards = new ShopCard[specs.Count];
            for (int i = 0; i < specs.Count; i++) {
                content.Cards[i] = BuildShopInfo.Card(specs[i], levelOf(specs[i].Id), have);
            }
            for (int i = 0; i < Resources.Length; i++) {
                content.Have[i] = have(Resources[i]);
            }
            if (state.Index < specs.Count) {
                var spec = specs[state.Index];
                content.Detail = BuildShopInfo.Detail(spec, levelOf(spec.Id), countOf(spec.Id), have);
            }
            return content;
        }
    }
}
