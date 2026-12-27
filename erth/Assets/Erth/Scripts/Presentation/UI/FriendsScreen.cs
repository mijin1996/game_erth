using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>이웃 창: 주민 카드 격자 (이름 · 호감 하트 · 단계 · 좋아하는 것 · 생일 · 소식). 열 때마다 다시 그린다.</summary>
    public static class FriendsScreen {
        public const string CardsName = "Cards";
        private static readonly Color MetBack = new Color(0.17f, 0.19f, 0.31f, 1f);
        private static readonly Color LockedBack = new Color(0.1f, 0.11f, 0.19f, 1f);
        private static readonly Color Dim = new Color(0.58f, 0.69f, 0.76f, 1f);
        private static readonly Color BarBack = new Color(0.07f, 0.08f, 0.14f, 1f);
        private static readonly Color BarTick = new Color(0.58f, 0.69f, 0.76f, 0.9f);
        private static readonly Color Heart = new Color(1f, 0.56f, 0.64f, 1f);

        /// <summary>카드 격자를 새로 그린다 (옛 격자는 지운다). 돌려주는 것은 격자 뿌리.</summary>
        public static RectTransform Fill(Transform panel, IList<FriendCard> cards) {
            var old = panel.Find(CardsName);
            if (old != null) {
                if (Application.isPlaying) {
                    Object.Destroy(old.gameObject);
                } else {
                    Object.DestroyImmediate(old.gameObject);
                }
            }
            var holder = UiKit.Area(panel, CardsName, new Vector2(0.5f, 1f), new Vector2(0f, -FriendsLayout.Top),
                new Vector2(FriendsLayout.Width, FriendsLayout.GridHeight(cards.Count)));
            var top = new Vector2(0.5f, 1f);
            float w = FriendsLayout.CardWidth;
            for (int i = 0; i < cards.Count; i++) {
                float x = -FriendsLayout.Width / 2f + (i % FriendsLayout.Columns) * (w + FriendsLayout.Gap) + w / 2f;
                float y = -(i / FriendsLayout.Columns) * (FriendsLayout.CardHeight + FriendsLayout.Gap);
                var area = UiKit.Box(holder, "Friend " + (i + 1), top, new Vector2(x, y), new Vector2(w, FriendsLayout.CardHeight), cards[i].IsMet ? MetBack : LockedBack);
                area.raycastTarget = false;
                area.rectTransform.pivot = new Vector2(0.5f, 1f);
                Draw(area.rectTransform, cards[i]);
            }
            return holder;
        }

        private static void Draw(RectTransform card, FriendCard c) {
            float inner = card.sizeDelta.x - 2f * FriendsLayout.Pad;
            float y = FriendsLayout.Pad;
            if (!c.IsMet) {
                // 자물쇠 + 만나는 곳 힌트 한 줄, 한 묶음으로 카드 가운데
                var lockSprite = WorldArt.Lock();
                var size = lockSprite != null ? lockSprite.rect.size : new Vector2(9f, 11f);
                float lineHeight = FriendsLayout.LineHeight * 2f;
                var stack = CodexGrid.LockedStack(card.sizeDelta.y, size, lineHeight);
                var icon = UiKit.Picture(card, CodexGrid.LockIconName, new Vector2(0.5f, 1f), new Vector2(0f, -stack.LockTop), size, lockSprite);
                icon.raycastTarget = false;
                Line(card, CodexGrid.LockTextName, stack.LineTop, inner, lineHeight, 9, TextAnchor.UpperCenter, Dim, c.LockedLine);
                return;
            }
            Line(card, "Name", y, inner, FriendsLayout.NameHeight, 12, TextAnchor.MiddleLeft, UiKit.Paper, c.Name);
            Line(card, "Hearts", y, inner, FriendsLayout.NameHeight, 12, TextAnchor.MiddleRight, Heart, FriendCards.Hearts(c.Stage));
            y += FriendsLayout.NameHeight;
            Line(card, "Stage", y, inner, FriendsLayout.LineHeight, 9, TextAnchor.MiddleLeft, UiKit.Gold, c.StageText);
            y += FriendsLayout.LineHeight;
            DrawBar(card, y - FriendsLayout.LineHeight, inner, c.Affinity);
            Line(card, "Likes", y, inner, FriendsLayout.LineHeight, 9, TextAnchor.MiddleLeft, UiKit.Paper, c.LikesLine);
            RewardLine(card, "ThanksReward", y, inner, c.ThanksText, c.ThanksStatus);
            y += FriendsLayout.LineHeight;
            Line(card, "Birthday", y, inner, FriendsLayout.LineHeight, 9, TextAnchor.MiddleLeft, UiKit.Paper, c.BirthdayLine);
            RewardLine(card, "FurnitureReward", y, inner, c.FurnitureText, c.FurnitureStatus);
            y += FriendsLayout.LineHeight;
            Line(card, "News", y, inner, FriendsLayout.NewsHeight, 9, TextAnchor.UpperLeft, Dim, c.NewsLine);
        }

        // 보상 칸: 오른쪽 끝. 받을 수 있으면 금색, 받았거나 멀면 흐리게
        private static void RewardLine(RectTransform card, string name, float top, float width, string text, RewardStatus status) {
            if (string.IsNullOrEmpty(text)) {
                return;
            }
            Line(card, name, top, width, FriendsLayout.LineHeight, 9, TextAnchor.MiddleRight, status == RewardStatus.Ready ? UiKit.Gold : Dim, text);
        }

        // 호감 막대 (0~100): 이름 줄 아래 오른쪽, 단계가 시작하는 10 · 40 · 80 에 눈금
        private static void DrawBar(RectTransform card, float top, float inner, int affinity) {
            float x = inner / 2f - FriendsLayout.BarWidth / 2f;
            float y = -(top + (FriendsLayout.LineHeight - FriendsLayout.BarHeight) / 2f);
            var back = Rect(card, FriendsLayout.BarName, x, y, FriendsLayout.BarWidth, FriendsLayout.BarHeight, BarBack);
            float ratio = Mathf.Clamp01(affinity / (float)NeighborService.MaxAffinity);
            var fill = Rect(back, FriendsLayout.BarFillName, -FriendsLayout.BarWidth * (1f - ratio) / 2f, 0f, FriendsLayout.BarWidth * ratio, FriendsLayout.BarHeight, Heart);
            fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0.5f, 0.5f);
            foreach (int mark in NeighborService.StageMarks) {
                float mx = FriendsLayout.BarWidth * (mark / (float)NeighborService.MaxAffinity - 0.5f);
                var tick = Rect(back, "Tick " + mark, mx, 0f, 1f, FriendsLayout.BarHeight, BarTick);
                tick.anchorMin = tick.anchorMax = tick.pivot = new Vector2(0.5f, 0.5f);
            }
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h, Color color) {
            var area = UiKit.Area(parent, name, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(w, h));
            var img = area.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return area;
        }

        // 카드 위쪽에서 top 만큼 내려온 한 줄
        private static void Line(RectTransform card, string name, float top, float width, float height, int size, TextAnchor align, Color color, string text) {
            var label = UiKit.Label(card, name, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(width, height), size, align, color, text);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            UiKit.SetOutline(label, false);
            label.raycastTarget = false;
        }
    }
}
