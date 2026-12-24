using Erth.Input;
using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Fx;
using Erth.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 상점 건물 앞에서 여는 옷장: 외모 9부위를 골드로 사서 갈아입는다 (규칙은 WardrobeService).
    /// 화면 조각은 씬에 놓여 있고(erth → 씬에 빠진 조각 채우기) 여기서는 연결 · 갱신만 한다. 없으면 실행 때 만든다.
    /// </summary>
    public sealed class WardrobeScreen : MonoBehaviour {
        public const int ItemSlots = 12;
        private const float ShopClickRadius = 1.6f;   // 클릭으로 열 때 건물 가운데에서 (칸)
        private const float OpenRadius = 2.2f;   // 상점 앞에서 이 안이면 연다 (칸 단위)
        private static readonly LookPart[] PartOrder = {
            LookPart.Skin, LookPart.Hair, LookPart.HairColor, LookPart.Eyes, LookPart.Top, LookPart.TopColor,
            LookPart.Bottom, LookPart.Hat, LookPart.Accessory
        };
        private static readonly string[] PartNames = { "피부", "머리", "머리색", "눈", "상의", "상의색", "하의", "모자", "소품" };

        [Header("옷장 조각 (하이어라키에서 고치기)")]
        public GameObject root;
        public Image preview;
        public Text goldText;
        public Text noteText;
        public Text hintText;
        public Button closeButton;
        public Button sellButton;
        public Button[] partButtons;
        public Button[] itemButtons;

        private LookPart part = LookPart.Skin;
        private bool isTailor;   // 루루의 재봉: 색만, 반값, 상점 레벨 없이
        private readonly Dictionary<string, Sprite> thumbnails = new Dictionary<string, Sprite>();
        private bool bound;

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>닫힌 프레임. 같은 키가 바로 일시정지 · 말 걸기로 이어지지 않게 한다.</summary>
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            Build();
            UiKit.SnapHome(root);
        }

        public void Build() {
            if (root == null) {
                var canvas = UiKit.MakeCanvas(transform, "WardrobeCanvas", 60);
                CreateLayout(canvas.transform);
            }
            if (bound) {
                return;
            }
            bound = true;
            EnsureShopStyle();
            UiKit.DockClose(closeButton);
            closeButton.onClick.AddListener(Close);
            if (sellButton == null) {
                sellButton = MakeSellButton(closeButton.transform.parent);   // 예전에 놓은 옷장에는 버튼만 더한다
                Center((RectTransform)sellButton.transform);
            }
            sellButton.onClick.AddListener(() => {
                Close();
                Game.I.LifeScreen.OpenShop();
            });
            for (int i = 0; i < partButtons.Length && i < PartOrder.Length; i++) {
                var p = PartOrder[i];
                partButtons[i].onClick.AddListener(() => {
                    part = p;
                    Refresh();
                });
            }
            for (int i = 0; i < itemButtons.Length; i++) {
                int index = i;
                itemButtons[i].onClick.AddListener(() => Choose(index));
            }
            root.SetActive(false);
            if (hintText != null) {
                hintText.gameObject.SetActive(false);
            }
        }

        /// <summary>옷장 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양).</summary>
        public void CreateLayout(Transform canvas) {
            var screen = UiKit.Fill(canvas, "Wardrobe", new Color(0.06f, 0.06f, 0.1f, 0.8f));
            root = screen.gameObject;
            var t = root.transform;
            UiKit.Label(t, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(400f, 30f), 22, TextAnchor.MiddleCenter, UiKit.Gold, "상점");
            preview = UiKit.Picture(t, "Preview", new Vector2(0f, 0.5f), new Vector2(40f, -6f), new Vector2(120f, 160f), null);
            goldText = UiKit.Label(t, "Gold", new Vector2(0f, 0.5f), new Vector2(40f, -92f), new Vector2(120f, 20f), 14, TextAnchor.MiddleCenter, UiKit.Gold);
            noteText = UiKit.Label(t, "Note", new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(560f, 22f), 13, TextAnchor.MiddleCenter, UiKit.Paper);
            closeButton = UiKit.MakeButton(t, "Close", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(160f, 26f), "X", null);
            sellButton = MakeSellButton(t);
            var parts = UiKit.Area(t, "Parts", new Vector2(1f, 1f), new Vector2(-24f, -52f), new Vector2(400f, 60f));
            parts.pivot = new Vector2(1f, 1f);
            partButtons = new Button[PartOrder.Length];
            for (int i = 0; i < partButtons.Length; i++) {
                int col = i % 5;
                int row = i / 5;
                partButtons[i] = UiKit.MakeButton(parts, "Part " + PartNames[i], new Vector2(0f, 1f), new Vector2(col * 80f, -row * 30f), new Vector2(76f, 26f), PartNames[i], null);
            }
            var items = UiKit.Area(t, "Items", new Vector2(1f, 1f), new Vector2(-24f, -122f), new Vector2(400f, 160f));
            items.pivot = new Vector2(1f, 1f);
            itemButtons = new Button[ItemSlots];
            for (int i = 0; i < ItemSlots; i++) {
                int col = i % 4;
                int row = i / 4;
                itemButtons[i] = UiKit.MakeButton(items, "Item " + (i + 1), new Vector2(0f, 1f), new Vector2(col * 100f, -row * 52f), new Vector2(96f, 48f), "", null);
            }
            hintText = UiKit.Label(canvas, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(400f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "공격 버튼으로 상점 열기");
            EnsureShopStyle();
        }

        // ---------- 진열대 모양 ----------
        /// <summary>
        /// 상품 카드(그림 · 이름 · 아래 가격표), 선반, 캐릭터가 서는 라운지를 없으면 더한다.
        /// 이미 있으면 그대로 둬서 하이어라키에서 고친 값이 남는다.
        /// </summary>
        public bool EnsureShopStyle() {
            bool changed = EnsureLounge() | EnsureFrame();
            var grid = itemButtons[0].transform.parent;
            if (grid.Find("Shelf 1") == null) {
                for (int row = 0; row < 3; row++) {
                    var shelf = Deco(grid, "Shelf " + (row + 1), new Vector2(0f, 1f), new Vector2(-4f, -(row * CardStep + CardHeight)), new Vector2(404f, 3f), "#8a5a2b");
                    shelf.transform.SetAsFirstSibling();
                }
                changed = true;
            }
            for (int i = 0; i < itemButtons.Length; i++) {
                changed |= EnsureCard(itemButtons[i], i);
            }
            return changed;
        }

        // 나눠 보이게: 제목 띠 · 부위 칸 · 상품 칸 · 가진 골드 칸, 아래 가운데 큰 팔기 버튼
        private bool EnsureFrame() {
            var left = new Vector2(0f, 0.5f);
            if (!ScreenFrame.Ensure(preview.transform.parent,
                    new ScreenFrame.Section("Parts Box", Vector2.one, new Vector2(-16f, -46f), new Vector2(416f, 66f)),
                    new ScreenFrame.Section("Items Box", Vector2.one, new Vector2(-16f, -116f), new Vector2(416f, 176f)),
                    new ScreenFrame.Section("Note Box", new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(580f, 22f)))) {
                return false;
            }
            var chip = UiKit.Box(goldText.transform.parent, "Gold Box", left, new Vector2(40f, -92f), new Vector2(120f, 22f), Pal.Hex("#22243a"));
            chip.raycastTarget = false;
            chip.transform.SetSiblingIndex(goldText.transform.GetSiblingIndex());
            if (sellButton != null) {
                Center((RectTransform)sellButton.transform);
            }
            return true;
        }

        private static void Center(RectTransform sell) {
            sell.anchoredPosition = new Vector2(0f, 10f);
            sell.sizeDelta = new Vector2(220f, 30f);
        }

        private const float CardHeight = 52f, CardStep = 56f;

        private static bool EnsureCard(Button b, int index) {
            if (b.transform.Find("Tag") != null) {
                return false;
            }
            var card = (RectTransform)b.transform;
            card.anchoredPosition = new Vector2(index % 4 * 100f, -(index / 4) * CardStep);
            card.sizeDelta = new Vector2(96f, CardHeight);

            var label = b.GetComponentInChildren<Text>(true);
            var r = label.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(32f, 17f);
            r.offsetMax = new Vector2(-2f, -2f);
            label.fontSize = 11;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;

            var art = Deco(card, "Art", new Vector2(0f, 1f), new Vector2(4f, -2f), new Vector2(27f, 33f), "#ffffff");
            art.preserveAspect = true;

            var tag = Deco(card, "Tag", Vector2.zero, Vector2.zero, Vector2.zero, "#14141c");
            var t = tag.rectTransform;
            t.anchorMax = new Vector2(1f, 0f);
            t.pivot = new Vector2(0.5f, 0f);
            t.offsetMin = new Vector2(3f, 3f);
            t.offsetMax = new Vector2(-3f, 17f);
            var price = UiKit.Label(tag.transform, "Price", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 14f), 11, TextAnchor.MiddleCenter, UiKit.Gold);
            UiKit.SetOutline(price, false);
            return true;
        }

        // 캐릭터 자리: 벽 · 거울 · 나무 바닥 · 깔개 · 화분이 있는 입어보는 방
        private bool EnsureLounge() {
            var parent = preview.transform.parent;
            if (parent.Find("Lounge") != null) {
                return false;
            }
            var room = Deco(parent, "Lounge", new Vector2(0f, 0.5f), new Vector2(14f, -4f), new Vector2(178f, 224f), "#6b4a6e");
            room.transform.SetSiblingIndex(preview.transform.GetSiblingIndex());
            var t = room.transform;
            var bottom = Vector2.zero;
            for (int i = 0; i < 5; i++) {
                Deco(t, "Stripe " + (i + 1), bottom, new Vector2(12f + i * 36f, 70f), new Vector2(10f, 154f), "#755377");
            }
            Deco(t, "Mirror Frame", bottom, new Vector2(46f, 62f), new Vector2(86f, 142f), "#e8b04a");
            Deco(t, "Mirror", bottom, new Vector2(51f, 62f), new Vector2(76f, 137f), "#b9dbe0");
            Deco(t, "Floor", bottom, bottom, new Vector2(178f, 70f), "#9c6b3f");
            for (int i = 0; i < 4; i++) {
                Deco(t, "Board " + (i + 1), bottom, new Vector2(0f, 14f + i * 16f), new Vector2(178f, 2f), "#83562f");
            }
            Deco(t, "Rug Edge", bottom, new Vector2(30f, 16f), new Vector2(118f, 34f), "#ffd23f");
            Deco(t, "Rug", bottom, new Vector2(34f, 19f), new Vector2(110f, 28f), "#c93a32");
            Deco(t, "Pot", bottom, new Vector2(145f, 52f), new Vector2(22f, 20f), "#b8663c");
            Deco(t, "Leaves Low", bottom, new Vector2(141f, 72f), new Vector2(30f, 18f), "#3c9a4c");
            Deco(t, "Leaves Top", bottom, new Vector2(148f, 90f), new Vector2(16f, 16f), "#4db85f");
            Deco(t, "Sofa Back", bottom, new Vector2(6f, 58f), new Vector2(34f, 34f), "#2f7a7a");
            Deco(t, "Sofa Seat", bottom, new Vector2(4f, 46f), new Vector2(40f, 16f), "#3f9a96");
            UiKit.Label(t, "Sign", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(160f, 16f), 12, TextAnchor.MiddleCenter, UiKit.Paper, "입어보는 곳");
            return true;
        }

        private static Image Deco(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string color) {
            var img = UiKit.Area(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
            img.color = Pal.Hex(color);
            img.raycastTarget = false;
            return img;
        }

        private static Button MakeSellButton(Transform t) {
            return UiKit.MakeButton(t, "Sell", new Vector2(0.5f, 0f), new Vector2(200f, 14f), new Vector2(120f, 26f), "팔기", null);
        }

        // ---------- 열기 · 닫기 ----------
        /// <summary>상점 앞에서 열 수 있으면 연다 (이미 가까우면 true).</summary>
        public bool TryOpen(PlayerController p, Vector2? click = null) {
            var g = Game.I;
            if (!NearShop(p.Position) || IsOpen || !PointerTarget.Hits(click, ShopCenter(), ShopClickRadius)) {
                return false;
            }
            // 편집하느라 오브젝트를 꺼 둔 채여도 열린다 (꺼진 채면 게임만 멈추고 화면이 안 보인다)
            gameObject.SetActive(true);
            Build();
            g.RequestPause(this);
            isTailor = false;
            part = LookPart.Skin;
            root.SetActive(true);
            Refresh();
            UiKit.Select(partButtons[0]);
            return true;
        }

        /// <summary>루루의 재봉(염색)을 연다. 상점 건물이 없어도 열린다.</summary>
        public void OpenTailor() {
            if (IsOpen) {
                return;
            }
            gameObject.SetActive(true);
            Build();
            Game.I.RequestPause(this);
            isTailor = true;
            part = LookPart.TopColor;
            root.SetActive(true);
            Refresh();
            UiKit.Select(partButtons[5]);
        }

        public void Close() {
            if (!IsOpen) {
                return;
            }
            isTailor = false;
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            Game.I.ReleasePause(this);
        }

        // NearShop 이 true 일 때만 부른다
        private Vector2 ShopCenter() {
            var g = Game.I;
            var shop = g.Village.Find("shop");
            float half = g.Data.FindBuilding("shop").Size / 2f;
            return g.Map.Tile(shop.X + half, shop.Y + half);
        }

        public bool NearShop(Vector2 pos) {
            var g = Game.I;
            var shop = g.Village.Find("shop");
            var spec = g.Data.FindBuilding("shop");
            if (shop == null || spec == null || shop.IsDamaged) {
                return false;
            }
            var front = g.Map.Tile(shop.X, shop.Y + spec.Size) + new Vector2(spec.Size / 2f, -0.3f);
            return Vector2.Distance(pos, front) <= OpenRadius;
        }

        private void Update() {
            var g = Game.I;
            if (g == null || root == null) {
                return;
            }
            if (IsOpen) {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) {
                    Close();
                }
                return;
            }
        }

        // ---------- 화면 갱신 ----------
        private void Refresh() {
            var g = Game.I;
            int gold = g.Wallet.Get("gold");
            int shopLevel = g.Village.LevelOf("shop");
            var spec = g.Data.Look;
            goldText.text = $"골드 {gold}";
            for (int i = 0; i < partButtons.Length && i < PartOrder.Length; i++) {
                partButtons[i].gameObject.SetActive(!isTailor || WardrobeService.IsTailorPart(PartOrder[i]));
                UiKit.Highlight(partButtons[i], PartOrder[i] == part);
            }
            sellButton.gameObject.SetActive(!isTailor);
            int count = Math.Min(ItemSlots, Look.CountOf(part, spec));
            for (int i = 0; i < itemButtons.Length; i++) {
                var b = itemButtons[i];
                b.gameObject.SetActive(i < count);
                if (i >= count) {
                    continue;
                }
                ShowCard(b, i, shopLevel);
            }
            noteText.text = isTailor ? "루루의 염색: 색은 반값이에요"
                : shopLevel < WardrobeService.ShopLevelOf(part) ? $"상점 Lv{WardrobeService.ShopLevelOf(part)}이 되면 살 수 있어요" : "사고 싶은 것을 눌러 보세요";
            preview.sprite = Thumbnail(g.PlayerLook);
            preview.color = Color.white;
        }

        // 살 것 = 어두운 카드 + 금색 값, 산 것 = 초록 카드, 입는 중 = 금색 카드, 아직 안 열림 = 흐린 값
        private void ShowCard(Button b, int index, int shopLevel) {
            var g = Game.I;
            var spec = g.Data.Look;
            bool worn = g.PlayerLook.Get(part) == index;
            bool owned = g.Owned.Has(part, index);
            bool locked = !owned && !isTailor && shopLevel < WardrobeService.ShopLevelOf(part);
            bool color = CreatorSteps.IsColor(part);

            UiKit.SetButtonText(b, color ? "" : CreatorSteps.NameOf(part, index, spec));
            UiKit.Highlight(b, worn);
            if (!worn && owned) {
                b.image.color = Pal.Hex("#2f7a4f");
            }

            var art = b.transform.Find("Art").GetComponent<Image>();
            if (color) {
                art.sprite = null;
                art.color = Pal.Hex(CreatorSteps.Colors(part, spec)[index]);
            } else {
                art.sprite = Thumbnail(g.PlayerLook.With(part, index));
                art.color = Color.white;
            }

            var tag = b.transform.Find("Tag").GetComponent<Image>();
            var price = tag.GetComponentInChildren<Text>();
            price.text = worn ? "착용 중" : owned ? "구매함" : locked ? $"Lv{WardrobeService.ShopLevelOf(part)} 필요"
                : $"{(isTailor ? WardrobeService.TailorPriceOf(part) : WardrobeService.PriceOf(part))}G";
            tag.color = Pal.Hex(worn ? "#7a4a12" : owned ? "#9be36b" : "#14141c");
            price.color = worn ? UiKit.Paper : owned ? Pal.Hex("#14141c") : locked ? Pal.Hex("#9a9aa8") : UiKit.Gold;
        }

        // 그 외모를 입은 앞모습. 열 때마다 다시 만들지 않게 모아 둔다
        private Sprite Thumbnail(Look look) {
            string key = string.Join(",", look.ToArray());
            if (!thumbnails.TryGetValue(key, out var sprite)) {
                sprite = HeroArt.Build(look, Game.I.Data.Look).Front.Idle[0];
                thumbnails[key] = sprite;
            }
            return sprite;
        }

        private void Choose(int index) {
            var g = Game.I;
            var spec = g.Data.Look;
            if (g.Owned.Has(part, index)) {
                Sfx.Click();
                g.ChangeLook(g.PlayerLook.With(part, index));
                noteText.text = "";
                Refresh();
                return;
            }
            int count = Look.CountOf(part, spec);
            var result = isTailor ? WardrobeService.CheckTailor(part, index, g.Owned, g.Wallet.Get("gold"), count)
                : WardrobeService.Check(part, index, g.Owned, g.Wallet.Get("gold"), g.Village.LevelOf("shop"), count);
            switch (result) {
                case Result<int, WardrobeError>.Success ok:
                    g.Wallet.Add("gold", -ok.Data);
                    g.BuyLook(part, index);
                    g.ChangeLook(g.PlayerLook.With(part, index));
                    g.Sfx.Play("coin");
                    noteText.text = "샀어요!";
                    Refresh();
                    break;
                case Result<int, WardrobeError>.Failure fail:
                    g.Sfx.Play("nomana");
                    noteText.text = fail.Error switch {
                        WardrobeError.NotEnoughGold => "골드가 모자라요",
                        WardrobeError.ShopLevelTooLow => $"상점 Lv{WardrobeService.ShopLevelOf(part)}에 열려요",
                        _ => ""
                    };
                    break;
            }
        }
    }
}
