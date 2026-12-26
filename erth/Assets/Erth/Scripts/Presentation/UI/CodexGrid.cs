using System.Collections.Generic;
using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>도감 카드 격자를 그린다. 도트 스타일: 외곽선 없는 평면 색, 못 찾은 칸은 어두운 실루엣.</summary>
    public static class CodexGrid {
        private const float Gap = 4f;
        public const float GapSize = Gap;
        public const float Pad = 4f;   // 구역 칸 안쪽 여백
        private const float IconSize = 24f;
        private const float SmallIconSize = 14f;
        private const float IconTop = 3f;
        private const int TitleSize = 11;
        private const int LineSize = 9;
        private static readonly Color FoundBack = new Color(0.17f, 0.19f, 0.31f, 1f);
        private static readonly Color UnknownBack = new Color(0.1f, 0.11f, 0.19f, 1f);
        private static readonly Color Silhouette = new Color(0.04f, 0.04f, 0.08f, 1f);
        private static readonly Color UnknownText = new Color(0.58f, 0.69f, 0.76f, 1f);
        private static readonly Color LockedText = new Color(0.45f, 0.54f, 0.62f, 1f);   // 조건 글자는 더 흐리게

        public const float LockedGap = 4f;      // 자물쇠와 글 사이
        public const float LockedMinLine = 11f;  // 글 한 줄의 최소 높이
        public const string LockIconName = "Lock Icon";
        public const string LockTextName = "Lock Text";

        /// <summary>잠긴 칸 안의 자물쇠 + 조건 글 묶음 자리 — 묶음이 칸 수직 가운데. 위에서 내려온 거리. 자물쇠는 어떤 칸에서도 원래 크기 그대로.</summary>
        public readonly struct LockStack {
            public readonly float LockTop, LineTop;

            public LockStack(float lockTop, float lineTop) {
                LockTop = lockTop;
                LineTop = lineTop;
            }
        }

        public static LockStack LockedStack(float cardHeight, Vector2 lockSize, float lineHeight) {
            float line = Mathf.Max(lineHeight, LockedMinLine);
            float group = lockSize.y + LockedGap + line;
            float top = (cardHeight - group) * 0.5f;
            return new LockStack(top, top + lockSize.y + LockedGap);
        }

        /// <summary>격자가 구역 칸(루트 기준 사각형, 위 가운데 원점)을 빈틈없이 채우게 폭 · 줄 높이 · 위에서 내려올 거리를 정한다.</summary>
        public readonly struct Fit {
            public readonly float Width, CardHeight, Top;
            public readonly int Rows;

            public Fit(float width, float cardHeight, float top, int rows) {
                Width = width;
                CardHeight = cardHeight;
                Top = top;
                Rows = rows;
            }
        }

        public static Fit FitTo(Rect box, int count, int columns) {
            int rows = Mathf.Max(1, (count + columns - 1) / columns);
            float height = (box.height - 2f * Pad - (rows - 1) * Gap) / rows;
            return new Fit(box.width - 2f * Pad, height, -box.yMax + Pad, rows);
        }

        /// <summary>격자 한 덩어리를 만들어 돌려준다(높이는 sizeDelta.y). top 은 부모 위 가운데에서 내려온 거리.</summary>
        public static RectTransform Build(Transform parent, string name, float top, float width, int columns, float cardHeight, IList<CodexCard> cards) {
            int rows = Mathf.Max(1, (cards.Count + columns - 1) / columns);
            float cellW = (width - Gap * (columns - 1)) / columns;
            float height = rows * cardHeight + (rows - 1) * Gap;
            var holder = UiKit.Area(parent, name, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(width, height));
            for (int i = 0; i < cards.Count; i++) {
                float x = -width / 2f + (i % columns) * (cellW + Gap) + cellW / 2f;
                float y = -(i / columns) * (cardHeight + Gap);
                var anchor = new Vector2(0.5f, 1f);
                var card = UiKit.Area(holder, "Card " + (i + 1), anchor, new Vector2(x, y), new Vector2(cellW, cardHeight));
                Fill(card, cards[i], cellW, cardHeight);
            }
            return holder;
        }

        // 잠긴 칸: 작은 자물쇠 + 바로 아래 조건 글, 둘을 한 묶음으로 칸 수직 가운데에 둔다 (글이 두 줄이어도 묶음 전체가 가운데)
        private static void FillLocked(RectTransform card, CodexCard c, float w, float h) {
            var top = new Vector2(0.5f, 1f);
            var lockSprite = WorldArt.Lock();
            var line = UiKit.Label(card, LockTextName, top, Vector2.zero, new Vector2(w - 4f, LockedMinLine), LineSize, TextAnchor.UpperCenter, LockedText, c.Line);
            UiKit.SetOutline(line, false);
            float lineHeight = Mathf.Ceil(line.preferredHeight);
            var stack = LockedStack(h, lockSprite.rect.size, lineHeight);
            line.rectTransform.sizeDelta = new Vector2(w - 4f, Mathf.Max(lineHeight, LockedMinLine));
            line.rectTransform.anchoredPosition = new Vector2(0f, -stack.LineTop);
            var padlock = UiKit.Picture(card, LockIconName, top, new Vector2(0f, -stack.LockTop), lockSprite.rect.size, lockSprite);
            padlock.raycastTarget = false;
        }

        public static void Fill(RectTransform card, CodexCard c, float w, float h) {
            var back = card.gameObject.AddComponent<Image>();
            back.color = c.IsFound ? FoundBack : UnknownBack;
            back.raycastTarget = false;
            var top = new Vector2(0.5f, 1f);
            if (c.HasIcon && c.IsLocked) {
                FillLocked(card, c, w, h);
                return;
            }
            float y = -IconTop;
            if (c.HasIcon) {
                float icon = c.Item != null ? IconSize : SmallIconSize;
                if (c.Item != null) {
                    var pic = UiKit.Picture(card, "Icon", top, new Vector2(0f, y), new Vector2(icon, icon), WorldArt.Item(c.Item.Value));
                    pic.color = c.IsFound ? Color.white : Silhouette;
                } else {
                    var box = UiKit.Area(card, "Icon", top, new Vector2(0f, y), new Vector2(icon, icon)).gameObject.AddComponent<Image>();
                    box.color = c.IsFound ? (Color)Pal.Hex(c.AccentHex) : Silhouette;
                    box.raycastTarget = false;
                }
                y -= icon + 2f;
            }
            var title = UiKit.Label(card, "Title", top, new Vector2(0f, y), new Vector2(w - 2f, 13f), TitleSize, TextAnchor.UpperCenter,
                c.IsFound ? UiKit.Gold : UnknownText, c.Title);
            UiKit.SetOutline(title, false);
            var line = UiKit.Label(card, "Line", top, new Vector2(0f, y - 13f), new Vector2(w - 4f, h + y - 13f), LineSize, TextAnchor.UpperCenter,
                c.IsFound ? UiKit.Paper : c.IsLocked ? LockedText : UnknownText, c.Line);
            UiKit.SetOutline(line, false);
        }
    }
}
