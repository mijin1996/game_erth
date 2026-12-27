using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Fx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>가까이에서 누를 수 있는 것: 물건의 월드 위치 · 크기, 공격 · 속성 버튼이 할 일 (없으면 빈 글), 버튼 없는 알림.</summary>
    public sealed class InteractionPrompt {
        public readonly Vector2 Center, Size;
        public readonly string Attack, Element, Info;

        public InteractionPrompt(Vector2 center, Vector2 size, string attack, string element, string info = "") {
            Center = center;
            Size = size;
            Attack = attack;
            Element = element;
            Info = info;
        }
    }

    /// <summary>
    /// 모닥불 요리와 상점 진열 화면 + 상점 · 밭 · 모닥불의 키 안내.
    /// 화면 조각은 씬에 놓여 있고(erth → 씬에 빠진 조각 채우기) 여기서는 연결 · 갱신만 한다. 없으면 실행 때 만든다.
    /// </summary>
    public sealed class LifeScreen : MonoBehaviour {
        public const int Slots = 16;

        [Header("생활 화면 조각 (하이어라키에서 고치기)")]
        public GameObject root;
        public Text heading;
        public Text noteText;
        public Text hintText;
        public Button closeButton;
        public Button clearButton;
        public Button[] buttons;

        [Header("가까이 가면 뜨는 키 안내 (하이어라키에서 고치기)")]
        public RectTransform frame;       // 물건을 두르는 빛
        public RectTransform bubble;      // 머리 위 말풍선
        public RectTransform attackRow, elementRow;
        public Image attackCap, elementCap;
        public Text attackKey, elementKey, attackText, elementText;

        private readonly List<System.Action> actions = new List<System.Action>();
        private bool kitchen, book, dori;
        public Text bookList;   // 예전 수집 도감 글 칸 (씬에 남은 것은 숨기기만)
        private bool bound;

        public bool IsOpen => root != null && root.activeSelf;
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            Build();
            UiKit.SnapHome(root);
        }

        public void Build() {
            if (root == null) {
                var canvas = UiKit.MakeCanvas(transform, "LifeCanvas", 61);
                CreateLayout(canvas.transform);
            }
            if (bubble == null) {
                CreatePrompt(root.transform.parent);   // 예전에 놓은 화면에는 안내만 더한다
            }
            if (bound) {
                return;
            }
            bound = true;
            UiKit.DockClose(closeButton);
            EnsureFrame();
            EnsureSmallKeys();
            closeButton.onClick.AddListener(Close);
            clearButton.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.ClearStall();
                Refresh();
            });
            for (int i = 0; i < buttons.Length; i++) {
                int index = i;
                buttons[i].onClick.AddListener(() => {
                    if (index < actions.Count && actions[index] != null) {
                        Sfx.Click();
                        actions[index]();
                        Refresh();
                    }
                });
            }
            root.SetActive(false);
            if (hintText != null) {
                hintText.gameObject.SetActive(false);
            }
            HidePrompt();
        }

        public void CreateLayout(Transform canvas) {
            root = UiKit.Fill(canvas, "Life", new Color(0.06f, 0.06f, 0.1f, 0.85f)).gameObject;
            var t = root.transform;
            heading = UiKit.Label(t, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(400f, 30f), 22, TextAnchor.MiddleCenter, UiKit.Gold, "요리");
            noteText = UiKit.Label(t, "Note", new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 20f), 12, TextAnchor.MiddleCenter, UiKit.Paper);
            var grid = UiKit.Area(t, "Grid", new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(476f, 220f));
            buttons = new Button[Slots];
            for (int i = 0; i < Slots; i++) {
                buttons[i] = UiKit.MakeButton(grid, "Slot " + (i + 1), new Vector2(0f, 1f), new Vector2(i % 4 * 120f, -(i / 4) * 54f), new Vector2(116f, 50f), "", null);
                buttons[i].GetComponentInChildren<Text>().fontSize = 11;
            }
            clearButton = UiKit.MakeButton(t, "Clear", new Vector2(0.5f, 0f), new Vector2(-100f, 14f), new Vector2(150f, 26f), "진열 비우기", null);
            closeButton = UiKit.MakeButton(t, "Close", new Vector2(0.5f, 0f), new Vector2(100f, 14f), new Vector2(150f, 26f), "X", null);
            CreatePrompt(canvas);
        }

        public const float PromptEdgeWidth = 1f;
        public const float PromptEdgeAlpha = 0.4f;

        /// <summary>대상 테두리 색 — 연한 푸른 흰색, 반투명, 깜빡이지 않는다 (시간 값은 받지만 쓰지 않는다).</summary>
        public static Color PromptEdgeColor(float time) {
            return new Color(0.9f, 0.94f, 1f, PromptEdgeAlpha);
        }

        /// <summary>키 안내 조각: 물건을 두르는 테두리와 머리 위 말풍선(키 + 할 일 두 줄).</summary>
        public void CreatePrompt(Transform canvas) {
            var center = new Vector2(0.5f, 0.5f);
            frame = UiKit.Area(canvas, "Prompt Frame", center, Vector2.zero, new Vector2(40f, 48f));
            Edge("Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, PromptEdgeWidth));
            Edge("Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, PromptEdgeWidth));
            Edge("Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(PromptEdgeWidth, 0f));
            Edge("Right", new Vector2(1f, 0f), Vector2.one, new Vector2(PromptEdgeWidth, 0f));
            var box = UiKit.Box(canvas, "Prompt Bubble", center, Vector2.zero, new Vector2(150f, 44f), UiKit.Panel);
            box.raycastTarget = false;
            bubble = box.rectTransform;
            bubble.pivot = new Vector2(0.5f, 0f);
            attackRow = Row("Attack Row", -3f, out attackCap, out attackKey, out attackText);
            elementRow = Row("Element Row", -23f, out elementCap, out elementKey, out elementText);
        }

        private void Edge(string name, Vector2 min, Vector2 max, Vector2 size) {
            var r = UiKit.Area(frame, name, min, Vector2.zero, size);
            r.anchorMax = max;
            r.pivot = (min + max) / 2f;
            var img = r.gameObject.AddComponent<Image>();
            img.color = PromptEdgeColor(0f);
            img.raycastTarget = false;
        }

        /// <summary>키 조각(E · F)이 말풍선에 꽉 끼지 않게. 처음 크기일 때만 줄인다.</summary>
        public bool EnsureSmallKeys() {
            bool changed = false;
            foreach (var cap in new[] { attackCap, elementCap }) {
                if (cap == null || cap.rectTransform.sizeDelta != new Vector2(30f, 18f)) {
                    continue;
                }
                cap.rectTransform.sizeDelta = new Vector2(22f, 14f);
                var key = cap.GetComponentInChildren<Text>(true);
                key.rectTransform.sizeDelta = cap.rectTransform.sizeDelta;
                key.fontSize = 10;
                changed = true;
            }
            return changed;
        }

        private RectTransform Row(string name, float y, out Image cap, out Text key, out Text action) {
            var row = UiKit.Area(bubble, name, new Vector2(0f, 1f), new Vector2(4f, y), new Vector2(142f, 18f));
            cap = UiKit.Box(row, "Key", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(30f, 18f), UiKit.Paper);
            cap.raycastTarget = false;
            key = UiKit.Label(cap.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 18f), 11, TextAnchor.MiddleCenter, new Color(0.08f, 0.08f, 0.11f));
            UiKit.SetOutline(key, false);
            action = UiKit.Label(row, "Action", new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(108f, 18f), 11, TextAnchor.MiddleLeft, UiKit.Paper);
            return row;
        }

        private void HidePrompt() {
            frame.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);
        }

        private void ShowPrompt(InteractionPrompt p) {
            var cam = Camera.main;
            var parent = (RectTransform)bubble.parent;
            if (cam == null || !Local(parent, cam, p.Center - p.Size / 2f, out var min) || !Local(parent, cam, p.Center + p.Size / 2f, out var max)) {
                HidePrompt();
                return;
            }
            frame.gameObject.SetActive(true);
            bubble.gameObject.SetActive(true);
            frame.anchoredPosition = (min + max) / 2f;
            frame.sizeDelta = max - min;
            bubble.anchoredPosition = new Vector2((min.x + max.x) / 2f, max.y + 4f);

            bool touch = Game.I.TouchControls.Enabled;
            bool hasAttack = p.Attack.Length > 0, hasElement = p.Element.Length > 0, hasInfo = p.Info.Length > 0;
            attackRow.gameObject.SetActive(hasAttack || hasInfo);
            attackCap.gameObject.SetActive(hasAttack);
            SetKey(attackKey, touch ? "공격" : "F");
            attackText.text = hasAttack ? p.Attack : p.Info;
            elementRow.gameObject.SetActive(hasElement);
            SetKey(elementKey, touch ? "속성" : "E");
            elementText.text = p.Element;
            // 말풍선은 글 길이만큼만
            float width = 0f;
            if (hasAttack || hasInfo) {
                width = Fit(attackRow, attackCap.gameObject.activeSelf ? attackCap : null, attackKey, attackText);
            }
            if (hasElement) {
                width = Mathf.Max(width, Fit(elementRow, elementCap, elementKey, elementText));
            }
            bubble.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            // 한 줄뿐이면 첫 줄 자리에 올린다
            bool two = (hasAttack || hasInfo) && hasElement;
            elementRow.anchoredPosition = new Vector2(elementRow.anchoredPosition.x, two ? -23f : -3f);
            bubble.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, two ? 44f : 24f);
        }

        // 키 조각은 한 글자면 정사각형. 돌려주는 값은 이 줄에 필요한 말풍선 너비
        private static float Fit(RectTransform row, Image cap, Text key, Text action) {
            float x = 0f;
            if (cap != null) {
                float height = cap.rectTransform.sizeDelta.y;
                float width = Mathf.Max(height, Mathf.Ceil(key.preferredWidth) + 4f);
                cap.rectTransform.sizeDelta = new Vector2(width, height);
                key.rectTransform.sizeDelta = cap.rectTransform.sizeDelta;
                x = width + 5f;
            }
            float text = Mathf.Ceil(action.preferredWidth) + 1f;
            action.rectTransform.anchoredPosition = new Vector2(x, action.rectTransform.anchoredPosition.y);
            action.rectTransform.sizeDelta = new Vector2(text, action.rectTransform.sizeDelta.y);
            row.sizeDelta = new Vector2(x + text, row.sizeDelta.y);
            return row.anchoredPosition.x * 2f + x + text + 2f;
        }

        private static void SetKey(Text key, string label) {
            if (key.text != label) {
                key.text = label;
            }
        }

        private static bool Local(RectTransform parent, Camera cam, Vector2 world, out Vector2 local) {
            Vector2 screen = cam.WorldToScreenPoint(world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out local);
        }

        public void OpenKitchen() {
            Open(true);
        }

        public void OpenShop() {
            Open(false);
        }

        /// <summary>수집 도감을 연다. 닫으면 afterClose 를 부른다 (일시정지 창에서 왔으면 거기로 돌아가게).</summary>
        public void OpenBook(System.Action afterClose = null) {
            this.afterClose = afterClose;
            Open(false, true);
        }

        private System.Action afterClose;

        /// <summary>도감 글 칸이 없으면 만든다. 새로 만들면 true.</summary>
        /// <summary>요리 · 팔기 · 수집 도감도 상점처럼 제목 띠와 칸으로 나눈다. 이미 있으면 그대로.</summary>
        public bool EnsureFrame() {
            var top = new Vector2(0.5f, 1f);
            return root != null && ScreenFrame.Ensure(root.transform,
                new ScreenFrame.Section("Note Box", top, new Vector2(0f, -45f), new Vector2(580f, 22f)),
                new ScreenFrame.Section("Grid Box", top, new Vector2(0f, -68f), new Vector2(604f, 244f)));
        }

        /// <summary>도리 상점: 가진 것을 오늘 저울 시세로 바로 판다.</summary>
        public void OpenDori() {
            Open(false, false, true);
        }

        private void Open(bool asKitchen, bool asBook = false, bool asDori = false) {
            kitchen = asKitchen;
            book = asBook;
            dori = asDori;
            gameObject.SetActive(true);
            Build();
            Game.I.RequestPause(this);
            root.SetActive(true);
            HidePrompt();
            Refresh();
            UiKit.Select(closeButton);
        }

        public void Close() {
            if (!IsOpen) {
                return;
            }
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            Game.I.ReleasePause(this);
            Game.I.ShowCooked();
            var back = afterClose;
            afterClose = null;
            back?.Invoke();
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
            var prompt = g.Running && !g.Paused && !g.Build.IsOpen && !g.Dialogue.IsOpen ? g.PromptFor(g.Players[0].Position) : null;
            if (prompt == null) {
                HidePrompt();
            } else {
                ShowPrompt(prompt);
            }
        }

        private void Refresh() {
            var g = Game.I;
            var life = g.Life;
            actions.Clear();
            var labels = new string[buttons.Length];
            var enabled = new bool[buttons.Length];
            if (bookList != null) {
                bookList.gameObject.SetActive(false);   // 예전 글 칸 — 카드 격자로 바뀌어 쓰지 않는다
            }
            if (bookGrid != null) {
                bookGrid.gameObject.SetActive(book);
            }
            if (book) {
                EmptyCard.Show(root.transform, false, "", "");
                heading.text = "수집 도감";
                noteText.text = $"얻은 수 {LivingService.CountFound(g.Found)}/{LivingService.CollectionSize}";
                clearButton.gameObject.SetActive(false);
                foreach (var button in buttons) {
                    button.gameObject.SetActive(false);
                }
                ShowBookGrid(g.Found, g.Keepsakes, g.Forge);
                return;
            }
            heading.text = kitchen ? "모닥불 요리" : dori ? "도리 상점" : "진열대";
            clearButton.gameObject.SetActive(!kitchen && !dori && life.Stall.Count > 0);
            int n = 0;
            if (dori) {
                int shop = g.Village.PowerOf("shop");
                int day = g.DayNight.Clock.Day;
                for (var id = ItemId.Strawberry; id <= ItemId.Seafish && n < buttons.Length; id++) {
                    var item = id;
                    int count = LifeService.CountOf(life, item);
                    if (count <= 0) {
                        continue;
                    }
                    int price = ScaleService.Price(LifeService.SellPrice(item, shop), item, day, g.Data.Scale);
                    int percent = ScaleService.PercentOf(item, day, g.Data.Scale);
                    string mark = percent >= g.Data.Scale.HighPercent ? " ▲" : percent <= g.Data.Scale.LowPercent ? " ▼" : "";
                    labels[n] = $"{LifeService.NameOf(item)} ×{count}\n{price}G 팔기{mark}";
                    enabled[n] = true;
                    actions.Add(() => g.SellToDori(item));
                    n++;
                }
                noteText.text = n == 0 ? "" : ScaleService.Summary(day, g.Data.Scale).Split('\n')[0];
            } else if (kitchen) {
                // 윗줄부터: 만들기 5개, 그다음 줄부터 먹기 5개
                for (var dish = ItemId.Jam; dish <= ItemId.Pie && n < 8; dish++, n++) {
                    var d = dish;
                    var from = LifeService.IngredientOf(d);
                    labels[n] = $"{LifeService.NameOf(d)} 만들기\n{LifeService.NameOf(from)} {LifeService.CountOf(life, from)}/{LifeService.IngredientCount}";
                    enabled[n] = LifeService.CanCook(life, d);
                    actions.Add(() => g.Cook(d));
                }
                while (n < 8) {
                    actions.Add(null);
                    n++;
                }
                for (var dish = ItemId.Jam; dish <= ItemId.Pie && n < buttons.Length; dish++, n++) {
                    var d = dish;
                    labels[n] = $"{LifeService.NameOf(d)} 먹기\n{Effect(d)} · {LifeService.CountOf(life, d)}개";
                    enabled[n] = LifeService.CountOf(life, d) > 0;
                    actions.Add(() => g.Eat(d));
                }
                noteText.text = life.Buff < 0 ? "요리는 재료 2개. 음식 효과는 하나만, 잠들면 사라져요" : $"지금 효과: {Effect((ItemId)life.Buff)}";
            } else {
                int shop = g.Village.PowerOf("shop");
                for (var id = ItemId.Strawberry; id <= ItemId.Seafish && n < buttons.Length; id++) {
                    var item = id;
                    int count = LifeService.CountOf(life, item);
                    if (count <= 0) {
                        continue;
                    }
                    labels[n] = $"{LifeService.NameOf(item)} ×{count}\n{LifeService.SellPrice(item, shop)}G 진열";
                    enabled[n] = life.Stall.Count < LifeService.StallSlots;
                    actions.Add(() => g.Display(item));
                    n++;
                }
                var names = new List<string>();
                int total = 0;
                foreach (var id in life.Stall) {
                    names.Add(LifeService.NameOf(id));
                    total += LifeService.SellPrice(id, shop);
                }
                noteText.text = names.Count == 0 ? (n == 0 ? "" : "진열한 물건은 잠들 때 팔려요")
                    : $"진열 {names.Count}/{LifeService.StallSlots}: {string.Join(", ", names)} · 내일 {total}G";
            }
            bool isEmpty = !kitchen && n == 0;   // 상점 · 진열대에 올릴 물건이 하나도 없을 때만
            EmptyCard.Show(root.transform, isEmpty, EmptyCard.TitleFor(dori), EmptyCard.HintFor(dori));
            for (int i = 0; i < buttons.Length; i++) {
                bool used = labels[i] != null;
                buttons[i].gameObject.SetActive(used);
                if (used) {
                    CardButton.ApplyPlain(buttons[i]);   // 씬에 놓인 칸도 처음 쓸 때 카드 모양으로
                    UiKit.SetButtonText(buttons[i], labels[i]);
                    CardButton.SetUsable(buttons[i], enabled[i]);
                }
            }
        }

        private const float BookGridTop = 70f, BookGridWidth = 596f, BookCardHeight = 74f;   // 구역 칸이 없는 화면의 기본값
        private const int BookColumns = 10;   // 26칸 + 야간 재료 4칸 = 30칸 → 세 줄
        private RectTransform bookGrid;

        /// <summary>수집 도감 카드 격자를 다시 그린다 (얻은 것이 바뀌었을 수 있어 열 때마다).</summary>
        private void ShowBookGrid(int found, int keepsakes, Erth.Domain.Model.ForgeState forge) {
            if (bookGrid != null) {
                Destroy(bookGrid.gameObject);
            }
            bookGrid = null;
            var cards = CodexCards.Collection(found, keepsakes);
            cards.AddRange(CodexCards.Night(forge));
            // 틀의 "Grid Box" 칸이 있으면 그 안에 맞추고, 없으면 기본 자리
            var gridBox = root.transform.Find("Grid Box") as RectTransform;
            if (gridBox == null) {
                bookGrid = CodexGrid.Build(root.transform, "Book Grid", BookGridTop, BookGridWidth, BookColumns, BookCardHeight, cards);
                return;
            }
            var fit = CodexGrid.FitTo(LocalRect((RectTransform)root.transform, gridBox), cards.Count, BookColumns);
            bookGrid = CodexGrid.Build(root.transform, "Book Grid", fit.Top, fit.Width, BookColumns, fit.CardHeight, cards);
        }

        // 구역 칸의 사각형을 루트 위 가운데 기준 좌표로
        private static Rect LocalRect(RectTransform space, RectTransform box) {
            var corners = new Vector3[4];
            box.GetWorldCorners(corners);
            Vector2 min = space.InverseTransformPoint(corners[0]), max = space.InverseTransformPoint(corners[2]);
            float topY = space.rect.yMax;
            return Rect.MinMaxRect(min.x, min.y - topY, max.x, max.y - topY);
        }

        private static string Effect(ItemId dish) {
            switch (dish) {
                case ItemId.Jam: return "체력 2 회복";
                case ItemId.Soup: return "최대 체력 +1";
                case ItemId.Bread: return "이동 +10%";
                case ItemId.Stirfry: return "마나 회복 +50%";
                default: return "공격 +1";
            }
        }
    }
}
