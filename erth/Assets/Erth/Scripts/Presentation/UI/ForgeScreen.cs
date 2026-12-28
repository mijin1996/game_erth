using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 대장간 창: 대장간 앞에서 공격 키(클릭)로 열린다. 들고 있는 무기의 다음 강화와 드는 값을 보여 주고 `주문` 한 번으로 주문한다.
    /// 창 조각은 씬에 놓여 있고(erth → 빠진 창 씬에 만들기) 여기서는 글 채우기와 열고 닫기만 한다. 씬에 없는 조각만 실행 때 만든다.
    /// </summary>
    public sealed class ForgeScreen : MonoBehaviour {
        public const string CanvasName = "ForgeCanvas";
        public const string PanelName = "Forge Panel";
        private const string CardName = "Card";
        private const string HeadingName = "Heading";
        private const string TitleName = "Title";
        private const string AttackName = "Attack";
        private const string RowsName = "Rows";
        private const string StatusName = "Status";
        private const string OrderName = "Order";
        private const string CloseName = "Close";
        private const int CanvasOrder = 62;
        private const float RowHeight = 24f;
        private static readonly Vector2 CardSize = new Vector2(340f, 250f);
        private static readonly Color Dim = new Color(0.06f, 0.06f, 0.1f, 0.82f);
        private static readonly Color Muted = new Color(0.58f, 0.69f, 0.76f, 1f);

        private Canvas canvas;
        private GameObject panel;
        private bool bound;

        public bool IsOpen => panel != null && panel.activeSelf;

        /// <summary>마지막으로 창을 닫은 프레임 (닫는 키가 바로 창을 다시 열지 않게).</summary>
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            Build();
        }

        public void Build() {
            if (bound) {
                return;
            }
            bound = true;
            EnsurePieces();
            UiKit.FillMissingFonts(canvas.transform);   // 글꼴 없이 구워진 창도 글자가 보이게
            panel.SetActive(false);
            UiKit.SnapHome(panel);
            Hook(CloseName, Close);
            Hook(OrderName, Order);
        }

        // ---------- 씬에 놓기 / 없으면 만들기 ----------
        /// <summary>빠진 조각을 만든다. 씬에 있는 것은 그대로 둔다. 새로 만든 것이 있으면 true.</summary>
        public bool EnsurePieces() {
            int before = transform.GetComponentsInChildren<Transform>(true).Length;
            var found = transform.Find(CanvasName);
            canvas = found != null ? found.GetComponent<Canvas>() : UiKit.MakeCanvas(transform, CanvasName, CanvasOrder);
            var window = canvas.transform.Find(PanelName);
            if (window == null) {
                var screen = UiKit.Fill(canvas.transform, PanelName, Dim);
                var card = UiKit.Box(screen.transform, CardName, new Vector2(0.5f, 0.5f), Vector2.zero, CardSize, UiKit.Panel);
                MakeCard(card.transform);
                window = screen.transform;
            }
            panel = window.gameObject;
            return transform.GetComponentsInChildren<Transform>(true).Length != before;
        }

        private static void MakeCard(Transform card) {
            UiKit.Label(card, HeadingName, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(CardSize.x - 40f, 24f), 16, TextAnchor.MiddleCenter, UiKit.Gold, "대장간");
            UiKit.Label(card, TitleName, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(CardSize.x - 40f, 24f), 15, TextAnchor.MiddleCenter, UiKit.Paper);
            UiKit.Label(card, AttackName, new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(CardSize.x - 40f, 20f), 12, TextAnchor.MiddleCenter, Muted);
            UiKit.Area(card, RowsName, new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(CardSize.x - 60f, 3 * RowHeight));
            UiKit.Label(card, StatusName, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(CardSize.x - 40f, 22f), 13, TextAnchor.MiddleCenter, UiKit.Gold);
            UiKit.MakeButton(card, OrderName, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(160f, 30f), "주문", null);
            var close = UiKit.MakeButton(card, CloseName, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(26f, 26f), "X", null);
            UiKit.DockClose(close, 6f, 26f);
        }

        private void Hook(string child, System.Action action) {
            var t = panel.transform.Find(CardName + "/" + child);
            var b = t != null ? t.GetComponent<Button>() : null;
            if (b == null) {
                return;
            }
            b.onClick.AddListener(() => {
                Erth.Fx.Sfx.Click();
                action();
            });
        }

        // ---------- 열기 · 닫기 · 주문 ----------
        public void Open(ForgeSheet sheet) {
            Build();
            Fill(sheet);
            if (!IsOpen) {
                if (Game.I != null) {   // 편집 화면(테스트 · 렌더)에는 게임이 없다
                    Game.I.RequestPause(panel);
                }
                panel.SetActive(true);
                panel.transform.SetAsLastSibling();
            }
            UiKit.Select(OrderButton().interactable ? OrderButton() : CloseButton());
        }

        public void Close() {
            if (!IsOpen) {
                return;
            }
            panel.SetActive(false);
            ClosedFrame = Time.frameCount;
            if (Game.I != null) {
                Game.I.ReleasePause(panel);
            }
        }

        private void Order() {
            if (Game.I == null) {
                return;
            }
            Fill(Game.I.OrderForge());
            UiKit.Select(CloseButton());   // 주문 단추는 꺼지니 선택을 닫기로 옮긴다
        }

        private Button OrderButton() => panel.transform.Find(CardName + "/" + OrderName).GetComponent<Button>();

        private Button CloseButton() => panel.transform.Find(CardName + "/" + CloseName).GetComponent<Button>();

        private Text TextOf(string child) => panel.transform.Find(CardName + "/" + child).GetComponent<Text>();

        // ---------- 글 채우기 ----------
        private void Fill(ForgeSheet sheet) {
            TextOf(TitleName).text = sheet.Title;
            TextOf(AttackName).text = sheet.AttackLine;
            TextOf(StatusName).text = sheet.Status;
            OrderButton().interactable = sheet.CanOrder;
            var rows = (RectTransform)panel.transform.Find(CardName + "/" + RowsName);
            for (int i = rows.childCount - 1; i >= 0; i--) {
                Destroy(rows.GetChild(i).gameObject);
            }
            for (int i = 0; i < sheet.Lines.Count; i++) {
                DrawRow(rows, sheet.Lines[i], i);
            }
        }

        private static void DrawRow(RectTransform rows, ForgeSheet.Line line, int index) {
            var row = UiKit.Area(rows, "Row " + (index + 1), new Vector2(0.5f, 1f), new Vector2(0f, -index * RowHeight), new Vector2(rows.sizeDelta.x, RowHeight - 2f));
            var color = line.IsEnough ? UiKit.Paper : UiKit.Bad;
            UiKit.Label(row, "Name", new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(110f, RowHeight - 2f), 13, TextAnchor.MiddleLeft, color, line.Label);
            UiKit.Label(row, "Amount", new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(130f, RowHeight - 2f), 13, TextAnchor.MiddleRight, color, $"{line.Need} (가진 {line.Have})");
        }

        // ---------- 키 ----------
        private void Update() {
            if (!IsOpen) {
                return;
            }
            var kb = Keyboard.current;
            bool back = kb != null && kb.escapeKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all) {
                back |= pad.buttonEast.wasPressedThisFrame;
            }
            if (back && Time.frameCount != ClosedFrame) {
                Close();
            }
        }
    }
}
