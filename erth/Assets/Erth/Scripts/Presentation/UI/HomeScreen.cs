using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.UI {
    public enum HomeMode { Place, Move, Remove }

    /// <summary>방 칸 하나: 마우스를 올리거나 키보드 · 패드로 고르면 화면에 알린다.</summary>
    public sealed class HomeCell : MonoBehaviour, IPointerEnterHandler, ISelectHandler {
        public int X;
        public int Y;
        public Action<int, int> Focused;

        public void OnPointerEnter(PointerEventData e) => Focused?.Invoke(X, Y);

        public void OnSelect(BaseEventData e) => Focused?.Invoke(X, Y);
    }

    /// <summary>
    /// 집 안 방 화면 (명세 add-home-furniture-stage1): 10x8 칸 격자 + 가구 고르기 + 놓기 · 옮기기 · 치우기 + 보관함.
    /// 칸과 버튼은 모두 uGUI 버튼이라 키보드 · 마우스 · 게임패드 · 터치가 같게 된다. 규칙은 Game → HomeService 가 정한다.
    /// 틀(격자 · 모드 줄 · 고르기 · 안내 · 보관함)은 씬에 같은 이름이 있으면 그대로 쓰고, 없을 때만 만든다.
    /// </summary>
    public sealed class HomeScreen {
        public const string GridName = "Room Grid";
        public const string FurnitureLayerName = "Furniture";
        public const string CursorName = "Cursor";
        public const string ModesName = "Modes";
        public const string PickerName = "Picker";
        public const string InfoName = "Info";
        public const string StatusName = "Status";
        public const string StorageName = "Storage";
        public const string PickPageName = "Pick Page";

        private const float ModeWidth = 68f;
        private const float ModeHeight = 22f;
        private const float PickWidth = 66f;
        private const float PickHeight = 44f;
        private const float PickGap = 4f;
        private const float PickIconTop = 1f;   // 그림(32) + 이름 줄(10)이 칸 높이 44 안에 겹치지 않게
        private const int PickColumns = 4;
        private static readonly Vector2 PickPageSize = new Vector2(150f, 18f);
        private const float PickPageY = 136f;
        private const int PickPageFont = 10;
        private const float StoreCellWidth = 92f;
        private const float StorePutWidth = 56f;
        private const float StoreTakeWidth = 34f;
        private const float StoreRowHeight = 20f;
        private const int StoreColumns = 3;
        private static readonly Color Ok = new Color(0.3f, 1f, 0.5f, 0.45f);
        private static readonly Color NotOk = new Color(1f, 0.3f, 0.3f, 0.5f);
        private static readonly Color Neutral = new Color(1f, 0.95f, 0.5f, 0.4f);
        private static readonly string[] ModeLabels = { "놓기", "옮기기", "치우기" };

        private readonly Transform panel;
        private RectTransform grid, furnitureLayer, picker, storage;
        private Image cursor;
        private Text info, status;
        private readonly List<Button> modeButtons = new List<Button>();
        private Button storageButton;
        private readonly List<Button> pickButtons = new List<Button>();
        private readonly List<Text> pickLabels = new List<Text>();
        private readonly List<Text> pickCounts = new List<Text>();
        private Button pickPageButton;
        private int pickPage;   // 0 기본 가구, 1 주민 선물 가구
        private HomeMode mode = HomeMode.Place;
        private string selectedId;
        private int heldIndex = -1;
        private int focusX, focusY;

        public HomeScreen(Transform panel) {
            this.panel = panel;
        }

        public bool IsStorageOpen => storage != null && storage.gameObject.activeSelf;

        /// <summary>열 때마다: 틀을 확인하고 모든 내용을 새로 그린다.</summary>
        public void Show() {
            var g = Game.I;
            var spec = g.HomeRoom;
            EnsureFrame(spec, g.Data.Furniture);
            heldIndex = -1;
            mode = HomeMode.Place;
            pickPage = 0;
            if (selectedId == null || HomeService.Find(g.Data.Furniture, selectedId) == null) {
                selectedId = g.Data.Furniture.Count > 0 ? g.Data.Furniture[0].Id : null;
            }
            CloseStorage();
            Say("", false);
            Refresh();
        }

        /// <summary>보관함이 열려 있으면 닫고 true (Esc 가 방까지 닫지 않게).</summary>
        public bool CloseStorageIfOpen() {
            if (!IsStorageOpen) {
                return false;
            }
            CloseStorage();
            Refresh();
            return true;
        }

        private void CloseStorage() {
            if (storage != null) {
                storage.gameObject.SetActive(false);
            }
            if (picker != null) {
                picker.gameObject.SetActive(true);
            }
            if (info != null) {
                info.gameObject.SetActive(true);
            }
        }

        // ---------- 틀 (씬에 있으면 그대로) ----------
        /// <summary>편집기에서 방 틀(바닥 칸 · 모드 줄 · 가구 칸 · 쪽 바꾸기)을 씬에 놓는다. 씬에 있는 것은 그대로, 없는 것만 만든다.</summary>
        public void Bake(HomeSpec spec, IReadOnlyList<FurnitureSpec> furniture) {
            EnsureFrame(spec, furniture);
        }

        private void EnsureFrame(HomeSpec spec, IReadOnlyList<FurnitureSpec> furniture) {
            var back = panel.Find("Room Frame");
            if (back == null) {
                var size = HomeLayout.GridSize(spec.Width, spec.Height) + new Vector2(8f, 8f);
                var frame = UiKit.Box(panel, "Room Frame", new Vector2(0.5f, 0.5f), HomeLayout.GridCenter, size, Pal.Hex("#6a4a2c"));
                frame.raycastTarget = false;
            }
            var gridT = panel.Find(GridName);
            grid = gridT != null ? (RectTransform)gridT : UiKit.Area(panel, GridName, new Vector2(0.5f, 0.5f), HomeLayout.GridCenter, HomeLayout.GridSize(spec.Width, spec.Height));
            if (grid.GetComponent<RectMask2D>() == null) {
                grid.gameObject.AddComponent<RectMask2D>();
            }
            EnsureCells(spec);
            furnitureLayer = FindOrArea(grid, FurnitureLayerName, Vector2.zero, HomeLayout.GridSize(spec.Width, spec.Height));
            furnitureLayer.SetAsLastSibling();
            if (cursor == null) {
                var found = grid.Find(CursorName);
                cursor = found != null ? found.GetComponent<Image>() : MakeCursor();
            }
            cursor.transform.SetAsLastSibling();
            EnsureModes();
            EnsurePicker(furniture);
            EnsurePickPage();
            info = EnsureText(InfoName, new Vector2(HomeLayout.RightCenter.x, -66f), new Vector2(280f, 36f), 10, TextAnchor.UpperLeft, UiKit.Paper);
            status = EnsureText(StatusName, new Vector2(HomeLayout.RightCenter.x, -108f), new Vector2(280f, 34f), 10, TextAnchor.UpperLeft, UiKit.Gold);
        }

        private RectTransform FindOrArea(Transform parent, string name, Vector2 pos, Vector2 size) {
            var found = parent.Find(name);
            if (found != null) {
                return (RectTransform)found;
            }
            var r = UiKit.Area(parent, name, new Vector2(0f, 1f), pos, size);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return r;
        }

        private Image MakeCursor() {
            var img = UiKit.Box(grid, CursorName, new Vector2(0f, 1f), Vector2.zero, new Vector2(HomeLayout.Cell, HomeLayout.Cell), Neutral);
            img.sprite = null;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            ((RectTransform)img.transform).pivot = new Vector2(0f, 1f);
            return img;
        }

        private void EnsureCells(HomeSpec spec) {
            for (int y = 0; y < spec.Height; y++) {
                for (int x = 0; x < spec.Width; x++) {
                    string name = $"Cell {x},{y}";
                    var found = grid.Find(name);
                    int cx = x, cy = y;
                    Button button;
                    if (found == null) {
                        var img = UiKit.Box(grid, name, new Vector2(0f, 1f), Vector2.zero, new Vector2(HomeLayout.Cell, HomeLayout.Cell), Color.white);
                        img.sprite = FurnitureArt.Floor((x + y) & 1);
                        img.type = Image.Type.Simple;
                        var r = (RectTransform)img.transform;
                        r.pivot = new Vector2(0f, 1f);
                        r.anchoredPosition = HomeLayout.CellCorner(x, y);
                        button = img.gameObject.AddComponent<Button>();
                        button.targetGraphic = img;
                        var colors = button.colors;
                        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
                        colors.selectedColor = new Color(1f, 1f, 1f, 1f);
                        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
                        button.colors = colors;
                    } else {
                        button = found.GetComponent<Button>();
                        var floor = button.GetComponent<Image>();
                        if (floor != null && floor.sprite == null) {
                            floor.sprite = FurnitureArt.Floor((x + y) & 1);   // 실행 때 만드는 그림은 씬에 저장되지 않아 다시 붙인다
                        }
                    }
                    var cell = button.GetComponent<HomeCell>() ?? button.gameObject.AddComponent<HomeCell>();
                    cell.X = cx;
                    cell.Y = cy;
                    cell.Focused = Focus;
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => ClickCell(cx, cy));
                }
            }
        }

        private void EnsureModes() {
            var holder = panel.Find(ModesName) != null ? (RectTransform)panel.Find(ModesName) : UiKit.Area(panel, ModesName, new Vector2(0.5f, 0.5f), new Vector2(HomeLayout.RightCenter.x, 112f), new Vector2(280f, ModeHeight));
            modeButtons.Clear();
            for (int i = 0; i < ModeLabels.Length; i++) {
                int m = i;
                var existing = holder.Find("Mode " + ModeLabels[i]);
                var b = existing != null ? existing.GetComponent<Button>() : UiKit.MakeButton(holder, "Mode " + ModeLabels[i], new Vector2(0.5f, 0.5f), new Vector2(-105f + i * 70f, 0f), new Vector2(ModeWidth, ModeHeight), ModeLabels[i], null);
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => SetMode((HomeMode)m));
                modeButtons.Add(b);
            }
            var store = holder.Find("Mode 보관함");
            storageButton = store != null ? store.GetComponent<Button>() : UiKit.MakeButton(holder, "Mode 보관함", new Vector2(0.5f, 0.5f), new Vector2(105f, 0f), new Vector2(ModeWidth, ModeHeight), "보관함", null);
            storageButton.onClick.RemoveAllListeners();
            storageButton.onClick.AddListener(ToggleStorage);
        }

        private void EnsurePicker(IReadOnlyList<FurnitureSpec> furniture) {
            var found = panel.Find(PickerName);
            float w = PickColumns * PickWidth + (PickColumns - 1) * PickGap;
            picker = found != null ? (RectTransform)found : UiKit.Area(panel, PickerName, new Vector2(0.5f, 0.5f), new Vector2(HomeLayout.RightCenter.x, 20f), new Vector2(w, 140f));
            pickButtons.Clear();
            pickLabels.Clear();
            pickCounts.Clear();
            int basicSlot = 0, giftSlot = 0;
            for (int i = 0; i < furniture.Count; i++) {
                var f = furniture[i];
                int slot = f.IsGift ? giftSlot++ : basicSlot++;   // 쪽마다 처음부터 채운다
                string name = "Pick " + f.Id;
                var existing = picker.Find(name);
                Button b;
                if (existing != null) {
                    b = existing.GetComponent<Button>();
                    var icon = b.transform.Find("Icon")?.GetComponent<Image>();
                    if (icon != null && icon.sprite == null) {
                        icon.sprite = FurnitureArt.Icon(f.Id, f.Width, f.Height);   // 실행 때 만드는 그림은 씬에 저장되지 않아 다시 붙인다
                    }
                } else {
                    float x = -w / 2f + (slot % PickColumns) * (PickWidth + PickGap) + PickWidth / 2f;
                    float y = 70f - (slot / PickColumns) * (PickHeight + PickGap) - PickHeight / 2f;
                    b = UiKit.MakeButton(picker, name, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(PickWidth, PickHeight), "", null);
                    UiKit.Ghost(b);
                    var icon = UiKit.Picture(b.transform, "Icon", new Vector2(0.5f, 1f), new Vector2(0f, -PickIconTop - 16f), new Vector2(32f, 32f), FurnitureArt.Icon(f.Id, f.Width, f.Height));
                    icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    UiKit.Label(b.transform, "Name", new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(PickWidth, 10f), 9, TextAnchor.MiddleCenter, UiKit.Paper, f.Name);
                    UiKit.Label(b.transform, "Count", new Vector2(1f, 1f), new Vector2(-4f, -8f), new Vector2(26f, 12f), 9, TextAnchor.MiddleRight, UiKit.Gold, "");
                }
                string id = f.Id;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => Pick(id));
                pickButtons.Add(b);
                pickLabels.Add(b.transform.Find("Name")?.GetComponent<Text>());
                pickCounts.Add(b.transform.Find("Count")?.GetComponent<Text>());
            }
        }

        private void EnsurePickPage() {
            var found = panel.Find(PickPageName);
            pickPageButton = found != null ? found.GetComponent<Button>()
                : UiKit.MakeButton(panel, PickPageName, new Vector2(0.5f, 0.5f), new Vector2(HomeLayout.RightCenter.x, PickPageY), PickPageSize, "", null);
            if (found == null) {
                pickPageButton.GetComponentInChildren<Text>().fontSize = PickPageFont;   // 18 높이 단추에 12 글자는 위가 잘린다
            }
            pickPageButton.onClick.RemoveAllListeners();
            pickPageButton.onClick.AddListener(TogglePickPage);
        }

        private void TogglePickPage() {
            pickPage = 1 - pickPage;
            var g = Game.I;
            for (int i = 0; i < g.Data.Furniture.Count; i++) {
                if (IsPickShown(g, g.Data.Furniture[i])) {
                    selectedId = g.Data.Furniture[i].Id;
                    break;
                }
            }
            mode = HomeMode.Place;
            heldIndex = -1;
            Say("", false);
            Refresh();
        }

        // 지금 쪽에 보이는 가구: 기본 쪽은 만드는 가구 모두, 선물 쪽은 받은 적 있는(가졌거나 놓은) 가구만
        private bool IsPickShown(Game g, FurnitureSpec f) {
            if (!f.IsGift) {
                return pickPage == 0;
            }
            return pickPage == 1 && (g.StockOfFurniture(f.Id) > 0 || g.Home.Placed.Any(p => p.Id == f.Id));
        }

        private static int OwnedGiftCount(Game g) {
            return g.Data.Furniture.Count(f => f.IsGift && (g.StockOfFurniture(f.Id) > 0 || g.Home.Placed.Any(p => p.Id == f.Id)));
        }

        private Text EnsureText(string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color) {
            var found = panel.Find(name);
            if (found != null) {
                return found.GetComponent<Text>();
            }
            var t = UiKit.Label(panel, name, new Vector2(0.5f, 0.5f), pos, size, fontSize, align, color, "");
            return t;
        }

        // ---------- 동작 ----------
        private void SetMode(HomeMode next) {
            mode = next;
            heldIndex = -1;
            CloseStorage();
            Say(mode == HomeMode.Place ? "고른 가구를 놓을 칸을 눌러요" : mode == HomeMode.Move ? "옮길 가구를 눌러요" : "치울 가구를 눌러요", false);
            Refresh();
        }

        private void Pick(string id) {
            selectedId = id;
            mode = HomeMode.Place;
            heldIndex = -1;
            Say("", false);
            Refresh();
        }

        private void Focus(int x, int y) {
            focusX = x;
            focusY = y;
            RefreshCursor();
        }

        private void ToggleStorage() {
            if (IsStorageOpen) {
                CloseStorage();
                Refresh();
                return;
            }
            if (!Game.I.Home.HasChest) {
                Say(HomeService.Notice(HomeError.NoChest), true);
                return;
            }
            picker.gameObject.SetActive(false);
            info.gameObject.SetActive(false);
            BuildStorage();
            storage.gameObject.SetActive(true);
            Say("", false);
            Refresh();
        }

        private void ClickCell(int x, int y) {
            if (IsStorageOpen) {
                return;
            }
            var g = Game.I;
            switch (mode) {
                case HomeMode.Place:
                    if (selectedId == null) {
                        return;
                    }
                    Report(g.PlaceFurniture(selectedId, x, y), "놓았어요");
                    break;
                case HomeMode.Move:
                    if (heldIndex < 0) {
                        int at = HomeService.IndexAt(g.Data.Furniture, g.Home, x, y);
                        if (at < 0) {
                            Say("옮길 가구가 없어요", true);
                            return;
                        }
                        heldIndex = at;
                        Say("놓을 칸을 눌러요 (다른 모드를 누르면 취소)", false);
                        Refresh();
                        return;
                    }
                    if (Report(g.MoveFurniture(heldIndex, x, y), "옮겼어요")) {
                        heldIndex = -1;
                    }
                    break;
                default:
                    int target = HomeService.IndexAt(g.Data.Furniture, g.Home, x, y);
                    if (target < 0) {
                        Say("치울 가구가 없어요", true);
                        return;
                    }
                    Report(g.RemoveFurniture(target), "치웠어요 — 내 가구로 돌아왔어요");
                    break;
            }
            Refresh();
        }

        private bool Report(Result<Unit, HomeError> result, string okText) {
            if (result is Result<Unit, HomeError>.Failure fail) {
                Say(HomeService.Notice(fail.Error), true);
                return false;
            }
            Say(okText, false);
            return true;
        }

        private void Say(string text, bool isWarn) {
            if (status == null) {
                return;
            }
            status.text = text;
            status.color = isWarn ? UiKit.Bad : UiKit.Gold;
        }

        // ---------- 그리기 ----------
        public void Refresh() {
            var g = Game.I;
            RefreshFurniture(g);
            RefreshModes();
            RefreshPicker(g);
            RefreshCursor();
            if (IsStorageOpen) {
                BuildStorage();
            }
        }

        private void RefreshFurniture(Game g) {
            Wipe(furnitureLayer);
            for (int i = 0; i < g.Home.Placed.Count; i++) {
                var p = g.Home.Placed[i];
                var spec = HomeService.Find(g.Data.Furniture, p.Id);
                if (spec == null) {
                    continue;
                }
                var img = UiKit.Picture(furnitureLayer, "Piece " + i, new Vector2(0f, 1f), HomeLayout.CellCorner(p.X, p.Y), HomeLayout.FootprintSize(spec.Width, spec.Height), FurnitureArt.Piece(p.Id, spec.Width, spec.Height));
                img.rectTransform.pivot = new Vector2(0f, 1f);
                img.rectTransform.anchoredPosition = HomeLayout.CellCorner(p.X, p.Y);
                img.preserveAspect = false;
                img.color = i == heldIndex ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
        }

        private void RefreshModes() {
            for (int i = 0; i < modeButtons.Count; i++) {
                UiKit.Highlight(modeButtons[i], !IsStorageOpen && (int)mode == i);
            }
            UiKit.Highlight(storageButton, IsStorageOpen);
            storageButton.interactable = Game.I.Home.HasChest || IsStorageOpen;
        }

        private void RefreshPicker(Game g) {
            if (pickPageButton != null) {
                int total = g.Data.Furniture.Count(f => f.IsGift);
                var label = pickPageButton.GetComponentInChildren<Text>();
                if (label != null) {
                    label.text = pickPage == 0 ? $"주민 선물 가구 {OwnedGiftCount(g)}/{total}" : "기본 가구";
                }
                pickPageButton.gameObject.SetActive(total > 0);
            }
            for (int i = 0; i < pickButtons.Count; i++) {
                var f = g.Data.Furniture[i];
                pickButtons[i].gameObject.SetActive(IsPickShown(g, f));
                bool isOn = f.Id == selectedId && mode == HomeMode.Place;
                UiKit.Highlight(pickButtons[i], isOn);
                if (pickLabels[i] != null) {
                    pickLabels[i].color = isOn ? UiKit.SelectText : UiKit.Paper;
                }
                int have = g.StockOfFurniture(f.Id);
                if (pickCounts[i] != null) {
                    pickCounts[i].text = have > 0 ? "×" + have : "";
                    pickCounts[i].color = isOn ? UiKit.SelectText : UiKit.Gold;
                }
            }
            var spec = selectedId == null ? null : HomeService.Find(g.Data.Furniture, selectedId);
            info.text = spec == null ? "" : InfoText(g, spec);
            info.color = spec != null && g.StockOfFurniture(spec.Id) <= 0 && !g.Wallet.CanAfford(spec.Cost) ? UiKit.Bad : UiKit.Paper;
        }

        private static string InfoText(Game g, FurnitureSpec spec) {
            string size = $"{spec.Name}  {spec.Width}×{spec.Height}칸";
            int have = g.StockOfFurniture(spec.Id);
            if (have > 0) {
                return $"{size}\n내 가구 {have}개 — 공짜로 놓아요";
            }
            if (spec.IsGift) {
                return $"{size}\n주민이 호감 80 에 주는 가구예요";
            }
            return $"{size}\n만드는 값: {CostText(spec)}  (가구 {g.Home.Placed.Count}/{g.HomeRoom.MaxFurniture})";
        }

        public static string CostText(FurnitureSpec spec) {
            var parts = new List<string>();
            foreach (var c in spec.Cost) {
                parts.Add(ResourceName(c.Res) + " " + c.Amount);
            }
            return string.Join(" · ", parts);
        }

        private static string ResourceName(string res) {
            return res == "wood" ? "나무" : res == "stone" ? "돌" : res == "gold" ? "골드" : res;
        }

        // 놓을 가구(또는 들고 있는 가구)의 자리를 초록 · 빨강으로 미리 보인다
        private void RefreshCursor() {
            if (cursor == null) {
                return;
            }
            var g = Game.I;
            int w = 1, h = 1;
            Color color = Neutral;
            if (!IsStorageOpen && mode == HomeMode.Place && selectedId != null) {
                var spec = HomeService.Find(g.Data.Furniture, selectedId);
                if (spec != null) {
                    w = spec.Width;
                    h = spec.Height;
                    bool isFree = g.Home.Placed.Count < g.HomeRoom.MaxFurniture
                        && HomeService.CanFit(g.HomeRoom, g.Data.Furniture, g.Home, selectedId, focusX, focusY).IsSuccess;
                    color = isFree ? Ok : NotOk;
                }
            } else if (!IsStorageOpen && mode == HomeMode.Move && heldIndex >= 0 && heldIndex < g.Home.Placed.Count) {
                var held = g.Home.Placed[heldIndex];
                var spec = HomeService.Find(g.Data.Furniture, held.Id);
                if (spec != null) {
                    w = spec.Width;
                    h = spec.Height;
                    color = HomeService.CanFit(g.HomeRoom, g.Data.Furniture, g.Home, held.Id, focusX, focusY, heldIndex).IsSuccess ? Ok : NotOk;
                }
            }
            var r = (RectTransform)cursor.transform;
            r.sizeDelta = HomeLayout.FootprintSize(w, h);
            r.anchoredPosition = HomeLayout.CellCorner(focusX, focusY);
            cursor.color = color;
        }

        // 자식을 모두 치운다. 누른 버튼이 자기 안에서 지워지지 않게 먼저 떼어 놓고 지운다
        private static void Wipe(Transform parent) {
            for (int i = parent.childCount - 1; i >= 0; i--) {
                var child = parent.GetChild(i);
                child.SetParent(null, false);
                if (Application.isPlaying) {
                    UnityEngine.Object.Destroy(child.gameObject);
                } else {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        // ---------- 보관함 ----------
        private void BuildStorage() {
            var g = Game.I;
            if (storage == null) {
                var found = panel.Find(StorageName);
                storage = found != null ? (RectTransform)found : UiKit.Area(panel, StorageName, new Vector2(0.5f, 0.5f), new Vector2(HomeLayout.RightCenter.x, 10f), new Vector2(280f, 190f));
            }
            Wipe(storage);
            var head = UiKit.Label(storage, "Capacity", new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(280f, 16f), 11, TextAnchor.MiddleCenter, UiKit.Gold,
                $"보관함  {g.Home.StoredTotal}/{g.HomeRoom.StorageCapacity}   (왼쪽: 넣기 · 오른쪽: 꺼내기)");
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            int n = 0;
            foreach (ItemId item in Enum.GetValues(typeof(ItemId))) {
                int have = LifeService.CountOf(g.Life, item);
                int stored = g.Home.StoredOf((int)item);
                if (have <= 0 && stored <= 0) {
                    continue;
                }
                var captured = item;
                float x = -140f + (n % StoreColumns) * StoreCellWidth;
                float y = -24f - (n / StoreColumns) * (StoreRowHeight + 2f);
                string label = $"{LifeService.NameOf(item)} {have}";
                var put = UiKit.MakeButton(storage, "Put " + item, new Vector2(0.5f, 1f), new Vector2(x + StorePutWidth / 2f, y - 10f), new Vector2(StorePutWidth, StoreRowHeight), label, () => Store(captured));
                put.interactable = have > 0;
                var take = UiKit.MakeButton(storage, "Take " + item, new Vector2(0.5f, 1f), new Vector2(x + StorePutWidth + 2f + StoreTakeWidth / 2f, y - 10f), new Vector2(StoreTakeWidth, StoreRowHeight), "꺼내 " + stored, () => Take(captured));
                take.interactable = stored > 0;
                UiKit.Ghost(take);
                foreach (var b in new[] { put, take }) {
                    var t = b.GetComponentInChildren<Text>();
                    t.fontSize = 9;
                }
                n++;
            }
            if (n == 0) {
                UiKit.Label(storage, "Empty", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 40f), 11, TextAnchor.MiddleCenter, UiKit.Paper, "넣을 것도 꺼낼 것도 아직 없어요\n밭 · 낚시 · 요리로 모아 와요");
            }
        }

        private void Store(ItemId item) {
            Report(Game.I.StoreItem(item), "넣었어요");
            RebuildStorageKeepingFocus("Put " + item, "Take " + item);
        }

        private void Take(ItemId item) {
            Report(Game.I.TakeItem(item), "꺼냈어요");
            RebuildStorageKeepingFocus("Take " + item, "Put " + item);
        }

        // 눌렀던 줄을 다시 그린 뒤 같은 버튼(눌 수 없으면 짝 버튼)에 선택을 돌려 준다 — 키보드 · 패드가 길을 잃지 않게
        private void RebuildStorageKeepingFocus(string first, string second) {
            BuildStorage();
            RefreshModes();
            foreach (var name in new[] { first, second }) {
                var found = storage.Find(name);
                var b = found != null ? found.GetComponent<Button>() : null;
                if (b != null && b.interactable) {
                    UiKit.Select(b);
                    return;
                }
            }
            UiKit.Select(storageButton);
        }
    }
}
