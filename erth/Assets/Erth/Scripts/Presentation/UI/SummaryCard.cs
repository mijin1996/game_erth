using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>하루 정산 카드: 별 3개(모으기 · 싸우기 · 가꾸기), 얻은 것, 한 일, 내일 할 일. 조각은 하이어라키에서 고친다.</summary>
    public sealed class SummaryCard : MonoBehaviour {
        private const float Dot = 3f;   // 별 도트 한 칸
        // 9×9 도트 별: {줄, 시작 칸, 칸 수}
        private static readonly int[,] STAR = {
            { 0, 4, 1 }, { 1, 3, 3 }, { 2, 3, 3 }, { 3, 0, 9 }, { 4, 1, 7 }, { 5, 2, 5 }, { 6, 2, 5 }, { 7, 1, 3 }, { 7, 5, 3 }, { 8, 1, 2 }, { 8, 6, 2 }
        };
        private static readonly Color Unlit = new Color(0.28f, 0.29f, 0.36f);
        private static readonly Color Cell = new Color(0.16f, 0.17f, 0.25f);

        public RectTransform ribbon, next;
        public Text night, wood, stone, gold, kills, built, sold, grown;
        public RectTransform[] stars;

        public static SummaryCard Create(Transform parent) {
            var top = new Vector2(0.5f, 1f);
            var box = UiKit.Box(parent, "Card", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(440f, 290f), UiKit.Panel);
            var card = box.gameObject.AddComponent<SummaryCard>();
            var t = box.transform;
            card.ribbon = UiKit.Box(t, "Ribbon", top, new Vector2(0f, 16f), new Vector2(280f, 34f), Pal.Hex("#b13e53")).rectTransform;
            card.night = UiKit.Label(t, "Night", top, new Vector2(0f, -22f), new Vector2(420f, 14f), 11, TextAnchor.MiddleCenter, UiKit.Gold);

            string[] names = { "모으기", "싸우기", "가꾸기" };
            card.stars = new RectTransform[names.Length];
            for (int i = 0; i < names.Length; i++) {
                float x = (i - 1) * 90f;
                card.stars[i] = Star(t, "Star " + (i + 1), new Vector2(x, -38f));
                UiKit.Label(t, "Star Name " + (i + 1), top, new Vector2(x, -66f), new Vector2(80f, 14f), 10, TextAnchor.MiddleCenter, UiKit.Paper, names[i]);
            }

            card.wood = Resource(t, "Wood", "wood", -138f);
            card.stone = Resource(t, "Stone", "stone", 0f);
            card.gold = Resource(t, "Gold", "gold", 138f);

            card.kills = Pair(t, "Kills", "물리친 괴물", new Vector2(-104f, -128f));
            card.built = Pair(t, "Built", "짓거나 강화", new Vector2(104f, -128f));
            card.sold = Pair(t, "Sold", "판 것", new Vector2(-104f, -172f));
            card.grown = Pair(t, "Grown", "자란 작물", new Vector2(104f, -172f));

            card.next = UiKit.Box(t, "Next", top, new Vector2(0f, -222f), new Vector2(414f, 56f), Cell).rectTransform;
            UiKit.Label(card.next, "Header", top, new Vector2(0f, -4f), new Vector2(400f, 14f), 10, TextAnchor.MiddleCenter, UiKit.Gold, "내일 할 일");
            return card;
        }

        public void Show(DayTally today, int woodGain, int stoneGain, string soldNote, string grownNote, string nightNote) {
            night.text = nightNote;
            wood.text = "+" + woodGain;
            stone.text = "+" + stoneGain;
            gold.text = "+" + today.Gold;
            kills.text = today.Kills.ToString();
            built.text = today.Built.ToString();
            sold.text = soldNote;
            grown.text = grownNote;
            // 오늘 그 일을 했으면 별이 켜진다 (보여 주기만 하고 보상은 없다)
            bool[] lit = { woodGain + stoneGain > 0, today.Kills > 0, today.Built > 0 || soldNote != "없음" || !grownNote.StartsWith("0칸") };
            for (int i = 0; i < stars.Length && i < lit.Length; i++) {
                foreach (var dot in stars[i].GetComponentsInChildren<Image>(true)) {
                    dot.color = lit[i] ? UiKit.Gold : Unlit;
                }
            }
        }

        private static RectTransform Star(Transform parent, string name, Vector2 pos) {
            var star = UiKit.Area(parent, name, new Vector2(0.5f, 1f), pos, new Vector2(9f * Dot, 9f * Dot));
            for (int i = 0; i < STAR.GetLength(0); i++) {
                var row = UiKit.Area(star, "Dot " + (i + 1), new Vector2(0f, 1f), new Vector2(STAR[i, 1] * Dot, -STAR[i, 0] * Dot), new Vector2(STAR[i, 2] * Dot, Dot));
                var img = row.gameObject.AddComponent<Image>();
                img.color = Unlit;
                img.raycastTarget = false;
            }
            return star;
        }

        private static Text Resource(Transform parent, string name, string res, float x) {
            var cell = UiKit.Box(parent, name, new Vector2(0.5f, 1f), new Vector2(x, -86f), new Vector2(132f, 34f), Cell).transform;
            UiKit.Picture(cell, "Icon", new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(20f, 20f), WorldArt.Pickup(res));
            return UiKit.Label(cell, "Value", new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(84f, 22f), 16, TextAnchor.MiddleRight, UiKit.Paper, "+0");
        }

        private static Text Pair(Transform parent, string name, string header, Vector2 pos) {
            var cell = UiKit.Box(parent, name, new Vector2(0.5f, 1f), pos, new Vector2(206f, 40f), Cell).transform;
            UiKit.Label(cell, "Header", new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(196f, 13f), 9, TextAnchor.MiddleCenter, Pal.Hex("#94b0c2"), header);
            var value = UiKit.Label(cell, "Value", new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(196f, 20f), 12, TextAnchor.MiddleCenter, UiKit.Paper, "0");
            value.verticalOverflow = VerticalWrapMode.Truncate;
            value.resizeTextForBestFit = true;
            value.resizeTextMinSize = 8;
            value.resizeTextMaxSize = 12;
            return value;
        }
    }
}
