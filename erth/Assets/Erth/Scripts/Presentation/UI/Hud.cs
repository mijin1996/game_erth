using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.Player;
using Erth.Village;
using Erth.Fx;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>플레이 중 화면 정보: 목표, 체력, 자원, 시계, 무기, 건설 막대, 쓰러짐, 알림, 수호자 체력.</summary>
    public sealed class Hud : MonoBehaviour {
        private const float ToastSeconds = 2.6f;

        /// <summary>한 플레이어의 체력·무기·쓰러짐 표시 (하이어라키에서 고치는 조각).</summary>
        [Serializable]
        public sealed class PlayerPanel {
            public GameObject Root;
            public Text Name;
            public Image Hp;
            public Text Weapon;
            public Image WeaponIcon;
            public Image Mana;
            public Text Magic;
            public DownedBanner Down;
        }

        [Header("화면 조각 (하이어라키에서 고치기 — 값·글자는 코드가 덮어쓰지 않는 것만 그대로 둔다)")]
        public Canvas canvas;
        public Text questTitle, questText, clock, eventText, toast, woodText, stoneText, goldText, villageText;
        public Image woodIcon, stoneIcon, goldIcon;
        [Header("오늘의 의뢰 (왼쪽 · 접기)")]
        public GameObject requestBox;
        public Text requestTitle;
        public Text[] requestRows;
        public Button requestToggle;
        [Header("플레이어 카드 (1P · 2P)")]
        public PlayerPanel[] panels;
        [Header("수호자 체력")]
        public GameObject bossBar;
        public Image bossFill;
        [Header("Lv 토글 (오른쪽 위) · 목표 다시 보기")]
        public Button lvToggle;
        public GameObject lvPanel;
        public Text lvResources;
        public Button objectiveButton;
        public Button objectiveClose;
        public Button objectivePrev, objectiveNext;
        [Header("설정 (PC · 오른쪽 아래 — 일시정지 메뉴)")]
        public Button settingsButton;
        [Header("오늘의 의뢰 메시지 아이콘")]
        public Button questButton;
        public Text questCount;
        public GameObject questDot;   // 오늘 의뢰를 아직 안 열어 봤으면 켜진다

        private const float ObjectiveSeconds = 6f, ResourceSeconds = 2f;
        private bool lvOpen, questOpen, objectivePinned;
        private int questSeenDay = -1;
        private int objectiveBack;   // 0 = 지금 목표, 1 = 바로 전에 끝낸 것
        private float objectiveTimer, resourceTimer;
        private string shownObjective, shownResources;
        private RectTransform requestRect;
        private Vector2 requestHome, questHome, resourceHome;
        private RectTransform resourceBar;

        private BuildBarView buildBar;
        private bool bound;
        private readonly Queue<string> toasts = new Queue<string>();
        private float toastTimer;

        private void Awake() {
            Build();
        }

        public void Build() {
            if (canvas == null) {
                canvas = UiKit.MakeCanvas(transform, "HudCanvas", 10);
                CreateLayout(canvas.transform);
            }
            if (bound) {
                return;
            }
            bound = true;
            EnsureCompactLayout();
            EnsureQuestIcon();
            EnsureEnvelope();
            EnsureObjectiveClose();
            EnsureSettingsButton();
            EnsureObjectiveArrows();
            Bind();
            BindBuildBar(canvas.transform);
            Show(false);
        }

        /// <summary>HUD 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양).</summary>
        public void CreateLayout(Transform t) {
            var quest = UiKit.Box(t, "Quest", new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(230f, 40f), UiKit.Panel);
            questTitle = UiKit.Label(quest.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(214f, 16f), 11, TextAnchor.UpperLeft, UiKit.Gold, "목표");
            questText = UiKit.Label(quest.transform, "Text", new Vector2(0f, 1f), new Vector2(8f, -19f), new Vector2(214f, 18f), 12, TextAnchor.UpperLeft, UiKit.Paper, "이야기 목표가 여기 보여요");
            panels = new[] { MakePanel(t, 0, new Vector2(6f, -52f)), MakePanel(t, 1, new Vector2(6f, -96f)) };
            BuildRequests(t);

            // 자원: 게임 속 줍는 그림(나무 · 돌 · 골드)을 아이콘으로
            var res = UiKit.Box(t, "Resources", new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(214f, 44f), UiKit.Panel);
            woodText = ResourceChip(res.transform, "wood", 8f, out woodIcon);
            stoneText = ResourceChip(res.transform, "stone", 58f, out stoneIcon);
            goldText = ResourceChip(res.transform, "gold", 108f, out goldIcon);
            villageText = UiKit.Label(res.transform, "Village", new Vector2(0f, 1f), new Vector2(160f, -5f), new Vector2(50f, 16f), 11, TextAnchor.UpperLeft, UiKit.Gold, "마을 Lv1");
            eventText = UiKit.Label(res.transform, "Event", new Vector2(0f, 1f), new Vector2(6f, -45f), new Vector2(202f, 14f), 10, TextAnchor.MiddleCenter, UiKit.Gold, "행사까지 6일");
            clock = UiKit.Label(res.transform, "Clock", new Vector2(0f, 1f), new Vector2(6f, -23f), new Vector2(202f, 17f), 11, TextAnchor.MiddleCenter, UiKit.Paper, "봄 1일 · 08:00 아침");

            var toastBox = UiKit.Area(t, "Toast", new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(420f, 22f));
            toast = UiKit.Label(toastBox, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 22f), 13, TextAnchor.MiddleCenter, UiKit.Gold);

            bossBar = UiKit.Area(t, "Boss", new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(240f, 18f)).gameObject;
            UiKit.Label(bossBar.transform, "Name", new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(240f, 12f), 10, TextAnchor.LowerCenter, UiKit.Paper, "숲의 수호자 — 재에 물든 마음");
            bossFill = UiKit.Bar(bossBar.transform, "Hp", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 8f), UiKit.Bad);
            EnsureCompactLayout();
            EnsureQuestIcon();
            EnsureEnvelope();
            EnsureObjectiveClose();
            EnsureSettingsButton();
            EnsureObjectiveArrows();
        }

        /// <summary>끝낸 목표를 넘겨 보는 &lt; &gt;. 없을 때만 더한다.</summary>
        public bool EnsureObjectiveArrows() {
            if (objectivePrev != null) {
                return false;
            }
            var box = questTitle.transform.parent;
            objectivePrev = UiKit.MakeButton(box, "Prev", new Vector2(1f, 1f), new Vector2(-45f, -3f), new Vector2(18f, 14f), "<", null);
            objectiveNext = UiKit.MakeButton(box, "Next", new Vector2(1f, 1f), new Vector2(-24f, -3f), new Vector2(18f, 14f), ">", null);
            return true;
        }

        /// <summary>마우스로 일시정지 메뉴(설정 · 하루 켜기/끄기)를 여는 버튼. 없을 때만 더한다.</summary>
        public bool EnsureSettingsButton() {
            if (settingsButton != null) {
                return false;
            }
            var t = canvas != null ? canvas.transform : questTitle.transform.parent.parent;
            settingsButton = UiKit.MakeButton(t, "Settings Button", new Vector2(1f, 0f), new Vector2(-6f, 6f), new Vector2(40f, 20f), "설정", null);
            return true;
        }

        /// <summary>목표 창의 닫기(X). 없을 때만 더한다.</summary>
        public bool EnsureObjectiveClose() {
            if (objectiveClose != null) {
                return false;
            }
            objectiveClose = UiKit.MakeButton(questTitle.transform.parent, "Close", new Vector2(1f, 1f), new Vector2(-3f, -3f), new Vector2(18f, 14f), "X", null);
            return true;
        }

        /// <summary>목표 창은 ! 버튼 자리에서 열린다 — 하이어라키에서 ! 를 옮기면 창도 따라간다.</summary>
        public void PlaceObjective() {
            var mark = (RectTransform)objectiveButton.transform;
            var box = (RectTransform)questTitle.transform.parent;
            box.anchorMin = mark.anchorMin;
            box.anchorMax = mark.anchorMax;
            box.pivot = mark.pivot;
            box.anchoredPosition = mark.anchoredPosition;
        }

        // ---------- 얇은 배치 ----------
        /// <summary>
        /// 체력은 왼쪽 위, 목표는 위 가운데(잠깐), 자원은 필요할 때, 날짜 · 행사는 Lv 토글 안, 의뢰는 그 아래.
        /// Lv 토글이 없는(예전에 놓은) 화면만 한 번 옮긴다 — 그 뒤 하이어라키에서 고친 값은 그대로 둔다.
        /// </summary>
        public bool EnsureCompactLayout() {
            if (lvToggle != null) {
                return false;
            }
            var t = canvas != null ? canvas.transform : questTitle.transform.parent.parent;
            var topRight = new Vector2(1f, 1f);

            for (int i = 0; i < panels.Length; i++) {
                var p = panels[i];
                Put(p.Root.transform, new Vector2(0f, 1f), new Vector2(6f, -6f - i * 36f), new Vector2(124f, 32f));
                Put(p.Hp.transform.parent, new Vector2(0f, 1f), new Vector2(6f, -15f), new Vector2(112f, 6f));
                Put(p.Mana.transform.parent, Vector2.zero, new Vector2(6f, 3f), new Vector2(64f, 5f));
            }

            var res = woodText.transform.parent;
            Put(res, topRight, new Vector2(-88f, -6f), new Vector2(154f, 20f));
            float x = 6f;
            foreach (var (icon, text) in new[] { (woodIcon, woodText), (stoneIcon, stoneText), (goldIcon, goldText) }) {
                Put(icon.transform, new Vector2(0f, 1f), new Vector2(x, -4f), new Vector2(12f, 12f));
                Put(text.transform, new Vector2(0f, 1f), new Vector2(x + 15f, -3f), new Vector2(34f, 14f));
                text.fontSize = 11;
                x += 50f;
            }

            lvToggle = UiKit.MakeButton(t, "Lv Toggle", topRight, new Vector2(-6f, -6f), new Vector2(76f, 20f), "Lv1 ▼", null);
            UiKit.Ghost(lvToggle);
            var old = villageText;
            villageText = lvToggle.GetComponentInChildren<Text>(true);
            villageText.fontSize = 12;
            villageText.color = UiKit.Gold;
            if (old != null) {
                if (Application.isPlaying) {
                    Destroy(old.gameObject);
                } else {
                    DestroyImmediate(old.gameObject);
                }
            }

            var panel = UiKit.Box(t, "Lv Panel", topRight, new Vector2(-6f, -30f), new Vector2(160f, 52f), UiKit.Panel);
            lvPanel = panel.gameObject;
            clock.transform.SetParent(panel.transform, false);
            Put(clock.transform, new Vector2(0f, 1f), new Vector2(6f, -3f), new Vector2(148f, 15f));
            clock.fontSize = 10;
            eventText.transform.SetParent(panel.transform, false);
            Put(eventText.transform, new Vector2(0f, 1f), new Vector2(6f, -18f), new Vector2(148f, 14f));
            lvResources = UiKit.Label(panel.transform, "Resources", new Vector2(0f, 1f), new Vector2(6f, -34f), new Vector2(148f, 14f), 10, TextAnchor.MiddleCenter, UiKit.Paper, "나무 0 · 돌 0 · 골드 0");

            var request = requestBox.transform;
            Put(request, topRight, new Vector2(-6f, -30f), new Vector2(160f, 62f));
            Put(requestTitle.transform, new Vector2(0f, 1f), new Vector2(8f, -3f), new Vector2(110f, 14f));
            foreach (var row in requestRows) {
                var r = row.rectTransform;
                r.sizeDelta = new Vector2(148f, 14f);
                row.fontSize = 10;
            }

            Put(questTitle.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(230f, 36f));
            Put(toast.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(420f, 22f));
            objectiveButton = UiKit.MakeButton(t, "Objective Button", new Vector2(0f, 1f), new Vector2(6f, -80f), new Vector2(22f, 18f), "!", null);
            return true;
        }

        /// <summary>오늘의 의뢰는 평소에 편지 아이콘만 두고, 누르면 그 아래에 항목을 편다. 없을 때만 더한다.</summary>
        public bool EnsureQuestIcon() {
            if (questButton != null) {
                return false;
            }
            var t = canvas != null ? canvas.transform : questTitle.transform.parent.parent;
            var topRight = new Vector2(1f, 1f);
            questButton = UiKit.MakeButton(t, "Quest Button", topRight, new Vector2(-6f, -30f), new Vector2(44f, 20f), "", null);
            UiKit.Ghost(questButton);
            var face = questButton.transform;
            questCount = UiKit.Label(face, "Count", new Vector2(0f, 1f), new Vector2(23f, -2f), new Vector2(20f, 16f), 10, TextAnchor.MiddleCenter, UiKit.Gold, "0/3");
            Put(requestBox.transform, topRight, new Vector2(-6f, -54f), new Vector2(160f, 62f));
            return true;
        }

        /// <summary>편지 봉투(테두리 · 접힌 선)와 새 의뢰 빨간 점. 예전 모양은 지우고 한 번만 그린다.</summary>
        public bool EnsureEnvelope() {
            var face = questButton.transform;
            if (face.Find("Envelope Border") != null) {
                return false;
            }
            for (int i = face.childCount - 1; i >= 0; i--) {
                var old = face.GetChild(i);
                if (old.name == "Envelope" || old.name.StartsWith("Flap ")) {
                    if (Application.isPlaying) {
                        old.gameObject.SetActive(false);
                        Destroy(old.gameObject);
                    } else {
                        DestroyImmediate(old.gameObject);
                    }
                }
            }
            var ink = Pal.Hex("#1a1c2c");
            const float X = 3f, Y = -3f, W = 20f, H = 14f;
            Mark(face, "Envelope Border", new Vector2(X, Y), new Vector2(W, H), ink);
            Mark(face, "Envelope Paper", new Vector2(X + 1f, Y - 1f), new Vector2(W - 2f, H - 2f), UiKit.Paper);
            // 위 뚜껑은 진하게(V), 아래 접힌 선은 옅게
            for (int k = 0; k < 9; k++) {
                float dy = Mathf.Round(k * 0.75f);
                Mark(face, "Fold Left " + k, new Vector2(X + 1f + k, Y - 1f - dy), new Vector2(2f, 1f), ink);
                Mark(face, "Fold Right " + k, new Vector2(X + W - 3f - k, Y - 1f - dy), new Vector2(2f, 1f), ink);
            }
            var shade = Pal.Hex("#94a0b8");
            for (int k = 0; k < 5; k++) {
                float dy = Mathf.Round(k * 0.8f);
                Mark(face, "Crease Left " + k, new Vector2(X + 1f + k, Y - H + 2f + dy), new Vector2(1f, 1f), shade);
                Mark(face, "Crease Right " + k, new Vector2(X + W - 2f - k, Y - H + 2f + dy), new Vector2(1f, 1f), shade);
            }
            var dot = UiKit.Area(face, "New Dot", new Vector2(0f, 1f), new Vector2(X + W - 4f, Y + 3f), new Vector2(7f, 7f));
            Mark(dot, "Rim Wide", new Vector2(0f, -1f), new Vector2(7f, 5f), ink);
            Mark(dot, "Rim Tall", new Vector2(1f, 0f), new Vector2(5f, 7f), ink);
            Mark(dot, "Red", new Vector2(1f, -1f), new Vector2(5f, 5f), Pal.Hex("#e8432f"));
            questDot = dot.gameObject;
            return true;
        }

        private static void Mark(Transform parent, string name, Vector2 pos, Vector2 size, Color color) {
            var img = UiKit.Area(parent, name, new Vector2(0f, 1f), pos, size).gameObject.AddComponent<Image>();
            color.a = 1f;
            img.color = color;
            img.raycastTarget = false;
        }

        private static void Put(Transform piece, Vector2 anchor, Vector2 pos, Vector2 size) {
            var r = (RectTransform)piece;
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        // 실행 때 코드가 하는 일: 단추 잇기, 코드로 그리는 그림 끼우기, 처음엔 숨길 것 숨기기
        private void Bind() {
            requestToggle.onClick.AddListener(() => {
                Sfx.Click();
                questOpen = false;
            });
            questButton.onClick.AddListener(() => {
                Sfx.Click();
                questOpen = !questOpen;
            });
            questHome = ((RectTransform)questButton.transform).anchoredPosition;
            lvToggle.onClick.AddListener(() => {
                Sfx.Click();
                lvOpen = !lvOpen;
            });
            objectiveButton.onClick.AddListener(() => {
                Sfx.Click();
                objectivePinned = true;
                Game.I.ShowGoalHint();
            });
            objectiveClose.onClick.AddListener(() => {
                Sfx.Click();
                objectivePinned = false;
                objectiveTimer = 0f;
                objectiveBack = 0;
            });
            objectivePrev.onClick.AddListener(() => Browse(1));
            objectiveNext.onClick.AddListener(() => Browse(-1));
            PlaceObjective();
            settingsButton.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.Overlays.TogglePause();
            });
            requestRect = requestBox.GetComponent<RectTransform>();
            requestHome = requestRect.anchoredPosition;   // 하이어라키에 놓인 자리
            lvPanel.SetActive(false);
            // Lv 를 펼치면 글자 줄 대신 바깥의 자원 띠를 그대로 안으로 가져온다
            lvResources.gameObject.SetActive(false);
            var lv = (RectTransform)lvPanel.transform;
            lv.sizeDelta = new Vector2(lv.sizeDelta.x, Mathf.Max(lv.sizeDelta.y, 58f));
            resourceBar = (RectTransform)woodText.transform.parent;
            resourceHome = resourceBar.anchoredPosition;   // 하이어라키에 놓인 자리
            resourceBar.SetAsLastSibling();                // Lv 칸 위에 그린다
            woodIcon.sprite = WorldArt.Pickup("wood");
            stoneIcon.sprite = WorldArt.Pickup("stone");
            goldIcon.sprite = WorldArt.Pickup("gold");
            foreach (var bar in new[] { bossFill }) {
                bar.sprite = WorldArt.Pixel();
            }
            foreach (var p in panels) {
                p.Hp.sprite = WorldArt.Pixel();
                p.Mana.sprite = WorldArt.Pixel();
                p.Down.bleed.sprite = WorldArt.Pixel();
                p.Down.revive.sprite = WorldArt.Pixel();
                p.WeaponIcon.enabled = false; // 첫 갱신 전 흰 칸이 보이지 않게
                p.Down.gameObject.SetActive(false);
            }
            toast.text = "";
            requestBox.SetActive(false);
            bossBar.SetActive(false);
            FitOneLine(questText);
        }

        // 긴 목표는 상자 밖으로 넘치지 않게 글자를 줄인다 (씬의 글자 크기가 가장 큰 크기)
        private static void FitOneLine(Text text) {
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextForBestFit = true;
        }

        private void BuildRequests(Transform t) {
            var box = UiKit.Box(t, "Requests", new Vector2(0f, 1f), new Vector2(6f, -140f), new Vector2(230f, 66f), UiKit.Panel);
            requestBox = box.gameObject;
            requestTitle = UiKit.Label(box.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -3f), new Vector2(170f, 14f), 11, TextAnchor.UpperLeft, UiKit.Gold, "오늘의 의뢰");
            requestToggle = UiKit.MakeButton(box.transform, "Toggle", new Vector2(1f, 1f), new Vector2(-4f, -3f), new Vector2(22f, 14f), "X", null);
            requestRows = new Text[DailyRequestService.SlotCount];
            string[] sample = { "나무 모으기  0/10  (+8)", "몬스터 정화  0/15  (+12)", "탄 스치기  0/20  (+12)" };
            for (int i = 0; i < requestRows.Length; i++) {
                requestRows[i] = UiKit.Label(box.transform, "Row" + (i + 1), new Vector2(0f, 1f), new Vector2(8f, -18f - i * 14f), new Vector2(214f, 14f), 11, TextAnchor.UpperLeft, UiKit.Paper, sample[i]);
            }
        }

        private void UpdateRequests(Game g) {
            var r = g.Requests;
            bool any = r.Slots.Count > 0;
            questButton.gameObject.SetActive(any);
            requestBox.SetActive(any && questOpen);
            if (!any) {
                return;
            }
            int done = 0;
            foreach (var slot in r.Slots) {
                done += slot.IsDone ? 1 : 0;
            }
            questCount.text = $"{done}/{r.Slots.Count}";
            if (questOpen) {
                questSeenDay = g.DayNight.Clock.Day;
            }
            questDot.SetActive(questSeenDay != g.DayNight.Clock.Day);
            int rowsShown = r.Slots.Count;
            // 항목 수만큼 높이만 바꾼다 — 너비 · 위치는 하이어라키에서 고친 그대로
            requestBox.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 20f + rowsShown * 14f);
            UiKit.SetButtonText(requestToggle, "X");
            for (int i = 0; i < requestRows.Length; i++) {
                bool show = i < rowsShown;
                requestRows[i].gameObject.SetActive(show);
                if (!show) {
                    continue;
                }
                var slot = r.Slots[i];
                var spec = DailyRequestService.SpecOf(slot.Kind);
                requestRows[i].text = slot.IsDone ? $"완료  {spec.Label}" : $"{spec.Label}  {slot.Progress}/{spec.Target}  (+{spec.Reward})";
                requestRows[i].color = slot.IsDone ? UiKit.Good : UiKit.Paper;
            }
        }

        private static Text ResourceChip(Transform parent, string res, float x, out Image icon) {
            icon = UiKit.Picture(parent, res + "Icon", new Vector2(0f, 1f), new Vector2(x, -5f), new Vector2(14f, 14f), WorldArt.Pickup(res));
            return UiKit.Label(parent, res, new Vector2(0f, 1f), new Vector2(x + 16f, -5f), new Vector2(34f, 16f), 12, TextAnchor.UpperLeft, UiKit.Paper, "0");
        }

        private static PlayerPanel MakePanel(Transform parent, int index, Vector2 pos) {
            var p = new PlayerPanel();
            var box = UiKit.Box(parent, "Player" + (index + 1), new Vector2(0f, 1f), pos, new Vector2(150f, 40f), UiKit.Panel);
            p.Root = box.gameObject;
            p.Name = UiKit.Label(box.transform, "Name", new Vector2(0f, 1f), new Vector2(6f, -2f), new Vector2(80f, 13f), 10, TextAnchor.UpperLeft, index == 0 ? UiKit.Gold : Pal.Hex("#73eff7"), index == 0 ? "하루" : "2P");
            p.Weapon = UiKit.Label(box.transform, "Weapon", new Vector2(1f, 1f), new Vector2(-20f, -2f), new Vector2(50f, 13f), 10, TextAnchor.UpperRight, UiKit.Paper, "검");
            p.WeaponIcon = UiKit.Picture(box.transform, "WeaponIcon", new Vector2(1f, 1f), new Vector2(-5f, -2f), new Vector2(13f, 13f), null);
            p.Hp = UiKit.Bar(box.transform, "Hp", new Vector2(0f, 1f), new Vector2(6f, -17f), new Vector2(138f, 7f), UiKit.Good);
            p.Mana = UiKit.Bar(box.transform, "Mana", new Vector2(0f, 0f), new Vector2(6f, 4f), new Vector2(80f, 6f), Pal.Hex("#6fb0ff"));
            p.Magic = UiKit.Label(box.transform, "Magic", new Vector2(1f, 0f), new Vector2(-6f, 1f), new Vector2(60f, 12f), 9, TextAnchor.LowerRight, Pal.Hex("#bfe8ff"));
            p.Down = DownedBanner.Create(parent, "Down" + (index + 1), new Vector2(0f, 40f - index * 44f));
            return p;
        }

        // 씬에 놓인 건설 막대를 잇는다 (씬에 없으면 새로 만든다)
        private void BindBuildBar(Transform t) {
            buildBar = FindFirstObjectByType<BuildBarView>(FindObjectsInactive.Include);
            if (buildBar == null) {
                buildBar = BuildBarView.Create(t, Game.I.Data.Buildings);
            }
            var scaler = buildBar.GetComponentInParent<CanvasScaler>(true);
            scaler.referenceResolution = UiKit.ReferenceResolution;
            scaler.matchWidthOrHeight = UiKit.MatchWidthOrHeight;
            var defs = Game.I.Data.Buildings;
            foreach (var slot in buildBar.slots) {
                for (int i = 0; i < defs.Count; i++) {
                    if (defs[i].Id == slot.buildingId) {
                        int index = i;
                        slot.GetComponent<Button>().onClick.AddListener(() => {
                            Sfx.Click();
                            Game.I.Build.Select(index);
                        });
                    }
                }
            }
            buildBar.Wire();
            buildBar.Show(false);
        }

        // ---------- 외부 호출 ----------
        public void Show(bool on) {
            canvas.gameObject.SetActive(on);
            if (!on) {
                buildBar.Show(false);
            }
        }

        /// <summary>대화 중에는 목표 · 체력 · 자원 같은 정보를 가려 글에 집중하게 한다.</summary>
        public void Concentrate(bool on) {
            canvas.enabled = !on;
            // 건설 막대는 따로 놓인 캔버스라 같이 가린다 (열려 있는 상태는 그대로 두고 그리기만 끈다)
            var barCanvas = buildBar != null ? buildBar.GetComponentInParent<Canvas>(true) : null;
            if (barCanvas != null) {
                barCanvas.enabled = !on;
            }
        }

        public void Toast(string text) {
            if (toasts.Count < 4 && !toasts.Contains(text) && toast.text != text) {
                toasts.Enqueue(text);
            }
        }

        public void ShowBuildBar(bool on) {
            buildBar.Show(on);
            if (on) {
                buildBar.SetTouch(Game.I.TouchControls.Enabled);
                RefreshBuildBar();
            }
        }

        public void RefreshBuildBar() {
            var g = Game.I;
            foreach (var slot in buildBar.slots) {
                for (int i = 0; i < g.Data.Buildings.Count; i++) {
                    var def = g.Data.Buildings[i];
                    if (def.Id != slot.buildingId) {
                        continue;
                    }
                    int lv = g.Village.LevelOf(def.Id);
                    slot.label.text = def.Name;
                    slot.level.text = def.IsDeco ? $"x{g.Village.Count(def.Id)}" : lv > 0 ? $"Lv{lv}" : "";
                    bool on = i == g.Build.Index;
                    UiKit.Highlight(slot.GetComponent<Button>(), on);
                    if (on) {
                        buildBar.detail.text = $"{def.Name}: {def.Desc}  ·  " +
                            (g.TouchControls.Enabled ? "공격 = 설치/강화, 건설 = 닫기" : "F = 설치/강화, Q = 다음, Z = 닫기");
                    }
                }
            }
        }

        public void SetBuildInfo(string text) {
            buildBar.info.text = text;
        }

        // ---------- 매 프레임 ----------
        private void Update() {
            var g = Game.I;
            if (g == null || !g.Running || !canvas.gameObject.activeSelf) {
                return;
            }
            var (title, objective) = g.Director.QuestText();
            questTitle.text = title;
            questText.text = objective;
            string wood = g.Wallet.Get("wood").ToString(), stone = g.Wallet.Get("stone").ToString(), gold = g.Wallet.Get("gold").ToString();
            woodText.text = wood;
            stoneText.text = stone;
            goldText.text = gold;
            lvResources.text = $"나무 {wood} · 돌 {stone} · 골드 {gold}";
            var dn = g.DayNight;
            int h = Mathf.FloorToInt(dn.Hour);
            int m = Mathf.FloorToInt((dn.Hour - h) * 60f);
            string phase = DayClockService.PhaseName(DayClockService.Phase(dn.Clock, g.Data.DayNight.Clock));
            clock.text = $"{DayClockService.SeasonName(dn.Clock.Day)} {DayClockService.DayOfSeason(dn.Clock.Day)}일 · {h:00}:{m:00} {phase}";
            int until = SeasonEventService.DaysUntilEvent(dn.Clock.Day);
            eventText.text = until == 0 ? "오늘 행사!" : $"행사까지 {until}일";
            bool alert = g.InvasionUnlocked && (g.Phase == DayPhase.Dusk || g.Phase == DayPhase.Night);
            clock.color = alert ? UiKit.Bad : UiKit.Paper;
            if (g.Invasion.IsActive) {
                clock.text += $" · 침공 {g.Invasion.WaveNumber}/{g.Invasion.TotalWaves}";
            } else if (alert && g.Phase == DayPhase.Dusk) {
                clock.text += " · 침공 예고";
            }
            UpdateLv(g, alert);
            for (int i = 0; i < 2; i++) {
                UpdatePanel(panels[i], g.Players[i]);
            }
            UpdateRequests(g);
            UpdateBoss();
            UpdateObjective(g, title + objective);
            UpdateResources(g);
            UpdateToast();
            // 터치 화면에는 일시정지 버튼이 따로 있고, 건설 중에는 아래를 건설 막대가 쓴다
            settingsButton.gameObject.SetActive(!g.TouchControls.Enabled && !g.Build.IsOpen);
        }

        // 침공 예고 · 침공 중에는 시각이 보여야 해서 저절로 펼친다
        private void UpdateLv(Game g, bool alert) {
            bool open = lvOpen || alert || g.Invasion.IsActive;
            lvPanel.SetActive(open);
            villageText.text = $"Lv{g.Village.VillageLevel} {(open ? "▲" : "▼")}";
            float down = open ? ((RectTransform)lvPanel.transform).rect.height + 4f : 0f;
            requestRect.anchoredPosition = requestHome - new Vector2(0f, down);
            ((RectTransform)questButton.transform).anchoredPosition = questHome - new Vector2(0f, down);
        }

        // 넘겨 보는 동안은 X 를 누를 때까지 열어 둔다
        private void Browse(int step) {
            Sfx.Click();
            objectiveBack = Mathf.Max(0, objectiveBack + step);
            objectivePinned = true;
        }

        private void ShowHistory(Game g) {
            var done = g.DoneObjectives();
            objectiveBack = Mathf.Min(objectiveBack, done.Count);
            objectivePrev.gameObject.SetActive(done.Count > 0);
            objectiveNext.gameObject.SetActive(done.Count > 0);
            objectivePrev.interactable = objectiveBack < done.Count;
            objectiveNext.interactable = objectiveBack > 0;
            if (objectiveBack > 0) {
                int index = done.Count - objectiveBack;
                questTitle.text = $"끝낸 목표 {index + 1}/{done.Count}";
                questText.text = "☑ " + done[index];
            }
        }

        // 목표는 새로 생기거나 바뀔 때 잠깐 뜬다. ! 를 누르면 X 를 누를 때까지 열어 둔다
        private void UpdateObjective(Game g, string now) {
            if (now != shownObjective) {
                shownObjective = now;
                objectiveTimer = ObjectiveSeconds;
                objectiveBack = 0;
            } else if (objectiveTimer > 0f && canvas.enabled && !g.Paused) {
                objectiveTimer -= Time.deltaTime;
            }
            bool show = (objectivePinned || objectiveTimer > 0f) && !bossBar.activeSelf;
            questTitle.transform.parent.gameObject.SetActive(show);
            if (show) {
                ShowHistory(g);
            }
            objectiveButton.gameObject.SetActive(!show && !bossBar.activeSelf);
        }

        // 자원은 필요할 때만: 바뀐 직후, 건설 중, 상점 · 밭 앞
        private void UpdateResources(Game g) {
            string now = lvResources.text;
            if (shownResources != null && now != shownResources) {
                resourceTimer = ResourceSeconds;
            } else if (resourceTimer > 0f) {
                resourceTimer -= Time.deltaTime;
            }
            shownResources = now;
            var me = g.Players[0].Position;
            bool need = g.Build.IsOpen || g.Wardrobe.NearShop(me) || g.FieldNear(me) != null;
            bool inPanel = lvPanel.activeSelf;
            var lv = (RectTransform)lvPanel.transform;
            resourceBar.anchoredPosition = inPanel ? lv.anchoredPosition - new Vector2(3f, lv.sizeDelta.y - 23f) : resourceHome;
            resourceBar.gameObject.SetActive(inPanel || need || resourceTimer > 0f);
        }

        private void UpdatePanel(PlayerPanel p, PlayerController pc) {
            bool visible = pc != null && !pc.Hidden;
            p.Root.SetActive(visible);
            p.Down.gameObject.SetActive(visible && pc.IsDown);
            if (!visible) {
                return;
            }
            p.Name.text = pc.DisplayName + (pc.IsAi ? " (AI)" : "");
            p.Hp.fillAmount = pc.MaxHp == 0 ? 0f : (float)pc.Hp / pc.MaxHp;
            var g = Game.I;
            p.Weapon.text = g.Data.FindWeapon(pc.WeaponId)?.Label ?? pc.WeaponId;
            p.WeaponIcon.sprite = HeroArt.WeaponIdle(pc.WeaponId);
            p.WeaponIcon.enabled = true;
            var el = g.LearnedMagic.Count > 0 ? g.Data.Magic.FindElement(pc.Caster.Element) : null;
            p.Mana.transform.parent.gameObject.SetActive(el != null);
            p.Magic.text = el == null ? "" : el.Spell;
            if (el != null) {
                p.Mana.fillAmount = pc.Caster.Mana.Max == 0 ? 0f : pc.Caster.Mana.Current / pc.Caster.Mana.Max;
                p.Mana.color = Pal.Hex(el.Colors[2]);
            }
            if (pc.IsDown) {
                p.Down.Show(pc.DisplayName, pc.Downed.BleedLeft, pc.Downed.BleedRatio, pc.Downed.ReviveRatio, !Game.I.Partner(pc).Hidden);
            }
        }

        private void UpdateBoss() {
            Enemy boss = Enemy.All.Find(e => e != null && e.IsBoss);
            bool engaged = false;
            if (boss != null) {
                var me = Game.I.NearestActive(boss.Position);
                engaged = me != null && Vector2.Distance(me.Position, boss.Position) < 9f;
                bossFill.fillAmount = (float)boss.Hp / Mathf.Max(1, boss.Def.Hp);
            }
            bossBar.SetActive(engaged);
        }

        private void UpdateToast() {
            if (toastTimer > 0f) {
                toastTimer -= Time.unscaledDeltaTime;
                var c = toast.color;
                c.a = Mathf.Clamp01(toastTimer * 2f);
                toast.color = c;
                return;
            }
            if (toasts.Count == 0) {
                toast.text = "";
                return;
            }
            toast.text = toasts.Dequeue();
            toastTimer = ToastSeconds;
        }
    }
}
