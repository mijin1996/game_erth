using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>이웃 창: 주민 카드 격자 (이름 · 호감 하트 · 단계 · 좋아하는 것 · 생일 · 소식). 열 때마다 다시 그린다.</summary>
    public static class FriendsScreen {
        public const string CardsName = "Cards";
        private static readonly Color MetBack = new Color(0.17f, 0.19f, 0.31f, 1f);
        private static readonly Color LockedBack = new Color(0.1f, 0.11f, 0.19f, 1f);
        private static readonly Color Dim = new Color(0.58f, 0.69f, 0.76f, 1f);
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
            Line(card, "Likes", y, inner, FriendsLayout.LineHeight, 9, TextAnchor.MiddleLeft, UiKit.Paper, c.LikesLine);
            y += FriendsLayout.LineHeight;
            Line(card, "Birthday", y, inner, FriendsLayout.LineHeight, 9, TextAnchor.MiddleLeft, UiKit.Paper, c.BirthdayLine);
            y += FriendsLayout.LineHeight;
            Line(card, "News", y, inner, FriendsLayout.NewsHeight, 9, TextAnchor.UpperLeft, Dim, c.NewsLine);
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
