using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 건설 상점 창 — 나무 틀 · 크림 종이 두 쪽에 분류 탭 · 카드 격자 · 고른 건물의 자세한 내용 · 짓기 버튼.
    /// 씬에 놓인 "Build Shop" 이 있으면 조각을 이름으로 찾아 그대로 쓰고, 없는 조각만 만든다 (가로 화면의 자리는 덮어쓰지 않는다).
    /// 세로 화면에서만 실행 때 쌓인 자리로 옮기고, 가로로 돌아오면 다시 제자리. 내용은 BuildShopContent, 자리는 BuildShopLayout.
    /// </summary>
    public sealed class BuildShopView {
        public const string RootName = "Build Shop";
        private const string WindowName = "Window";
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Ink = Pal.Hex("#4a2a12");
        private static readonly Color Shade = Pal.Hex("#8a6a44");
        private static readonly Color Good = Pal.Hex("#3a9a46");
        private static readonly Color Bad = Pal.Hex("#d8444f");
        private static readonly Color Faded = new Color(1f, 1f, 1f, 0.7f);
        private const int CostSlots = 3;

        public RectTransform Root { get; private set; }
        public RectTransform Window { get; private set; }
        public Button[] Tabs { get; private set; }
        public Button[] Cards { get; private set; }
        public Button Prev { get; private set; }
        public Button Next { get; private set; }
        public Button Close { get; private set; }
        public Button Action { get; private set; }
        public Text Title, PageText, HaveLabel, Name, Line1, Line2, Heading, Stage;
        public Text[] HaveAmounts { get; private set; }
        public Text[] RowAmounts { get; private set; }
        public Image[] Dots { get; private set; }
        private Image frame, preview, previewPicture, have;
        private BuildShopLayout placedFor;

        public bool IsShown => Root != null && Root.gameObject.activeSelf;
        public BuildShopLayout Layout { get; private set; } = BuildShopLayout.Landscape;

        public static BuildShopView Build(Transform canvasT) {
            var view = new BuildShopView();
            var found = canvasT.Find(RootName) as RectTransform;
            view.Root = found != null ? found : CreateRoot(canvasT);
            view.Window = (RectTransform)view.Root.Find(WindowName);
            view.Bind();
            view.Root.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform CreateRoot(Transform canvasT) {
            var root = UiKit.Stretch(canvasT, RootName);
            var dim = UiKit.Fill(root, "Dim", new Color(0.04f, 0.03f, 0.02f, 0.7f));
            dim.raycastTarget = true;   // 뒤의 게임 화면을 누르지 못하게
            var window = UiKit.Area(root, WindowName, Center, Vector2.zero, BuildShopLayout.Landscape.Window);
            window.pivot = Center;
            return root;
        }

        // 이름으로 조각을 찾고, 없으면 만든다 — 씬에 놓인 창과 새로 만든 창이 같은 길
        private void Bind() {
            var L = BuildShopLayout.Landscape;
            frame = Pic(Window, "Frame", new Rect(0f, 0f, L.Window.x, L.Window.y), SpriteStore.Find(L.FrameKey), false);
            frame.transform.SetAsFirstSibling();
            Pic(Window, "Tab Line", L.TabLine, null, false, Pal.Hex("#c9ae7a"));
            Tabs = new Button[BuildShopTabs.Count];
            for (int i = 0; i < Tabs.Length; i++) {
                Tabs[i] = Btn(Window, "Tab " + i, L.Tab(i), SpriteStore.Find("ui_book_chip"), true);
                Label(Tabs[i].transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, BuildShopTabs.Names[i]);
            }
            Prev = Btn(Window, "Prev", L.PrevPage, null, false);
            Label(Prev.transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, "◀");
            Next = Btn(Window, "Next", L.NextPage, null, false);
            Label(Next.transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, "▶");
            PageText = Label(Window, "Page", L.PageLabel, UiType.Body, TextAnchor.MiddleCenter, Shade, "1/1");
            Cards = new Button[BuildShopLayout.CardsPerPage];
            for (int i = 0; i < Cards.Length; i++) {
                Cards[i] = BindCard(i, L);
            }
            have = Pic(Window, "Have", L.Have, SpriteStore.Find("ui_book_box"), true);
            HaveLabel = Label(Window, "Have Label", L.HaveLabel, UiType.Body, TextAnchor.MiddleLeft, Shade, "가진 재료");
            HaveAmounts = new Text[BuildShopContent.Resources.Length];
            for (int i = 0; i < HaveAmounts.Length; i++) {
                var item = Area(Window, "Have " + i, L.HaveItem(i));
                ResourceIcon(item, BuildShopContent.Resources[i], new Rect(0f, (L.Have.height - 14f) * 0.5f, 14f, 14f));
                HaveAmounts[i] = Label(item, "Amount", new Rect(16f, 0f, L.HaveItem(i).width - 16f, L.Have.height), UiType.Name, TextAnchor.MiddleLeft, Ink, "0");
            }
            preview = Pic(Window, "Preview", L.Preview, SpriteStore.Find("ui_book_box"), true);
            previewPicture = Pic(Window, "Preview Picture", L.PreviewPicture, null, false);
            Stage = Label(Window, "Stage", L.StageText, UiType.Body, TextAnchor.MiddleLeft, Shade, "Lv");
            Stage.horizontalOverflow = HorizontalWrapMode.Overflow;
            Dots = new Image[3];
            for (int i = 0; i < Dots.Length; i++) {
                Dots[i] = Pic(Window, "Dot " + i, L.DotRect(i), SpriteStore.Find("ui_shop_dot_off"), false);
            }
            Name = Label(Window, "Detail Name", L.Name, UiType.Name, TextAnchor.MiddleLeft, Ink, "");
            Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Line1 = Label(Window, "Line 1", new Rect(L.Name.xMax, L.Name.y, 170f, L.Name.height), UiType.Body, TextAnchor.MiddleLeft, Ink, "");
            Line1.horizontalOverflow = HorizontalWrapMode.Overflow;
            Line2 = Label(Window, "Line 2", L.Line2, UiType.Body, TextAnchor.MiddleLeft, Shade, "");
            Line2.horizontalOverflow = HorizontalWrapMode.Overflow;
            Pic(Window, "Divider", L.Divider, null, false, Pal.Hex("#4a2a12"));
            Heading = Label(Window, "Heading", L.Heading, UiType.Body, TextAnchor.MiddleLeft, Ink, "필요한 재료");
            Heading.fontStyle = FontStyle.Bold;
            RowAmounts = new Text[BuildShopLayout.RowCount];
            for (int i = 0; i < RowAmounts.Length; i++) {
                RowAmounts[i] = BindRow(i, L);
            }
            Action = Btn(Window, "Action", L.Button, SpriteStore.Find("ui_shop_button_on"), true);
            Label(Action.transform, "Label", Rect.zero, UiType.Name, TextAnchor.MiddleCenter, Ink, BuildShopInfo.BuildText);
            Close = Btn(Window, "Close", L.Close, SpriteStore.Find("ui_shop_close"), false);
            Title = Label(Window, "Title", L.Ribbon, UiType.Title, TextAnchor.MiddleCenter, Color.white, "건설 상점");
            var ribbon = Pic(Window, "Ribbon", L.Ribbon, SpriteStore.Find("ui_shop_ribbon"), false);
            ribbon.transform.SetSiblingIndex(Title.transform.GetSiblingIndex());   // 글자는 리본 위에
            foreach (var b in AllButtons()) {
                b.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향 키는 카드 · 탭 옮기기에 쓴다
            }
            Close.transform.SetAsLastSibling();
        }

        public System.Collections.Generic.List<Button> AllButtons() {
            var list = new System.Collections.Generic.List<Button>(Tabs);
            list.AddRange(Cards);
            list.AddRange(new[] { Prev, Next, Close, Action });
            return list;
        }

        private Button BindCard(int slot, BuildShopLayout L) {
            var rect = L.Card(slot);
            var card = Btn(Window, "Card " + slot, rect, SpriteStore.Find("ui_shop_card"), true);
            var local = new Rect(0f, 0f, rect.width, rect.height);
            var pic = Pic(card.transform, "Picture", new Rect((rect.width - BuildShopLayout.PictureBox.x) * 0.5f, 4f, BuildShopLayout.PictureBox.x, BuildShopLayout.PictureBox.y), null, false);
            pic.preserveAspect = true;
            Label(card.transform, "Name", new Rect(0f, 86f, rect.width, 14f), UiType.Name, TextAnchor.MiddleCenter, Ink, "").fontStyle = FontStyle.Bold;
            for (int i = 0; i < CostSlots; i++) {
                var item = Area(card.transform, "Cost " + i, new Rect(0f, 101f, 34f, 14f));
                Pic(item, "Icon", new Rect(0f, 1f, 12f, 12f), null, false);
                Label(item, "Amount", new Rect(13f, 0f, 21f, 14f), UiType.Name, TextAnchor.MiddleLeft, Ink, "");
            }
            Label(card.transform, "Max", new Rect(0f, 101f, rect.width, 14f), UiType.Body, TextAnchor.MiddleCenter, Shade, "최대 단계");
            return card;
        }

        private Text BindRow(int index, BuildShopLayout L) {
            var rect = L.Row(index);
            var row = Area(Window, "Row " + index, rect);
            ResourceIcon(row, "wood", new Rect(0f, 1f, 14f, 14f));
            Label(row, "Name", new Rect(18f, 0f, 60f, rect.height), UiType.Body, TextAnchor.MiddleLeft, Ink, "");
            var amount = Label(row, "Amount", new Rect(rect.width - 112f, 0f, 84f, rect.height), UiType.Name, TextAnchor.MiddleRight, Good, "");
            Pic(row, "Mark", new Rect(rect.width - 18f, 3f, 11f, 10f), SpriteStore.Find("ui_shop_mark_ok"), false);
            return amount;
        }

        // ---------- 조각 만들기 / 찾기 (창 왼쪽 위 원점 사각형을 가운데 기준 자리로)
        private static void Place(RectTransform r, Rect rect, RectTransform parent) {
            r.anchorMin = r.anchorMax = Center;
            r.pivot = Center;
            r.sizeDelta = rect.size;
            r.anchoredPosition = new Vector2(rect.center.x - parent.rect.width * 0.5f, parent.rect.height * 0.5f - rect.center.y);
        }

        private static void PlaceIn(RectTransform r, Rect rect, Vector2 parentSize) {
            r.anchorMin = r.anchorMax = Center;
            r.pivot = Center;
            r.sizeDelta = rect.size;
            r.anchoredPosition = new Vector2(rect.center.x - parentSize.x * 0.5f, parentSize.y * 0.5f - rect.center.y);
        }

        private static RectTransform Parent(Transform t) => (RectTransform)t;

        private static RectTransform Area(Transform parent, string name, Rect rect) {
            var found = parent.Find(name);
            if (found != null) {
                return (RectTransform)found;
            }
            var r = UiKit.Area(parent, name, Center, Vector2.zero, rect.size);
            Place(r, rect, Parent(parent));
            return r;
        }

        private static Image Pic(Transform parent, string name, Rect rect, Sprite sprite, bool sliced, Color? fill = null) {
            var found = parent.Find(name);
            if (found != null) {
                return found.GetComponent<Image>();
            }
            var r = UiKit.Area(parent, name, Center, Vector2.zero, rect.size);
            Place(r, rect, Parent(parent));
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = fill ?? (sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f));
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
            return img;
        }

        private static Button Btn(Transform parent, string name, Rect rect, Sprite sprite, bool sliced) {
            var img = Pic(parent, name, rect, sprite, sliced);
            img.raycastTarget = true;
            var button = img.GetComponent<Button>();
            if (button == null) {
                button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.transition = Selectable.Transition.None;
            }
            return button;
        }

        private static Text Label(Transform parent, string name, Rect rect, int size, TextAnchor align, Color color, string text) {
            var found = parent.Find(name);
            if (found != null) {
                return found.GetComponent<Text>();
            }
            var t = UiKit.Label(parent, name, Center, Vector2.zero, Vector2.zero, size, align, color, text);
            UiKit.SetOutline(t, false);   // 크림 종이 위 글자는 윤곽 없이
            t.raycastTarget = false;
            var r = t.rectTransform;
            if (rect == Rect.zero) {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            } else {
                Place(r, rect, Parent(parent));
            }
            return t;
        }

        private static Image ResourceIcon(Transform parent, string res, Rect rect) {
            var icon = Pic(parent, "Icon", rect, WorldArt.Pickup(res), false);
            icon.preserveAspect = true;
            return icon;
        }

        // ---------- 보이기
        public void Show(BuildShopContent c, Vector2 canvasSize) {
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            ApplyLayout(BuildShopLayout.For(canvasSize), canvasSize);
            ShowTabs(c);
            ShowCards(c);
            ShowHave(c);
            ShowDetail(c);
            PageText.text = $"{c.Page + 1}/{c.PageCount}";
            bool paged = c.PageCount > 1;
            foreach (var part in new Component[] { Prev, Next, PageText }) {
                part.gameObject.SetActive(paged);
            }
            Prev.interactable = c.Page > 0;
            Next.interactable = c.Page < c.PageCount - 1;
        }

        public void Hide() {
            Root.gameObject.SetActive(false);
        }

        // 가로는 씬에 놓인 자리 그대로. 세로(또는 세로에서 돌아온 가로)만 실행 때 자리를 다시 잡는다
        private void ApplyLayout(BuildShopLayout layout, Vector2 canvasSize) {
            Layout = layout;
            float scale = layout.FitScale(canvasSize);
            Window.localScale = new Vector3(scale, scale, 1f);
            bool isBaked = placedFor == null && !layout.IsPortrait;
            if (isBaked || placedFor == layout) {
                placedFor = isBaked ? null : layout;
                return;
            }
            placedFor = layout;
            Window.sizeDelta = layout.Window;
            frame.sprite = SpriteStore.Find(layout.FrameKey);
            PlaceAll(layout);
        }

        private void PlaceAll(BuildShopLayout L) {
            var size = L.Window;
            PlaceIn(frame.rectTransform, new Rect(0f, 0f, size.x, size.y), size);
            PlaceIn((RectTransform)Window.Find("Tab Line"), L.TabLine, size);
            for (int i = 0; i < Tabs.Length; i++) {
                PlaceIn((RectTransform)Tabs[i].transform, L.Tab(i), size);
            }
            PlaceIn((RectTransform)Prev.transform, L.PrevPage, size);
            PlaceIn((RectTransform)Next.transform, L.NextPage, size);
            PlaceIn(PageText.rectTransform, L.PageLabel, size);
            for (int i = 0; i < Cards.Length; i++) {
                PlaceCard(i, L);
            }
            PlaceIn(have.rectTransform, L.Have, size);
            PlaceIn(HaveLabel.rectTransform, L.HaveLabel, size);
            for (int i = 0; i < HaveAmounts.Length; i++) {
                var item = (RectTransform)Window.Find("Have " + i);
                PlaceIn(item, L.HaveItem(i), size);
                PlaceIn((RectTransform)item.Find("Icon"), new Rect(0f, (L.Have.height - 14f) * 0.5f, 14f, 14f), item.sizeDelta);
                PlaceIn(HaveAmounts[i].rectTransform, new Rect(16f, 0f, L.HaveItem(i).width - 16f, L.Have.height), item.sizeDelta);
            }
            PlaceIn(preview.rectTransform, L.Preview, size);
            PlaceIn(previewPicture.rectTransform, L.PreviewPicture, size);
            PlaceIn(Stage.rectTransform, L.StageText, size);
            for (int i = 0; i < Dots.Length; i++) {
                PlaceIn(Dots[i].rectTransform, L.DotRect(i), size);
            }
            PlaceIn(Name.rectTransform, L.Name, size);
            PlaceIn(Line1.rectTransform, new Rect(L.Name.xMax, L.Name.y, 170f, L.Name.height), size);
            PlaceIn(Line2.rectTransform, L.Line2, size);
            PlaceIn((RectTransform)Window.Find("Divider"), L.Divider, size);
            PlaceIn(Heading.rectTransform, L.Heading, size);
            for (int i = 0; i < RowAmounts.Length; i++) {
                PlaceIn((RectTransform)Window.Find("Row " + i), L.Row(i), size);
            }
            PlaceIn((RectTransform)Action.transform, L.Button, size);
            PlaceIn((RectTransform)Close.transform, L.Close, size);
            PlaceIn((RectTransform)Window.Find("Ribbon"), L.Ribbon, size);
            PlaceIn(Title.rectTransform, L.Ribbon, size);
        }

        private void PlaceCard(int slot, BuildShopLayout L) {
            var rect = L.Card(slot);
            var card = (RectTransform)Cards[slot].transform;
            PlaceIn(card, rect, L.Window);
            PlaceIn((RectTransform)card.Find("Picture"), new Rect((rect.width - BuildShopLayout.PictureBox.x) * 0.5f, 4f, BuildShopLayout.PictureBox.x, BuildShopLayout.PictureBox.y), rect.size);
            PlaceIn((RectTransform)card.Find("Name"), new Rect(0f, 86f, rect.width, 14f), rect.size);
            PlaceIn((RectTransform)card.Find("Max"), new Rect(0f, 101f, rect.width, 14f), rect.size);
        }

        private void ShowTabs(BuildShopContent c) {
            var plain = SpriteStore.Find("ui_book_chip");
            var chosen = SpriteStore.Find("ui_book_chip_sel");
            for (int i = 0; i < Tabs.Length; i++) {
                Tabs[i].image.sprite = i == (int)c.Tab ? chosen : plain;
            }
        }

        private void ShowCards(BuildShopContent c) {
            for (int slot = 0; slot < Cards.Length; slot++) {
                var card = c.CardAt(slot);
                Cards[slot].gameObject.SetActive(card != null);
                if (card != null) {
                    FillCard(Cards[slot], slot, card, c.Page * BuildShopState.PerPage + slot == c.Selected);
                }
            }
        }

        private void FillCard(Button button, int slot, ShopCard card, bool isChosen) {
            var rect = Layout.Card(slot);
            button.image.sprite = SpriteStore.Find(isChosen ? "ui_shop_card_sel" : "ui_shop_card");
            var t = button.transform;
            var picture = t.Find("Picture").GetComponent<Image>();
            var sprite = WorldArt.Building(card.Id, 1);
            picture.sprite = sprite;
            picture.rectTransform.sizeDelta = SizeOf(sprite, BuildShopLayout.CardPictureScale);
            picture.rectTransform.pivot = new Vector2(0.5f, 0f);
            picture.rectTransform.anchoredPosition = new Vector2(0f, -rect.height * 0.5f + rect.height - 4f - BuildShopLayout.PictureBox.y);   // 그림 상자 바닥에 붙인다
            picture.color = card.IsShort ? Faded : Color.white;
            t.Find("Name").GetComponent<Text>().text = card.Name;
            t.Find("Max").gameObject.SetActive(card.IsMax);
            for (int i = 0; i < CostSlots; i++) {
                var item = (RectTransform)t.Find("Cost " + i);
                bool used = i < card.Costs.Length && !card.IsMax;
                item.gameObject.SetActive(used);
                if (used) {
                    var cost = card.Costs[i];
                    var cell = Layout.CardCost(slot, i, card.Costs.Length);
                    PlaceIn(item, new Rect(cell.x - rect.x, cell.y - rect.y, cell.width, cell.height), rect.size);
                    var icon = item.Find("Icon").GetComponent<Image>();
                    icon.sprite = WorldArt.Pickup(cost.Res);
                    icon.color = Color.white;
                    var amount = item.Find("Amount").GetComponent<Text>();
                    amount.text = cost.Need.ToString();
                    amount.color = cost.IsEnough ? Good : Bad;
                }
            }
        }

        private static Vector2 SizeOf(Sprite sprite, int scale) {
            return sprite != null ? sprite.rect.size * scale : Vector2.zero;
        }

        private void ShowHave(BuildShopContent c) {
            for (int i = 0; i < HaveAmounts.Length; i++) {
                HaveAmounts[i].text = c.Have[i].ToString();
            }
        }

        private void ShowDetail(BuildShopContent c) {
            var d = c.Detail;
            var card = c.SelectedCard;
            bool has = card != null;
            var sprite = has ? WorldArt.Building(card.Id, 1) : null;
            previewPicture.sprite = sprite;
            previewPicture.enabled = sprite != null;
            previewPicture.color = Color.white;
            previewPicture.preserveAspect = true;
            var box = Layout.PreviewPicture;
            previewPicture.rectTransform.sizeDelta = SizeOf(sprite, Layout.PreviewScale);
            previewPicture.rectTransform.pivot = new Vector2(0.5f, 0f);
            previewPicture.rectTransform.anchoredPosition = new Vector2(Layout.ToCenter(box).x, Layout.Window.y * 0.5f - box.yMax);   // 상자 바닥에 붙인다
            Name.text = d.Name;
            Line1.text = d.Line1;
            float line1Left = Layout.Name.x + Name.preferredWidth + 8f;   // 이름 바로 뒤에서 시작
            Line1.rectTransform.anchoredPosition = new Vector2(line1Left + Line1.rectTransform.sizeDelta.x * 0.5f - Layout.Window.x * 0.5f, Line1.rectTransform.anchoredPosition.y);
            Line2.text = d.Line2;
            ShowStage(d);
            ShowRows(d);
            ShowAction(d);
        }

        private void ShowStage(ShopDetail d) {
            bool hasDots = d.DotsTotal > 0;
            Stage.text = hasDots ? "Lv" : d.Stage;
            Stage.rectTransform.sizeDelta = new Vector2(hasDots ? 20f : 140f, Stage.rectTransform.sizeDelta.y);
            var on = SpriteStore.Find("ui_shop_dot_on");
            var off = SpriteStore.Find("ui_shop_dot_off");
            for (int i = 0; i < Dots.Length; i++) {
                Dots[i].gameObject.SetActive(i < d.DotsTotal);
                Dots[i].sprite = i < d.DotsFilled ? on : off;
            }
        }

        private void ShowRows(ShopDetail d) {
            for (int i = 0; i < RowAmounts.Length; i++) {
                var row = RowAmounts[i].transform.parent;
                bool used = i < d.Rows.Length;
                row.gameObject.SetActive(used);
                if (!used) {
                    continue;
                }
                var cost = d.Rows[i];
                var color = cost.IsEnough ? Good : Bad;
                row.Find("Icon").GetComponent<Image>().sprite = WorldArt.Pickup(cost.Res);
                row.Find("Name").GetComponent<Text>().text = cost.Name;
                RowAmounts[i].text = $"{cost.Have} / {cost.Need}";
                RowAmounts[i].color = color;
                row.Find("Mark").GetComponent<Image>().sprite = SpriteStore.Find(cost.IsEnough ? "ui_shop_mark_ok" : "ui_shop_mark_no");
            }
            Heading.gameObject.SetActive(d.Rows.Length > 0);
        }

        private void ShowAction(ShopDetail d) {
            Action.interactable = d.CanBuild;
            Action.image.sprite = SpriteStore.Find(d.CanBuild ? "ui_shop_button_on" : "ui_shop_button_off");
            var label = Action.GetComponentInChildren<Text>();
            label.text = d.ButtonText;
            label.color = d.CanBuild ? Ink : Pal.Hex("#7a6a52");
        }
    }
}
