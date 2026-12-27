using System.Collections.Generic;
using Erth.Domain.Service;
using Erth.Fx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 마을 인정 창 모음: 아침 편지 · 오늘 마을이 이만큼 컸어요(정산 다음 쪽) · 광장 게시판 · 비석 · 마을 이름 짓기.
    /// 창 조각은 씬에 놓여 있고(erth → 빠진 창 씬에 만들기) 여기서는 글 채우기와 열고 닫기만 한다. 씬에 없는 창만 실행 때 만든다.
    /// 노란 테두리는 쓰지 않는다 — 창은 어두운 판 하나.
    /// </summary>
    public sealed class VillageScreens : MonoBehaviour {
        public const string CanvasName = "VillageCanvas";
        public const string LetterName = "Letter Panel";
        public const string GrowthName = "Growth Panel";
        public const string BoardName = "Board Panel";
        public const string MonumentName = "Monument Panel";
        public const string NamingName = "Naming Panel";
        private const string CardName = "Card";
        private const string HeadingName = "Heading";
        private const string RowsName = "Rows";
        private const string CloseName = "Close";
        private const string OkName = "Ok";
        private const int CanvasOrder = 62;
        private const float RowHeight = 24f;
        private const float RowTop = 54f;
        private const int NameMax = 8;
        private static readonly Color Dim = new Color(0.06f, 0.06f, 0.1f, 0.82f);
        private static readonly Color HeartColor = new Color(1f, 0.56f, 0.64f, 1f);
        private static readonly Color Muted = new Color(0.58f, 0.69f, 0.76f, 1f);

        private Canvas canvas;
        private GameObject letter, growth, board, monument, naming;
        private InputField nameField;
        private RectTransform stageRow;
        private bool bound;

        public bool IsOpen => Active(letter) || Active(growth) || Active(board) || Active(monument) || Active(naming);

        /// <summary>마지막으로 창을 닫은 프레임 (같은 키가 바로 다른 동작으로 이어지지 않게).</summary>
        public int ClosedFrame { get; private set; } = -10;

        private static bool Active(GameObject go) => go != null && go.activeSelf;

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
            foreach (var w in new[] { letter, growth, board, monument, naming }) {
                w.SetActive(false);
                UiKit.SnapHome(w);
            }
            Hook(letter, CloseName, () => Close(letter));
            Hook(growth, OkName, () => Close(growth));
            Hook(board, CloseName, () => Close(board));
            Hook(board, "Rename", OpenNaming);
            Hook(monument, CloseName, () => Close(monument));
            Hook(naming, OkName, ApplyName);
            Hook(naming, CloseName, () => Close(naming));
        }

        // ---------- 씬에 놓기 / 없으면 만들기 ----------
        /// <summary>빠진 창을 만든다. 씬에 있는 것은 그대로 둔다. 새로 만든 것이 있으면 true.</summary>
        public bool EnsurePieces() {
            int before = transform.GetComponentsInChildren<Transform>(true).Length;
            var found = transform.Find(CanvasName);
            canvas = found != null ? found.GetComponent<Canvas>() : UiKit.MakeCanvas(transform, CanvasName, CanvasOrder);
            var t = canvas.transform;
            letter = Window(t, LetterName, "편지", new Vector2(380f, 190f), c => {
                MakeText(c, "Body", new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(340f, 120f), 13, TextAnchor.UpperLeft, UiKit.Paper);
                Quiet(c, CloseName, "X");
            });
            growth = Window(t, GrowthName, "오늘 마을이 이만큼 컸어요", new Vector2(420f, 300f), c => {
                UiKit.Area(c, RowsName, new Vector2(0.5f, 1f), new Vector2(0f, -RowTop), new Vector2(380f, 200f));
                MakeButton(c, OkName, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(200f, 30f), "아침 시작");
            });
            board = Window(t, BoardName, "오늘의 마을", new Vector2(360f, 260f), c => {
                UiKit.Area(c, RowsName, new Vector2(0.5f, 1f), new Vector2(0f, -RowTop), new Vector2(320f, 130f));
                MakeButton(c, "Rename", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(200f, 26f), "마을 이름 바꾸기");
                Quiet(c, CloseName, "X");
            });
            monument = Window(t, MonumentName, "마을 비석", new Vector2(340f, 240f), c => {
                UiKit.Area(c, RowsName, new Vector2(0.5f, 1f), new Vector2(0f, -RowTop), new Vector2(300f, 170f));
                Quiet(c, CloseName, "X");
            });
            naming = Window(t, NamingName, "마을 이름", new Vector2(360f, 210f), c => {
                MakeText(c, "Hint", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(320f, 36f), 11, TextAnchor.UpperCenter, Muted);
                MakeInput(c);
                MakeButton(c, OkName, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(140f, 28f), "정하기");
                Quiet(c, CloseName, "X");
            });
            nameField = naming.GetComponentInChildren<InputField>(true);
            return transform.GetComponentsInChildren<Transform>(true).Length != before;
        }

        private static GameObject Window(Transform canvas, string name, string heading, Vector2 size, System.Action<Transform> fill) {
            var found = canvas.Find(name);
            if (found != null) {
                return found.gameObject;
            }
            var screen = UiKit.Fill(canvas, name, Dim);
            var card = UiKit.Box(screen.transform, CardName, new Vector2(0.5f, 0.5f), Vector2.zero, size, UiKit.Panel);
            UiKit.Label(card.transform, HeadingName, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(size.x - 40f, 24f), 16, TextAnchor.MiddleCenter, UiKit.Gold, heading);
            fill(card.transform);
            return screen.gameObject;
        }

        private static Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color) {
            var t = UiKit.Label(parent, name, anchor, pos, size, fontSize, align, color);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private static Button MakeButton(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string text) {
            return UiKit.MakeButton(parent, name, anchor, pos, size, text, null);
        }

        private static void Quiet(Transform card, string name, string text) {
            var b = UiKit.MakeButton(card, name, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(26f, 26f), text, null);
            UiKit.DockClose(b, 6f, 26f);
        }

        private void MakeInput(Transform card) {
            var box = UiKit.Box(card, "Name Input", new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(240f, 32f), UiKit.Paper);
            var text = UiKit.Label(box.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(226f, 26f), 15, TextAnchor.MiddleCenter, UiKit.Ink);
            UiKit.SetOutline(text, false);
            text.supportRichText = false;
            var hint = UiKit.Label(box.transform, "Placeholder", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(226f, 26f), 13, TextAnchor.MiddleCenter, new Color(0.35f, 0.35f, 0.4f, 0.8f), "마을 이름 (8자까지)");
            UiKit.SetOutline(hint, false);
            var field = box.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = NameMax;
        }

        private static void Hook(GameObject window, string child, System.Action action) {
            var t = window.transform.Find(CardName + "/" + child);
            var b = t != null ? t.GetComponent<UnityEngine.UI.Button>() : null;
            if (b == null) {
                return;
            }
            b.onClick.AddListener(() => {
                Erth.Fx.Sfx.Click();
                action();
            });
        }

        // ---------- 열기 · 닫기 ----------
        private void Open(GameObject window) {
            Build();
            if (Game.I != null) {   // 편집 화면(테스트 · 렌더)에는 게임이 없다
                Game.I.RequestPause(window);
            }
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            var ok = window.transform.Find(CardName + "/" + OkName) ?? window.transform.Find(CardName + "/" + CloseName);
            if (ok != null) {
                UiKit.Select(ok.GetComponent<UnityEngine.UI.Button>());
            }
        }

        private void Close(GameObject window) {
            if (!Active(window)) {
                return;
            }
            window.SetActive(false);
            ClosedFrame = Time.frameCount;
            if (Game.I != null) {
                Game.I.ReleasePause(window);
            }
        }

        private static Text In(GameObject window, string path) {
            return window.transform.Find(CardName + "/" + path).GetComponent<Text>();
        }

        public void ShowLetter(string from, string text) {
            Build();
            In(letter, HeadingName).text = from;
            In(letter, "Body").text = text;
            Open(letter);
        }

        public void ShowBoard(string heading, IReadOnlyList<VillageLine> lines) {
            Build();
            In(board, HeadingName).text = heading;
            FillRows(board, lines);
            Open(board);
        }

        public void ShowMonument(string heading, IReadOnlyList<VillageLine> lines) {
            Build();
            In(monument, HeadingName).text = heading;
            FillRows(monument, lines);
            Open(monument);
        }

        /// <summary>정산 다음 쪽. 단계가 오른 날(isStageUp)은 첫 줄이 반짝이고 소리가 난다.</summary>
        public void ShowGrowth(string heading, IReadOnlyList<VillageLine> lines, bool isStageUp) {
            Build();
            In(growth, HeadingName).text = heading;
            FillRows(growth, lines);
            Open(growth);
            if (isStageUp && Game.I != null) {
                Game.I.Sfx.Play(SoundBank.Upgrade);
            }
        }

        public void ShowNaming(string current) {
            Build();
            nameField.text = current ?? "";
            string fallback = Game.I != null ? Game.I.DefaultVillageName : "○○의 마을";
            In(naming, "Hint").text = "1~8자예요. 비우면 \"" + fallback + "\"가 돼요";
            Open(naming);
            nameField.Select();
        }

        private void OpenNaming() {
            Close(board);
            ShowNaming(Game.I.VillageNameTyped);
        }

        private void ApplyName() {
            var g = Game.I;
            g.RenameVillage(nameField.text);
            Close(naming);
            g.Hud.Toast($"마을 이름은 {g.VillageDisplayName}이에요");
        }

        // ---------- 줄 그리기 ----------
        private void FillRows(GameObject window, IReadOnlyList<VillageLine> lines) {
            var rows = window.transform.Find(CardName + "/" + RowsName);
            for (int i = rows.childCount - 1; i >= 0; i--) {
                Destroy(rows.GetChild(i).gameObject);
            }
            stageRow = null;
            var width = ((RectTransform)rows).sizeDelta.x;
            for (int i = 0; i < lines.Count; i++) {
                DrawRow((RectTransform)rows, lines[i], i, width);
            }
        }

        private void DrawRow(RectTransform rows, VillageLine line, int index, float width) {
            var row = UiKit.Area(rows, "Row " + (index + 1), new Vector2(0.5f, 1f), new Vector2(0f, -index * RowHeight), new Vector2(width, RowHeight - 2f));
            var dot = UiKit.Box(row, "Dot", new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(7f, 7f), MarkColor(line.Kind));
            dot.raycastTarget = false;
            bool isBar = line.Percent >= 0;
            float textWidth = isBar ? width * 0.5f : width - 24f;
            int size = line.Kind == "stage" ? 15 : 13;
            var label = UiKit.Label(row, "Text", new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(textWidth, RowHeight - 2f), size, TextAnchor.MiddleLeft, TextColor(line.Kind), line.Text);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (isBar) {
                var bar = UiKit.Bar(row, "Bar", new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(width * 0.42f, 11f), UiKit.Good);
                bar.rectTransform.parent.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
                bar.fillAmount = line.Percent / 100f;
            }
            if (line.Kind == "stage" && stageRow == null) {
                stageRow = row;
            }
        }

        private static Color MarkColor(string kind) {
            switch (kind) {
                case "stage":
                case "title":
                case "stageDay": return UiKit.Gold;
                case "friend": return HeartColor;
                case "progress":
                case "max": return UiKit.Good;
                default: return Muted;
            }
        }

        private static Color TextColor(string kind) {
            return kind == "stage" || kind == "title" ? UiKit.Gold : kind == "quiet" || kind == "none" ? Muted : UiKit.Paper;
        }

        // ---------- 키 · 연출 ----------
        private void Update() {
            if (stageRow != null && Active(growth)) {
                stageRow.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f));   // 단계 오름 줄이 두근두근
            }
            if (!IsOpen || (nameField != null && nameField.isFocused)) {
                return;
            }
            var kb = Keyboard.current;
            bool confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            foreach (var pad in Gamepad.all) {
                confirm |= pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
            }
            if (!confirm || Time.frameCount == ClosedFrame) {
                return;
            }
            foreach (var w in new[] { growth, letter, board, monument, naming }) {
                if (Active(w)) {
                    Close(w);
                    return;
                }
            }
        }
    }
}
