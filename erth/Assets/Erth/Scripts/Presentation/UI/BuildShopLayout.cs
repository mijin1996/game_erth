using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 건설 상점의 자리. 창 안 왼쪽 위가 원점이고 아래로 +y (그림 `ui_shop_frame` 과 같은 도트 좌표, 기준 화면 640×360).
    /// 가로 화면은 두 쪽이 나란히, 세로 화면(폭이 높이보다 작을 때)은 두 쪽이 위아래로 쌓인다.
    /// </summary>
    public sealed class BuildShopLayout {
        public const int CardsPerPage = 4, RowCount = 3, CardPictureScale = 2;
        public static readonly Vector2 PictureBox = new Vector2(64f, 80f);   // 카드 안 그림 자리 (건물 그림 2배가 들어가는 크기)
        private const float CostItemWidth = 34f, CostItemHeight = 14f;
        private static readonly float[] TabWidths = { 38f, 38f, 64f, 48f };
        private const float TabGap = 4f, TabHeight = 20f;

        public bool IsPortrait { get; private set; }
        public Vector2 Window { get; private set; }
        public string FrameKey { get; private set; }
        public int PreviewScale { get; private set; }
        public Rect Ribbon, Close, TabLine, PrevPage, PageLabel, NextPage, Have, Preview, Name, Line2, Divider, Heading, Button;
        public Rect StageText;      // 'Lv' 글자 (또는 '놓은 것 2개')
        public Vector2 DotsOrigin;  // 단계 점 첫째 자리 (왼쪽 위)
        public const float DotSize = 9f, DotPitch = 13f;
        private Vector2 tabOrigin, cardOrigin, cardSize, rowOrigin, rowSize;
        private float cardPitchX, cardPitchY, rowPitch;

        public static readonly BuildShopLayout Landscape = new BuildShopLayout {
            IsPortrait = false, Window = new Vector2(640f, 360f), FrameKey = "ui_shop_frame", PreviewScale = 3,
            Ribbon = new Rect(230f, 2f, 180f, 28f), Close = new Rect(578f, 4f, 24f, 24f),
            tabOrigin = new Vector2(49f, 31f), TabLine = new Rect(50f, 52f, 262f, 1f),
            PrevPage = new Rect(254f, 32f, 18f, 18f), PageLabel = new Rect(272f, 32f, 22f, 18f), NextPage = new Rect(294f, 32f, 18f, 18f),
            cardOrigin = new Vector2(50f, 58f), cardSize = new Vector2(126f, 117f), cardPitchX = 134f, cardPitchY = 122f,
            Have = new Rect(50f, 302f, 260f, 25f),
            Preview = new Rect(340f, 30f, 239f, 166f), StageText = new Rect(350f, 35f, 20f, 16f), DotsOrigin = new Vector2(370f, 39f),
            Name = new Rect(345f, 199f, 64f, 16f), Line2 = new Rect(345f, 216f, 236f, 14f),
            Divider = new Rect(340f, 234f, 239f, 1f), Heading = new Rect(345f, 238f, 120f, 14f),
            rowOrigin = new Vector2(345f, 254f), rowSize = new Vector2(186f, 16f), rowPitch = 16f,
            Button = new Rect(380f, 308f, 161f, 26f)
        };

        public static readonly BuildShopLayout Portrait = new BuildShopLayout {
            IsPortrait = true, Window = new Vector2(344f, 590f), FrameKey = "ui_shop_frame_tall", PreviewScale = 2,
            Ribbon = new Rect(82f, 2f, 180f, 28f), Close = new Rect(314f, 4f, 24f, 24f),
            tabOrigin = new Vector2(12f, 31f), TabLine = new Rect(12f, 52f, 320f, 1f),
            PrevPage = new Rect(276f, 32f, 18f, 18f), PageLabel = new Rect(294f, 32f, 22f, 18f), NextPage = new Rect(316f, 32f, 18f, 18f),
            cardOrigin = new Vector2(12f, 58f), cardSize = new Vector2(156f, 117f), cardPitchX = 164f, cardPitchY = 122f,
            Have = new Rect(12f, 302f, 320f, 25f),
            Preview = new Rect(12f, 334f, 320f, 106f), StageText = new Rect(22f, 338f, 20f, 16f), DotsOrigin = new Vector2(42f, 342f),
            Name = new Rect(16f, 446f, 64f, 16f), Line2 = new Rect(16f, 463f, 316f, 14f),
            Divider = new Rect(12f, 480f, 320f, 1f), Heading = new Rect(16f, 484f, 120f, 14f),
            rowOrigin = new Vector2(16f, 500f), rowSize = new Vector2(240f, 16f), rowPitch = 16f,
            Button = new Rect(92f, 552f, 160f, 26f)
        };

        /// <summary>캔버스(화면) 크기에 맞는 자리 — 세로가 더 길면 쌓인 자리.</summary>
        public static BuildShopLayout For(Vector2 canvas) {
            return canvas.x < canvas.y ? Portrait : Landscape;
        }

        private const float PortraitFill = 0.97f;   // 세로 화면은 폭을 거의 꽉 채워 키운다 (손가락으로 누르기 좋게)

        /// <summary>창을 캔버스에 넣는 배율. 가로는 1 (작은 화면에서만 줄인다), 세로는 캔버스 폭 · 높이에 맞춰 키운다 — 어느 쪽도 잘리지 않는다.</summary>
        public float FitScale(Vector2 canvas) {
            float fit = Mathf.Min(canvas.x / Window.x, canvas.y / Window.y);
            return IsPortrait ? fit * PortraitFill : Mathf.Min(1f, fit);
        }

        public Rect Tab(int index) {
            float x = tabOrigin.x;
            for (int i = 0; i < index; i++) {
                x += TabWidths[i] + TabGap;
            }
            return new Rect(x, tabOrigin.y, TabWidths[index], TabHeight);
        }

        public Rect Card(int slot) {
            return new Rect(cardOrigin.x + slot % BuildShopState.Columns * cardPitchX, cardOrigin.y + slot / BuildShopState.Columns * cardPitchY, cardSize.x, cardSize.y);
        }

        /// <summary>카드 안 건물 그림 자리 (위 가운데).</summary>
        public Rect CardPicture(int slot) {
            var c = Card(slot);
            return new Rect(c.x + (c.width - PictureBox.x) * 0.5f, c.y + 4f, PictureBox.x, PictureBox.y);
        }

        public Rect CardName(int slot) {
            var c = Card(slot);
            return new Rect(c.x, c.y + 86f, c.width, 14f);
        }

        /// <summary>카드 아래 재료 한 칸 (아이콘 + 숫자) — count 개가 가운데에 모인다.</summary>
        public Rect CardCost(int slot, int index, int count) {
            var c = Card(slot);
            return new Rect(c.center.x - count * CostItemWidth * 0.5f + index * CostItemWidth, c.y + 101f, CostItemWidth, CostItemHeight);
        }

        /// <summary>'가진 재료' 글자.</summary>
        public Rect HaveLabel => new Rect(Have.x + 6f, Have.y, 64f, Have.height);

        /// <summary>'가진 재료' 줄의 재료 한 칸 (아이콘 + 숫자).</summary>
        public Rect HaveItem(int index) {
            float pitch = (Have.width - 70f) / 3f;
            return new Rect(Have.x + 70f + index * pitch, Have.y, pitch - 2f, Have.height);
        }

        public Rect PreviewPicture {
            get {
                float top = IsPortrait ? 6f : 20f;
                return new Rect(Preview.x + 20f, Preview.y + top, Preview.width - 40f, Preview.height - top - 4f);
            }
        }

        public Rect Row(int index) {
            return new Rect(rowOrigin.x, rowOrigin.y + index * rowPitch, rowSize.x, rowSize.y);
        }

        public Rect DotRect(int index) {
            return new Rect(DotsOrigin.x + index * DotPitch, DotsOrigin.y, DotSize, DotSize);
        }

        /// <summary>창 왼쪽 위 원점 사각형을 가운데 원점 UI 위치(가운데 x, 가운데 y)로.</summary>
        public Vector2 ToCenter(Rect r) {
            return new Vector2(r.center.x - Window.x * 0.5f, Window.y * 0.5f - r.center.y);
        }
    }
}
