using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Fx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 건설 막대: 두 줄의 건물 칸 + 할 일 · 비용 + 설명. 조각은 씬(Play)에 놓여 있고, 화면 폭에 맞춰 전체 자리만 잡는다.
    /// </summary>
    public sealed class BuildBarView : MonoBehaviour {
        private const int Columns = 7;
        private const float MaxWidth = 628f;
        public const float Height = 142f;
        private const float OldGridHeight = 78f, GridHeight = 106f;   // 칸이 두 줄 — 한 줄 53, 칸 높이 51 (그림 · 이름 · 능력 두 줄)
        private const float Margin = 6f;
        private const float CollapsedHeight = 20f;
        private const float TouchTop = 50f;     // 터치: 위쪽 자원 표시 아래
        private const float TouchRight = 64f;   // 터치: 건설 · 일시정지 버튼 자리

        public RectTransform bar;
        public Text info;
        public Text detail;
        public BuildSlot[] slots = new BuildSlot[0];
        public Button toggle;
        public Button move;

        private bool touchLayout, wired;

        public bool Collapsed { get; private set; }

        /// <summary>데이터에 건물이 늘었으면 칸을 더한다 (놓인 칸은 그대로). 더했으면 true.</summary>
        public bool AddMissingSlots(IReadOnlyList<BuildingSpec> buildings) {
            if (slots.Length == 0 || slots.Length >= buildings.Count) {
                return false;
            }
            var grid = (RectTransform)slots[0].transform.parent;
            var all = new List<BuildSlot>(slots);
            for (int i = slots.Length; i < buildings.Count; i++) {
                all.Add(Slot(grid, buildings[i], i));
            }
            slots = all.ToArray();
            return true;
        }

        public static BuildBarView Create(Transform parent, IReadOnlyList<BuildingSpec> buildings) {
            var view = UiKit.Stretch(parent, "Build Bar").gameObject.AddComponent<BuildBarView>();
            view.bar = UiKit.Box(view.transform, "Bar", new Vector2(0.5f, 0f), new Vector2(0f, Margin), new Vector2(MaxWidth, Height), UiKit.Panel).rectTransform;
            view.info = Line(view.bar, "Info", -3f, 11, UiKit.Gold, "집 짓기 · 나무 6");
            view.detail = Line(view.bar, "Detail", -18f, 10, UiKit.Paper, "집: 체력 +2/Lv");
            var grid = UiKit.Area(view.bar, "Grid", Vector2.zero, Vector2.zero, Vector2.zero);
            grid.anchorMax = new Vector2(1f, 0f);
            grid.pivot = new Vector2(0.5f, 0f);
            grid.offsetMin = new Vector2(Margin, 3f);
            grid.offsetMax = new Vector2(-Margin, 3f + GridHeight);
            view.slots = new BuildSlot[buildings.Count];
            for (int i = 0; i < buildings.Count; i++) {
                view.slots[i] = Slot(grid, buildings[i], i);
            }
            view.EnsureToggle();
            view.EnsureMove();
            view.EnsureSlotParts();
            return view;
        }

        /// <summary>터치 화면은 아래에 조작 버튼이 있어 위에 붙인다.</summary>
        public void SetTouch(bool touch) {
            var area = (RectTransform)bar.parent;
            float room = area.rect.width - Margin - (touch ? TouchRight : Margin);
            var anchor = touch ? new Vector2(0f, 1f) : new Vector2(0.5f, 0f);
            bar.anchorMin = bar.anchorMax = bar.pivot = anchor;
            bar.anchoredPosition = touch ? new Vector2(Margin, -TouchTop) : new Vector2(0f, Margin);
            bar.sizeDelta = new Vector2(Mathf.Min(MaxWidth, room), Collapsed ? CollapsedHeight : Height);
            touchLayout = touch;
            RefreshToggle();
        }

        /// <summary>접기 버튼이 없으면 만든다 (씬에 이미 있으면 그대로). 새로 만들었으면 true.</summary>
        public bool EnsureToggle() {
            if (toggle != null) {
                return false;
            }
            toggle = UiKit.MakeButton(bar, "Toggle", new Vector2(1f, 1f), new Vector2(-3f, -2f), new Vector2(16f, 16f), "∨", null);
            return true;
        }

        /// <summary>막대 왼쪽 위의 큰 옮기기 버튼은 쓰지 않는다 — 옮기기는 지은 건물 칸에 있다. 씬에 남은 것은 숨기기만.</summary>
        public bool EnsureMove() {
            if (move == null || !move.gameObject.activeSelf) {
                return false;
            }
            move.gameObject.SetActive(false);
            return true;
        }

        /// <summary>칸마다 능력 한 줄과 작은 옮기기 표시가 없으면 만든다 (씬에 있으면 그대로). 옛 기본 높이의 칸 격자만 키운다. 더했으면 true.</summary>
        public bool EnsureSlotParts() {
            bool changed = false;
            if (slots.Length > 0) {
                var grid = (RectTransform)slots[0].transform.parent;
                if (Mathf.Approximately(grid.offsetMax.y - grid.offsetMin.y, OldGridHeight)) {
                    grid.offsetMax = new Vector2(grid.offsetMax.x, grid.offsetMin.y + GridHeight);
                    changed = true;
                }
            }
            foreach (var slot in slots) {
                changed |= AddSlotParts(slot);
            }
            return changed;
        }

        private static bool AddSlotParts(BuildSlot slot) {
            bool changed = false;
            var rect = (RectTransform)slot.transform;
            if (slot.ability == null) {
                var found = rect.Find("Ability");
                if (found == null) {
                    PlaceName(slot.label);   // 능력 줄이 없던 옛 칸: 이름을 그림 아래로 한 번만 옮긴다 (이후 씬 값은 그대로)
                    found = AbilityLine(rect).transform;
                }
                slot.ability = found.GetComponent<Text>();
                changed = true;
            }
            if (slot.move == null) {
                var found = rect.Find("Move");
                slot.move = found != null ? found.GetComponent<Button>() : MoveMark(rect);
                changed = true;
            }
            return changed;
        }

        // 칸 높이 51: 그림(위 2~22) → 이름(23~33) → 능력(33~51, 두 줄)
        private static void PlaceName(Text label) {
            label.fontSize = 9;
            label.alignment = TextAnchor.UpperCenter;
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0f, -33f);
            label.rectTransform.offsetMax = new Vector2(0f, -23f);
        }

        private static Text AbilityLine(RectTransform slot) {
            var line = UiKit.Label(slot, "Ability", new Vector2(0.5f, 1f), new Vector2(0f, -33f), new Vector2(0f, 18f), 8, TextAnchor.UpperCenter, UiKit.Paper);
            var r = line.rectTransform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.offsetMin = new Vector2(2f, -51f);
            r.offsetMax = new Vector2(-2f, -33f);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.SetOutline(line, false);
            return line;
        }

        // 지은 건물 칸 왼쪽 위 모서리의 작은 옮기기 표시
        private static Button MoveMark(RectTransform slot) {
            var button = UiKit.MakeButton(slot, "Move", new Vector2(0f, 1f), new Vector2(1f, -1f), new Vector2(26f, 11f), "옮기기", null);
            button.GetComponentInChildren<Text>().fontSize = 8;
            button.gameObject.SetActive(false);
            return button;
        }

        /// <summary>버튼을 잇는다 (실행할 때 한 번).</summary>
        public void Wire() {
            EnsureToggle();
            UiKit.Square(toggle, 16f);
            EnsureMove();
            EnsureSlotParts();
            if (wired) {
                return;
            }
            wired = true;
            foreach (var slot in slots) {
                var id = slot.buildingId;
                slot.move.onClick.AddListener(() => {
                    Sfx.Click();
                    Game.I.Build.MoveBuilding(id);
                    EventSystem.current?.SetSelectedGameObject(null);
                });
            }
            toggle.onClick.AddListener(() => {
                Sfx.Click();
                SetCollapsed(!Collapsed);
                // 버튼이 선택된 채면 점프 키(Space)가 다시 누른다
                EventSystem.current?.SetSelectedGameObject(null);
            });
        }

        /// <summary>접으면 할 일 · 비용 한 줄만 남겨 놓을 자리가 보이게 한다.</summary>
        public void SetCollapsed(bool on) {
            Collapsed = on;
            detail.gameObject.SetActive(!on);
            if (slots.Length > 0) {
                slots[0].transform.parent.gameObject.SetActive(!on);
            }
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, on ? CollapsedHeight : Height);
            RefreshToggle();
        }

        // 글자는 막대가 움직일 방향 (아래에 붙으면 접기 = ∨, 위에 붙으면 접기 = ∧)
        private void RefreshToggle() {
            if (toggle != null) {
                UiKit.SetButtonText(toggle, Collapsed != touchLayout ? "∧" : "∨");
            }
        }

        public void Show(bool on) {
            bar.gameObject.SetActive(on);
        }

        private static Text Line(RectTransform parent, string name, float y, int size, Color color, string text) {
            var t = UiKit.Label(parent, name, new Vector2(0f, 1f), Vector2.zero, Vector2.zero, size, TextAnchor.UpperCenter, color, text);
            var r = t.rectTransform;
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.offsetMin = new Vector2(Margin, y - 14f);
            r.offsetMax = new Vector2(-Margin, y);
            return t;
        }

        private static BuildSlot Slot(RectTransform grid, BuildingSpec spec, int index) {
            int column = index % Columns, row = index / Columns;
            var button = UiKit.MakeButton(grid, spec.Id, Vector2.zero, Vector2.zero, Vector2.zero, spec.Name, null);
            var r = (RectTransform)button.transform;
            r.anchorMin = new Vector2(column / (float)Columns, row == 0 ? 0.5f : 0f);
            r.anchorMax = new Vector2((column + 1) / (float)Columns, row == 0 ? 1f : 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(1f, 1f);
            r.offsetMax = new Vector2(-1f, -1f);

            var label = button.GetComponentInChildren<Text>();

            var icon = UiKit.Picture(button.transform, "Icon", new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(30f, 20f), WorldArt.Building(spec.Id, 1));
            var level = UiKit.Label(button.transform, "Level", new Vector2(1f, 1f), new Vector2(-2f, -1f), new Vector2(26f, 10f), 8, TextAnchor.UpperRight, UiKit.Paper);

            var slot = button.gameObject.AddComponent<BuildSlot>();
            slot.buildingId = spec.Id;
            slot.icon = icon;
            slot.label = label;
            slot.level = level;
            AddSlotParts(slot);
            return slot;
        }
    }
}
