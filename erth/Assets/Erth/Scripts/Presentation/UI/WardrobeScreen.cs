using System;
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
        private const float OpenRadius = 2.2f;   // 상점 앞에서 이 안이면 연다 (칸 단위)
        private static readonly LookPart[] PartOrder = {
            LookPart.Skin, LookPart.Hair, LookPart.HairColor, LookPart.Eyes, LookPart.Top, LookPart.TopColor,
            LookPart.Bottom, LookPart.Hat, LookPart.Accessory
        };
        private static readonly string[] PartNames = { "피부", "머리", "머리색", "눈", "윗옷", "옷색", "아래옷", "모자", "소품" };

        [Header("옷장 조각 (하이어라키에서 고치기)")]
        public GameObject root;
        public Image preview;
        public Text goldText;
        public Text noteText;
        public Text hintText;
        public Button closeButton;
        public Button[] partButtons;
        public Button[] itemButtons;

        private LookPart part = LookPart.Skin;
        private HeroFrames frames;
        private bool bound;

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>닫힌 프레임. 같은 키가 바로 일시정지 · 말 걸기로 이어지지 않게 한다.</summary>
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            Build();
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
            closeButton.onClick.AddListener(Close);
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
            UiKit.Label(t, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(400f, 30f), 22, TextAnchor.MiddleCenter, UiKit.Gold, "옷장");
            preview = UiKit.Picture(t, "Preview", new Vector2(0f, 0.5f), new Vector2(40f, -6f), new Vector2(120f, 160f), null);
            goldText = UiKit.Label(t, "Gold", new Vector2(0f, 0.5f), new Vector2(40f, -92f), new Vector2(120f, 20f), 14, TextAnchor.MiddleCenter, UiKit.Gold);
            noteText = UiKit.Label(t, "Note", new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(560f, 22f), 13, TextAnchor.MiddleCenter, UiKit.Paper);
            closeButton = UiKit.MakeButton(t, "Close", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(160f, 26f), "X", null);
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
            hintText = UiKit.Label(canvas, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(400f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "공격 버튼으로 옷장 열기");
        }

        // ---------- 열기 · 닫기 ----------
        /// <summary>상점 앞에서 열 수 있으면 연다 (이미 가까우면 true).</summary>
        public bool TryOpen(PlayerController p) {
            var g = Game.I;
            if (!NearShop(p.Position) || IsOpen) {
                return false;
            }
            g.RequestPause(this);
            part = LookPart.Skin;
            root.SetActive(true);
            Refresh();
            UiKit.Select(partButtons[0]);
            return true;
        }

        public void Close() {
            if (!IsOpen) {
                return;
            }
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            Game.I.ReleasePause(this);
        }

        private bool NearShop(Vector2 pos) {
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
            // 가까이 가면 안내 한 줄
            bool show = g.Running && !g.Paused && NearShop(g.Players[0].Position);
            if (hintText != null && hintText.gameObject.activeSelf != show) {
                hintText.gameObject.SetActive(show);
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
                UiKit.Highlight(partButtons[i], PartOrder[i] == part);
            }
            int count = Math.Min(ItemSlots, Look.CountOf(part, spec));
            for (int i = 0; i < itemButtons.Length; i++) {
                var b = itemButtons[i];
                b.gameObject.SetActive(i < count);
                if (i >= count) {
                    continue;
                }
                bool worn = g.PlayerLook.Get(part) == i;
                bool owned = g.Owned.Has(part, i);
                string name = CreatorSteps.NameOf(part, i, spec);
                string state = worn ? "입는 중" : owned ? "가짐" : shopLevel < WardrobeService.ShopLevelOf(part) ? $"Lv{WardrobeService.ShopLevelOf(part)}에 열려요" : $"{WardrobeService.PriceOf(part)}G";
                UiKit.SetButtonText(b, CreatorSteps.IsColor(part) ? state : name + "\n" + state);
                UiKit.Highlight(b, worn);
                if (CreatorSteps.IsColor(part)) {
                    b.image.color = Pal.Hex(CreatorSteps.Colors(part, spec)[i]);
                }
            }
            noteText.text = shopLevel < WardrobeService.ShopLevelOf(part) ? $"상점 Lv{WardrobeService.ShopLevelOf(part)}이 되면 살 수 있어요" : "";
            frames = HeroArt.Build(g.PlayerLook, spec);
            preview.sprite = frames.Front.Idle[0];
            preview.color = Color.white;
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
            var result = WardrobeService.Check(part, index, g.Owned, g.Wallet.Get("gold"), g.Village.LevelOf("shop"), Look.CountOf(part, spec));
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
