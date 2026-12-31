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
        [Header("플레이어 카드 (1P · 2P)")]
        public PlayerPanel[] panels;
        [Header("수호자 체력")]
        public GameObject bossBar;
        public Image bossFill;
        [Header("Lv 토글 (오른쪽 위) · 목표 다시 보기")]
        public Button lvToggle;
        public GameObject lvPanel;
        public Button objectiveButton;
        public Button objectivePrev, objectiveNext;
        [Header("설정 (PC · 오른쪽 아래 — 일시정지 메뉴)")]
        public Button settingsButton;
        [Header("기록 (설정 버튼 바로 왼쪽 — 기록 창을 게임 중에 연다)")]
        public Button recordButton;
        public const string RecordButtonName = "Record Button";
        public const string RecordIconName = "Record Icon";
        public const float RecordGap = 4f;
        private const float RecordIconSize = 13f;
        [Header("오늘의 의뢰 메시지 아이콘")]
        public Button questButton;
        public Text questCount;
        public Text lvArrow;
        public GameObject questDot;   // 오늘 의뢰를 아직 안 열어 봤으면 켜진다

        private const float PanelMargin = 6f, PanelGap = 2f, LvPanelHeight = 36f;   // 날짜 · 행사 두 줄
        private bool lvOpen, questOpen, objectivePinned;
        private float objectiveWidth;   // 하이어라키의 너비 = 가장 넓을 때
        private string shownObjective;
        private RectTransform requestRect;
        private Vector2 requestHome, questHome, goalHome, objectiveHome;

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
            FitCanvas();   // 창 자리를 캔버스 크기로 정하므로 맨 먼저
            EnsureParts();
            Bind();
            BindBuildBar(canvas.transform);
            if (Application.isPlaying) {
                SafeAreaFitter.Fit(canvas);
                SafeAreaFitter.Fit(buildBar);
            }
            Show(false);
        }

        /// <summary>없는 조각만 만든다. 씬(하이어라키 · 인스펙터)에 놓인 위치 · 크기 · 순서 · 배율은 덮어쓰지 않는다.</summary>
        public void EnsureParts() {
            EnsureCompactLayout();
            EnsureQuestIcon();
            EnsureEnvelope();
            EnsureSettingsButton();
            EnsureGear();
            EnsureObjectiveArrows();
            EnsureSmallMarks();
            EnsureRecordButton();
            EnsureLvArrow();
            EnsureGroups();
        }

        /// <summary>HUD 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양).</summary>
        public void CreateLayout(Transform t) {
            var quest = UiKit.Box(t, "Quest", new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(230f, 40f), UiKit.Panel);
            questTitle = UiKit.Label(quest.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(214f, 16f), 11, TextAnchor.UpperLeft, UiKit.Gold, "목표");
            questText = UiKit.Label(quest.transform, "Text", new Vector2(0f, 1f), new Vector2(8f, -19f), new Vector2(214f, 18f), 12, TextAnchor.UpperLeft, UiKit.Paper, ObjectivePlaceholder);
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
            EnsureSettingsButton();
            EnsureGear();
            EnsureObjectiveArrows();
            EnsureSmallMarks();
            EnsureRecordButton();
            EnsureLvArrow();
            PlaceObjective();   // 묶음으로 옮기면 기준점이 바뀌어 '안 옮긴 창'을 못 알아보니, 먼저 ! 자리에 둔다
            EnsureGroups();
            HudWood.SkinAll(this, null);   // 새로 만드는 HUD 는 나무 틀 (씬에 놓인 HUD 는 메뉴가 입혀 둔다)
        }

        /// <summary>끝낸 목표를 넘겨 보는 &lt; &gt;. 없을 때만 더한다.</summary>
        public bool EnsureGear() {
            var face = settingsButton.transform;
            if (Deep(face, "Gear") != null) {
                return false;
            }
            UiKit.SetButtonText(settingsButton, "");
            ((RectTransform)face).sizeDelta = new Vector2(22f, 20f);
            UiKit.Picture(face, "Gear", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f), WorldArt.Gear());
            return true;
        }

        /// <summary>
        /// 기록 창을 여는 버튼 — 설정 버튼 바로 왼쪽, 같은 크기, 책 그림. 씬에 "Record Button" 이 있으면 그것을 쓰고 위치 · 크기는 덮어쓰지 않는다.
        /// 새로 만들었으면 true.
        /// </summary>
        public bool EnsureRecordButton() {
            if (settingsButton == null) {
                return false;
            }
            var parent = settingsButton.transform.parent;
            if (recordButton == null) {
                var found = parent.Find(RecordButtonName);
                recordButton = found != null ? found.GetComponent<Button>() : null;
            }
            bool created = recordButton == null;
            if (created) {
                var settings = (RectTransform)settingsButton.transform;
                var size = settings.sizeDelta;
                recordButton = UiKit.MakeButton(parent, RecordButtonName, settings.anchorMin,
                    settings.anchoredPosition - new Vector2(size.x + RecordGap, 0f), size, "", null);
            }
            bool iconAdded = Deep(recordButton.transform, RecordIconName) == null;
            if (iconAdded) {
                UiKit.SetButtonText(recordButton, "");
                var sprite = SpriteStore.Find("ui_card_book");
                var icon = UiKit.Picture(recordButton.transform, RecordIconName, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RecordIconSize, RecordIconSize), sprite != null ? sprite : WorldArt.Pixel());
                icon.raycastTarget = false;
            }
            return created || iconAdded;   // 씬에 있던 버튼에 그림만 더한 경우도 저장할 변경이다
        }

        // 목표 버튼은 ! 글자 대신 깃발 그림
        private bool EnsureFlag() {
            if (objectiveButton == null) {
                return false;
            }
            var face = objectiveButton.transform;
            var flag = (Deep(face, "Goal Icon") ?? Deep(face, "Flag"))?.GetComponent<Image>();
            if (flag == null) {
                UiKit.SetButtonText(objectiveButton, "");
                flag = UiKit.Picture(face, "Flag", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f), WorldArt.Flag());
                flag.raycastTarget = false;
                return true;
            }
            if (flag.sprite == null) {
                flag.sprite = WorldArt.Flag();
                return true;
            }
            return false;
        }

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

        // 만들 때의 두 자리(처음 배치 · 얇은 배치)면 손대지 않은 창
        private static bool IsUnmoved(RectTransform box) {
            return (box.anchorMin == new Vector2(0f, 1f) && box.anchoredPosition == new Vector2(6f, -6f))
                || (box.anchorMin == new Vector2(0.5f, 1f) && box.anchoredPosition == new Vector2(0f, -30f));
        }

        private const string ObjectivePlaceholder = "이야기 목표가 여기 보여요";

        /// <summary>편집 화면에서도 게임처럼 보이게: ! 자리에 놓고 예시 목록을 넣는다. 너비는 게임의 가장 큰 너비라 그대로 둔다.</summary>
        public bool EnsureObjectivePreview() {
            if (objectiveButton == null || questText == null) {
                return false;
            }
            var mark = (RectTransform)objectiveButton.transform;
            var box = (RectTransform)questTitle.transform.parent;
            bool changed = IsUnmoved(box) && (box.anchorMin != mark.anchorMin || box.pivot != mark.pivot || box.anchoredPosition != mark.anchoredPosition);
            PlaceObjective();
            if (questText.text != ObjectivePlaceholder) {
                return changed;
            }
            questTitle.text = "숲의 이야기 2/4";
            questText.text = Game.StoryLines(new[] { "언덕 가득 꽃이 피었단다", "곰 아저씨네 빵 냄새", "밤하늘 반딧불이", "숲의 균열과 수호자" },
                new[] { true, true, false, false }, 2, "밤에 숲에서 반딧불이 보기");
            questText.resizeTextForBestFit = false;
            float height = Mathf.Max(18f, Mathf.Ceil(questText.preferredHeight));
            questText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 18f);
            if (objectivePrev != null) {
                objectivePrev.gameObject.SetActive(false);
                objectiveNext.gameObject.SetActive(false);
            }
            return true;
        }

        private void CloseObjective() {
            objectivePinned = false;
            questTitle.transform.parent.gameObject.SetActive(false);
        }

        /// <summary>
        /// 편집하려고 화면 밖에 펼쳐 둔 창(날짜 · 의뢰 · 목표)은 실행 때 누른 아이콘 바로 아래, 아이콘 왼쪽 끝에 맞춰 연다.
        /// 화면 안에 놓은 창은 놓은 자리 그대로. 아이콘의 실제 자리(월드 위치)를 기준으로 한다.
        /// </summary>
        public void DockPanels() {
            if (canvas == null || lvArrow == null) {
                return;
            }
            Canvas.ForceUpdateCanvases();
            var space = (RectTransform)canvas.transform;
            var lvIcon = (RectTransform)lvArrow.transform.parent;
            var requestIcon = (RectTransform)questButton.transform;
            var objectiveIcon = (RectTransform)objectiveButton.transform;
            float top = Mathf.Min(Bounds(space, lvIcon).yMin, Bounds(space, requestIcon).yMin, Bounds(space, objectiveIcon).yMin) - PanelGap;
            var screen = space.rect;
            var docks = new[] { (lvPanel.transform, lvIcon), (requestBox.transform, requestIcon), (questTitle.transform.parent, objectiveIcon) };
            foreach (var (panel, icon) in docks) {
                var window = (RectTransform)panel;
                var now = Bounds(space, window);
                if (now.xMin >= screen.xMin && now.xMax <= screen.xMax && now.yMin >= screen.yMin && now.yMax <= screen.yMax) {
                    continue;
                }
                var target = DockedTopLeft(Bounds(space, icon), top, now.size, screen, PanelMargin);
                window.position += space.TransformVector(new Vector2(target.x - now.xMin, target.y - now.yMax));
            }
        }

        /// <summary>
        /// 열려 있는 날짜 · 편지 · 목표 창이 화면 밖에 있으면 누른 아이콘 아래로 다시 붙인다.
        /// 처음 한 번만 붙이면 창 크기가 정해지기 전이거나 화면 크기가 바뀐 뒤에 어긋나서, 눌러도 아무것도 안 보인다.
        /// </summary>
        private void KeepOpenPanelsOnScreen() {
            if (canvas == null) {
                return;
            }
            if (requestRect == null) {
                requestRect = requestBox.GetComponent<RectTransform>();
            }
            var space = (RectTransform)canvas.transform;
            var screen = space.rect;
            foreach (var panel in new[] { lvPanel.transform, requestBox.transform, questTitle.transform.parent }) {
                if (!panel.gameObject.activeInHierarchy) {
                    continue;
                }
                var now = Bounds(space, (RectTransform)panel);
                if (now.xMin < screen.xMin || now.xMax > screen.xMax || now.yMin < screen.yMin || now.yMax > screen.yMax) {
                    // 붙인 만큼만 기억해 둔 제자리에 더한다 (이미 밀린 값을 제자리로 저장하면 매 프레임 더 밀린다)
                    var goal = (RectTransform)questTitle.transform.parent;
                    var requestBefore = requestRect.anchoredPosition;
                    var goalBefore = goal.anchoredPosition;
                    DockPanels();
                    requestHome += requestRect.anchoredPosition - requestBefore;
                    goalHome += goal.anchoredPosition - goalBefore;
                    return;
                }
            }
        }

        /// <summary>창의 왼쪽 위 자리: 아이콘 왼쪽 끝에 맞추고 화면 가장자리에서 안쪽으로 보정한다. top 은 아이콘 줄 아래 높이.</summary>
        public static Vector2 DockedTopLeft(Rect icon, float top, Vector2 size, Rect screen, float margin) {
            float x = Mathf.Min(icon.xMin, screen.xMax - margin - size.x);
            x = Mathf.Max(x, screen.xMin + margin);
            float y = Mathf.Max(top, screen.yMin + margin + size.y);
            return new Vector2(x, y);
        }

        private static Rect Bounds(RectTransform space, RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            Vector2 min = space.InverseTransformPoint(c[0]), max = space.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>목표 창은 하이어라키에 놓은 자리에서 열린다. 아직 옮기지 않은 창만 ! 버튼 자리에 둔다.</summary>
        public void PlaceObjective() {
            var mark = (RectTransform)objectiveButton.transform;
            var box = (RectTransform)questTitle.transform.parent;
            if (!IsUnmoved(box)) {
                return;
            }
            box.anchorMin = mark.anchorMin;
            box.anchorMax = mark.anchorMax;
            box.pivot = mark.pivot;
            box.anchoredPosition = mark.anchoredPosition;
        }

        // ---------- 얇은 배치 ----------
        /// <summary>
        /// 체력은 왼쪽 위, 목표는 깃발을 누를 때, 자원은 필요할 때, 날짜 · 행사는 Lv 토글 안, 의뢰는 그 아래.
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
                Put(p.Root.transform, new Vector2(0f, 1f), PlayerPanelHome(i), new Vector2(124f, 32f));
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

            var request = requestBox.transform;
            Put(request, topRight, new Vector2(-6f, -30f), new Vector2(160f, 62f));
            Put(requestTitle.transform, new Vector2(0f, 1f), new Vector2(8f, -3f), new Vector2(110f, 14f));
            foreach (var row in requestRows) {
                var r = row.rectTransform;
                r.sizeDelta = new Vector2(148f, 14f);
                row.fontSize = 10;
            }

            Put(questTitle.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(230f, 36f));
            Put(toast.transform.parent, new Vector2(0.5f, 1f), ToastPos, new Vector2(420f, 22f));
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

        private static readonly Vector2 EnvelopeSize = new Vector2(14f, 10f);
        private const int SmallMark = 10;

        /// <summary>작은 버튼의 X &lt; &gt; 글자가 배경에 꽉 끼지 않게. 처음 크기(14)일 때만 줄여 하이어라키에서 고친 값은 둔다.</summary>
        public bool EnsureSmallMarks() {
            bool changed = RemoveOldResourceLine() | EnsureFlag();
            changed |= UiKit.Square(objectivePrev, 16f) | UiKit.Square(objectiveNext, 16f)
                | UiKit.Square(objectiveButton, 18f) | UiKit.Square(settingsButton, 20f);
            foreach (var button in new[] { objectivePrev, objectiveNext }) {
                var label = button == null ? null : button.GetComponentInChildren<Text>(true);
                if (label != null && label.fontSize == 14) {
                    label.fontSize = SmallMark;
                    changed = true;
                }
            }
            return changed;
        }

        // 자원 띠를 밖으로 뺀 뒤 Lv 창에 남은 글자 줄은 지우고 창 높이를 맞춘다
        private bool RemoveOldResourceLine() {
            var line = lvPanel == null ? null : lvPanel.transform.Find("Resources");
            if (line == null) {
                return false;
            }
            if (Application.isPlaying) {
                line.name = "Old";
                line.gameObject.SetActive(false);
                Destroy(line.gameObject);
            } else {
                DestroyImmediate(line.gameObject);
            }
            var panel = (RectTransform)lvPanel.transform;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, LvPanelHeight);
            return true;
        }

        /// <summary>펼침 화살표는 Lv 칸 오른쪽에 삐죽 나온 따로 된 조각. 옮기고 크기를 바꾸면 그대로 남는다.</summary>
        public bool EnsureLvArrow() {
            return EnsureArrowPiece() | EnsureCalendar();
        }

        // 펼침 조각은 달력 아이콘. Lv 칸 밖으로 옮겨도 눌리도록 버튼을 붙인다
        private bool EnsureCalendar() {
            if (lvArrow == null) {
                return false;
            }
            var box = (RectTransform)lvArrow.transform.parent;
            bool changed = false;
            var icon = (Deep(box, "Calendar Icon") ?? Deep(box, "Calendar"))?.GetComponent<Image>();
            if (icon == null) {
                icon = UiKit.Picture(box, "Calendar", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f), WorldArt.Calendar());
                icon.raycastTarget = false;
                icon.transform.SetAsFirstSibling();
                changed = true;
            } else if (icon.sprite == null) {
                icon.sprite = WorldArt.Calendar();
                changed = true;
            }
            if (lvArrow.enabled) {
                lvArrow.enabled = false;
                changed = true;
            }
            var size = box.sizeDelta;
            if (!Mathf.Approximately(size.x, size.y)) {
                const float Side = 20f;
                box.sizeDelta = new Vector2(Side, Side);
                // 안에 놓은 창은 제자리에 둔다
                if (lvPanel != null && lvPanel.transform.parent == box) {
                    var panel = (RectTransform)lvPanel.transform;
                    panel.anchoredPosition += new Vector2((size.x - Side) * (panel.anchorMax.x - box.pivot.x), (size.y - Side) * (panel.anchorMax.y - box.pivot.y));
                }
                changed = true;
            }
            if (box.GetComponentInParent<Button>(true) == null) {
                box.gameObject.AddComponent<Button>();
                changed = true;
            }
            return changed;
        }

        private bool EnsureArrowPiece() {
            if (lvToggle == null) {
                return false;
            }
            if (lvArrow != null) {
                // 편집 화면에서 만들면 게임 글꼴이 아직 없어 ▼ 가 안 보인다
                if (lvArrow.font != null) {
                    return false;
                }
                lvArrow.font = villageText.font;
                return true;
            }
            const float Size = 16f, Gap = 1f;
            var box = UiKit.Box(lvToggle.transform, "Arrow", new Vector2(1f, 0.5f), new Vector2(Gap, 0f), new Vector2(Size, Size), UiKit.Panel);
            box.rectTransform.pivot = new Vector2(0f, 0.5f);
            lvArrow = UiKit.Label(box.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size), SmallMark, TextAnchor.MiddleCenter, UiKit.Gold, "▼");
            lvArrow.font = villageText.font;
            villageText.text = "Lv1";
            // 화살표가 화면 밖으로 안 나가게 Lv 칸과 자원 띠를 그만큼 왼쪽으로
            var toggle = (RectTransform)lvToggle.transform;
            float shift = Mathf.Min(0f, -(Size + Gap + 4f) - toggle.anchoredPosition.x);
            toggle.anchoredPosition += new Vector2(shift, 0f);
            ((RectTransform)woodText.transform.parent).anchoredPosition += new Vector2(shift, 0f);
            return true;
        }

        /// <summary>묶음 안까지 이름으로 찾는다 — 하이어라키에서 정리해 옮겨도 다시 만들지 않게.</summary>
        public static Transform Deep(Transform root, string name) {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                if (t != root && t.name == name) {
                    return t;
                }
            }
            return null;
        }

        /// <summary>
        /// 달력 · 편지 · 목표를 같은 모양으로 묶는다: "~ Group" 아래에 "~ Button"(그림 포함)과 "~ Panel".
        /// 보이는 자리는 그대로이고, 이미 묶음이 있으면 손대지 않는다.
        /// </summary>
        public bool EnsureGroups() {
            if (canvas == null || questButton == null || objectiveButton == null || lvArrow == null
                || requestBox == null || lvPanel == null || questTitle == null) {
                return false;
            }
            if (questDot != null) {
                questDot.name = "Mail Alert";
            }
            return Group("Calendar", (RectTransform)lvArrow.transform.parent, (RectTransform)lvPanel.transform, "Calendar")
                | Group("Mail", (RectTransform)questButton.transform, (RectTransform)requestBox.transform, "Quest mail", "Envelope")
                | Group("Goal", (RectTransform)objectiveButton.transform, (RectTransform)questTitle.transform.parent, "Flag");
        }

        private bool Group(string name, RectTransform button, RectTransform panel, params string[] oldIcons) {
            if (Deep(canvas.transform, name + " Group") != null) {
                return false;
            }
            // 화면 전체를 덮는 빈 칸 — 안에 옮겨도 기준점 계산이 캔버스와 같다
            var group = UiKit.Area(canvas.transform, name + " Group", Vector2.zero, Vector2.zero, Vector2.zero);
            group.anchorMin = Vector2.zero;
            group.anchorMax = Vector2.one;
            group.offsetMin = group.offsetMax = Vector2.zero;
            foreach (var old in oldIcons) {
                var icon = Deep(button, old);
                if (icon != null) {
                    icon.name = name + " Icon";
                    break;
                }
            }
            MoveInto(group, button);
            MoveInto(group, panel);
            button.name = name + " Button";
            panel.name = name + " Panel";
            return true;
        }

        private static void MoveInto(RectTransform group, RectTransform piece) {
            var place = piece.position;
            var size = piece.rect.size;
            piece.SetParent(group, false);
            piece.anchorMin = piece.anchorMax = Vector2.one;
            piece.sizeDelta = size;
            piece.position = place;
        }

        private static bool IsOldPiece(string name) {
            return name.StartsWith("Envelope ") || name.StartsWith("Flap ") || name.StartsWith("Fold ")
                || name.StartsWith("Crease ") || name == "Rim Wide" || name == "Rim Tall" || name == "Red";
        }

        /// <summary>
        /// 봉투와 빨간 점은 각각 그림 한 장이다. 예전의 픽셀 조각은 같은 자리의 한 장으로 바꾼다
        /// (묶음으로 옮기고 배치한 것은 그대로).
        /// </summary>
        public bool EnsureEnvelope() {
            var face = questButton.transform;
            bool changed = false;
            var envelope = (Deep(face, "Mail Icon") ?? Deep(face, "Envelope") ?? Deep(face, "Quest mail")?.GetComponent<Image>()?.transform) as RectTransform;
            var border = Deep(face, "Envelope Border") as RectTransform;
            var red = Deep(face, "Red");
            var dot = red != null ? red.parent as RectTransform : null;
            if (envelope == null && border != null && border.parent != face) {
                // 조각을 묶어 둔 것이 있으면 그 묶음이 곧 봉투 한 장 — 자식을 남기지 않는다
                envelope = (RectTransform)border.parent;
                var center = border.TransformPoint(border.rect.center);
                envelope.pivot = new Vector2(0.5f, 0.5f);
                envelope.sizeDelta = border.sizeDelta;
                envelope.position = center;
                changed = true;
            }
            if (envelope == null) {
                var parent = border != null ? border.parent : face;
                envelope = UiKit.Area(parent, "Envelope", new Vector2(0f, 1f), new Vector2(5f, -5f), EnvelopeSize);
                if (border != null) {
                    envelope.anchorMin = border.anchorMin;
                    envelope.anchorMax = border.anchorMax;
                    envelope.pivot = border.pivot;
                    envelope.anchoredPosition = border.anchoredPosition;
                    envelope.sizeDelta = border.sizeDelta;
                    envelope.SetSiblingIndex(border.GetSiblingIndex());
                } else if (dot == null) {
                    dot = UiKit.Area(face, "New Dot", new Vector2(0f, 1f), new Vector2(5f + EnvelopeSize.x - 3f, -3f), new Vector2(5f, 5f));
                }
                changed = true;
            }
            changed |= Art(envelope, WorldArt.Envelope());
            if (dot != null) {
                questDot = dot.gameObject;
            }
            if (questDot != null) {
                changed |= Art((RectTransform)questDot.transform, WorldArt.AlertDot());
            }
            foreach (var piece in face.GetComponentsInChildren<Transform>(true)) {
                if (piece == null || piece == face || !IsOldPiece(piece.name)) {
                    continue;
                }
                changed = true;
                if (Application.isPlaying) {
                    piece.gameObject.SetActive(false);
                    piece.name = "Old";
                    Destroy(piece.gameObject);
                } else {
                    DestroyImmediate(piece.gameObject);
                }
            }
            return changed;
        }

        // 그림이 비어 있을 때만 채운다 — 인스펙터에서 바꾼 그림은 둔다
        private static bool Art(RectTransform box, Sprite sprite) {
            var img = box.GetComponent<Image>();
            if (img == null) {
                img = box.gameObject.AddComponent<Image>();
            } else if (img.sprite != null) {
                return false;
            }
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = false;
            return true;
        }

        private static void Put(Transform piece, Vector2 anchor, Vector2 pos, Vector2 size) {
            var r = (RectTransform)piece;
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        public bool IsScheduleOpen => lvOpen;

        // 일정(날짜 · 계절 · 오늘 할 일)은 달력 아이콘에서만 연다. Lv 칸은 레벨만 보이는 표시 전용 — 눌러도 아무 일 없다
        public void BindCalendar() {
            foreach (var graphic in lvToggle.GetComponentsInChildren<Graphic>(true)) {
                graphic.raycastTarget = false;
            }
            var calendar = lvArrow.transform.parent.GetComponent<Button>();
            if (calendar != null) {
                calendar.onClick.AddListener(() => {
                    if (Application.isPlaying) {   // 편집 화면(테스트)에서는 소리 오브젝트를 만들 수 없다
                        Sfx.Click();
                    }
                    lvOpen = !lvOpen;
                });
            }
        }

        // 실행 때 코드가 하는 일: 단추 잇기, 코드로 그리는 그림 끼우기, 처음엔 숨길 것 숨기기
        private void Bind() {
            questButton.onClick.AddListener(() => {
                Sfx.Click();
                questOpen = !questOpen;   // 편지함은 목록만 열고, 한 통은 목록에서 눌러 연다
            });
            questHome = ((RectTransform)questButton.transform).anchoredPosition;
            BindCalendar();
            objectiveButton.onClick.AddListener(() => {
                Sfx.Click();
                // 열려 있으면 깃발이 닫는다
                if (questTitle.transform.parent.gameObject.activeSelf) {
                    CloseObjective();
                    return;
                }
                objectivePinned = true;
                Game.I.ShowGoalHint();
            });
            PlaceObjective();
            DockPanels();
            questTitle.transform.parent.gameObject.SetActive(false);   // 깃발을 누를 때만 연다
            settingsButton.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.Overlays.TogglePause();
            });
            recordButton.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.Overlays.TryOpenRecord();
            });
            requestRect = requestBox.GetComponent<RectTransform>();
            PlacePlayerPanels();
            RememberPanelHomes();   // 하이어라키에 놓인 자리
            lvPanel.SetActive(false);
            // 자원 띠는 Lv 토글과 상관없이 바깥에 늘 보인다
            woodText.transform.parent.gameObject.SetActive(true);
            var lv = (RectTransform)lvPanel.transform;
            lv.sizeDelta = new Vector2(lv.sizeDelta.x, Mathf.Min(lv.sizeDelta.y, LvPanelHeight));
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
            objectiveWidth = ((RectTransform)questTitle.transform.parent).sizeDelta.x;
            clockColor = clock.color;   // 씬에서 정한 평소 글자색 (종이 위면 갈색)
        }

        private Color clockColor;

        // 글자가 나무 틀(크림 종이) 창 위에 있는가 — 그러면 글자색을 종이 위 색으로 쓴다
        private static bool IsOnPaper(Component c) => HudWood.IsSkinned(c.GetComponentInParent<Image>(true));

        /// <summary>목표 창 배경: 폭은 하이어라키 값 그대로 고정, 긴 글은 줄바꿈으로 높이만 늘어난다 (글이 잘리지 않는다).</summary>
        public static void FitObjective(RectTransform box, Text title, Text body, float maxWidth, float buttons) {
            const float Pad = 16f;
            float width = maxWidth;
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.resizeTextForBestFit = false;
            var text = body.rectTransform;
            text.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - Pad);
            float height = Mathf.Max(18f, Mathf.Ceil(body.preferredHeight));
            text.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 18f);
        }

        // 긴 목표는 줄바꿈으로 상자 높이를 늘린다 (글자 크기는 씬 값 그대로)
        private static void FitOneLine(Text text) {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = false;
        }

        private void BuildRequests(Transform t) {
            var box = UiKit.Box(t, "Requests", new Vector2(0f, 1f), new Vector2(6f, -140f), new Vector2(230f, 66f), UiKit.Panel);
            requestBox = box.gameObject;
            requestTitle = UiKit.Label(box.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -3f), new Vector2(170f, 14f), 11, TextAnchor.UpperLeft, UiKit.Gold, "오늘의 의뢰");
            requestRows = new Text[DailyRequestService.SlotCount];
            string[] sample = { "나무 모으기  0/10  (+8)", "몬스터 정화  0/15  (+12)", "탄 스치기  0/20  (+12)" };
            for (int i = 0; i < requestRows.Length; i++) {
                requestRows[i] = UiKit.Label(box.transform, "Row" + (i + 1), new Vector2(0f, 1f), new Vector2(8f, -18f - i * 14f), new Vector2(214f, 14f), 11, TextAnchor.UpperLeft, UiKit.Paper, sample[i]);
            }
        }

        // ---------- 편지함 목록: 편지 한 통 줄 + 오늘의 의뢰 줄 ----------
        public const string LetterRowName = "Letter Row";
        public const float MailRowTop = 18f;
        public const float MailRowHeight = 14f;
        private Button letterRow;
        private Text letterRowText;

        public static string LetterRowText(string heading, bool isRead) => isRead ? $"✓ {heading}" : $"✉ {heading}  ●";

        public static bool IsMailOpenable(bool hasRequests, bool hasLetter) => hasRequests || hasLetter;

        /// <summary>알림 점은 안 읽은 편지가 있을 때만.</summary>
        public static bool MailDotShown(bool hasUnreadLetter) => hasUnreadLetter;

        /// <summary>편지 줄의 위쪽 간격 — 의뢰 줄 n개 바로 아래.</summary>
        public static float LetterRowY(int requestRows) => MailRowTop + requestRows * MailRowHeight;

        private void EnsureLetterRow() {
            if (letterRow != null) {
                return;
            }
            var found = requestBox.transform.Find(LetterRowName);
            GameObject row;
            if (found != null) {
                row = found.gameObject;
            } else {
                row = new GameObject(LetterRowName, typeof(RectTransform), typeof(Image), typeof(Button));
                row.transform.SetParent(requestBox.transform, false);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(0f, MailRowHeight);
                row.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // 눌림 영역만
                var label = UiKit.Label(row.transform, "Text", new Vector2(0f, 1f), new Vector2(8f, 0f), new Vector2(214f, MailRowHeight), 11, TextAnchor.UpperLeft, UiKit.Gold, "");
                label.raycastTarget = false;
            }
            letterRow = row.GetComponent<Button>();
            letterRowText = row.GetComponentInChildren<Text>(true);
            letterRow.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.OpenLetter();
            });
        }

        private void ShowLetterRow(Game g, int requestRows) {
            EnsureLetterRow();
            letterRow.gameObject.SetActive(g.HasLetter);
            if (!g.HasLetter) {
                return;
            }
            bool isRead = g.IsLetterRead;
            letterRowText.text = LetterRowText(g.LetterHeading, isRead);
            letterRowText.color = HudWood.Readable(isRead ? UiKit.Paper : UiKit.Gold, IsOnPaper(letterRowText));
            var rect = (RectTransform)letterRow.transform;
            rect.anchoredPosition = new Vector2(0f, -LetterRowY(requestRows));
        }

        /// <summary>새 의뢰 편지 흔들림 각도 — 1초에 한 번 짧게, 나머지는 가만히.</summary>
        public static float MailShake(float time) {
            float phase = time % 1.5f;
            if (phase > 0.3f) {
                return 0f;
            }
            return Mathf.FloorToInt(phase * 20f) % 2 == 0 ? 6f : -6f;
        }

        private void UpdateRequests(Game g) {
            var r = g.Requests;
            bool any = r.Slots.Count > 0;
            // 편지 자리는 늘 지킨다 — 색은 씬 그대로(흐리게 하지 않고), 비어 있으면 누르지만 못 한다. 알림은 안 읽은 편지 점 · 흔들림만
            questButton.gameObject.SetActive(true);
            questButton.interactable = IsMailOpenable(any, g.HasLetter);
            requestBox.SetActive(IsMailOpenable(any, g.HasLetter) && questOpen);
            if (questDot != null) {
                questDot.SetActive(MailDotShown(g.HasUnreadLetter));
                questButton.transform.localRotation = Quaternion.Euler(0f, 0f, questDot.activeSelf ? MailShake(Time.unscaledTime) : 0f);
            }
            if (!requestBox.activeSelf) {
                return;
            }
            int done = 0;
            foreach (var slot in r.Slots) {
                done += slot.IsDone ? 1 : 0;
            }
            if (questCount != null) {   // 숫자 칸은 하이어라키에서 지워도 된다
                questCount.text = any ? $"{done}/{r.Slots.Count}" : "";
            }
            int rowsShown = r.Slots.Count;
            ShowLetterRow(g, rowsShown);
            // 항목 수만큼 높이만 바꾼다 — 너비 · 위치는 하이어라키에서 고친 그대로
            int extra = g.HasLetter ? 1 : 0;
            requestBox.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 20f + (rowsShown + extra) * MailRowHeight);
            for (int i = 0; i < requestRows.Length; i++) {
                bool show = i < rowsShown;
                requestRows[i].gameObject.SetActive(show);
                if (!show) {
                    continue;
                }
                var slot = r.Slots[i];
                var spec = DailyRequestService.SpecOf(slot.Kind);
                requestRows[i].text = slot.IsDone ? $"완료  {spec.Label}" : $"{spec.Label}  {slot.Progress}/{spec.Target}  (+{spec.Reward})";
                requestRows[i].color = HudWood.Readable(slot.IsDone ? UiKit.Good : UiKit.Paper, IsOnPaper(requestRows[i]));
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
            p.Down.gameObject.SetActive(false);   // 쓰러졌을 때만 (UpdatePanel 이 켠다) — 평소에 빈 막대 테두리가 보이지 않게
            return p;
        }

        public void FitCanvas() {
            UiKit.FitDevice(canvas);
        }

        // 씬에 놓인 건설 막대를 잇는다 (씬에 없으면 새로 만든다)
        private void BindBuildBar(Transform t) {
            buildBar = FindFirstObjectByType<BuildBarView>(FindObjectsInactive.Include);
            if (buildBar == null) {
                buildBar = BuildBarView.Create(t, Game.I.Data.Buildings);
            }
            UiKit.FitDevice(buildBar.GetComponentInParent<Canvas>(true));
            var defs = Game.I.Data.Buildings;
            foreach (var slot in buildBar.slots) {
                for (int i = 0; i < defs.Count; i++) {
                    if (defs[i].Id == slot.buildingId) {
                        int index = i;
                        slot.GetComponent<Button>().onClick.AddListener(() => {
                            Sfx.Click();
                            // 이미 설명 창이 떠 있는 칸을 다시 누르면 설치/강화
                            if (buildBar.WantsPopup && Game.I.Build.Index == index) {
                                Game.I.Build.ConfirmOwner();
                            } else {
                                Game.I.Build.Select(index);
                            }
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

        /// <summary>알림 한 줄. Warn(못 하는 일)은 화면 가운데 붉은 글자로 1.5초, Info 는 위쪽 알림 줄에 차례로.</summary>
        public void Toast(string text, ToastKind kind = ToastKind.Info) {
            if (kind == ToastKind.Warn) {
                EnsureWarn();
                warn.Show(text);
                return;
            }
            if (toasts.Count < 4 && !toasts.Contains(text) && toast.text != text) {
                toasts.Enqueue(text);
            }
        }

        private readonly WarnBanner warn = new WarnBanner();
        private Text warnText;
        private GameObject warnBox;
        private const float WarnShade = 0.6f;

        // 가운데 경고 상자 — 반투명 검정 바탕 + 붉은 글자 (처음 쓸 때 만든다)
        public void EnsureWarn() {
            if (warnBox != null) {
                return;
            }
            var placed = Deep(canvas.transform, "Warn");   // 씬에 놓은 상자가 있으면 자리 · 모양 그대로 쓴다
            if (placed != null) {
                warnBox = placed.gameObject;
                warnText = Deep(placed, "Text").GetComponent<Text>();
                warnBox.SetActive(false);
                return;
            }
            var center = new Vector2(0.5f, 0.5f);
            var box = UiKit.Box(canvas.transform, "Warn", center, WarnBanner.Pos, WarnBanner.Size, new Color(0f, 0f, 0f, WarnShade));
            box.raycastTarget = false;
            warnBox = box.gameObject;
            warnText = UiKit.Label(box.transform, "Text", center, Vector2.zero, WarnBanner.Size - new Vector2(12f, 4f), 16, TextAnchor.MiddleCenter, UiKit.Bad);
            warnBox.SetActive(false);
        }

        private void UpdateWarn() {
            if (warnBox == null) {
                return;
            }
            warn.Tick(Time.unscaledDeltaTime);
            warnBox.SetActive(warn.IsVisible);
            if (warn.IsVisible) {
                warnText.text = warn.Text;
                var box = warnBox.GetComponent<Image>();
                box.color = new Color(0f, 0f, 0f, WarnShade * warn.Alpha);
                warnText.color = new Color(UiKit.Bad.r, UiKit.Bad.g, UiKit.Bad.b, warn.Alpha);
            }
        }

        /// <summary>건설 막대가 화면에서 차지하는 칸(픽셀). 막대가 없거나 접혀 안 보이면 빈 칸.</summary>
        public Rect BuildBarScreenRect() {
            if (buildBar == null || buildBar.bar == null || !buildBar.bar.gameObject.activeInHierarchy) {
                return default;
            }
            var corners = new Vector3[4];
            buildBar.bar.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        /// <summary>건설 막대와 그 설명 창을 합친 칸(픽셀) — 지을 자리 미리보기와 화살표가 가려지지 않게 이 밖에 둔다.</summary>
        public Rect BuildCoverScreenRect() {
            var cover = BuildBarScreenRect();
            if (cover.width <= 0f || buildBar.popup == null || !buildBar.IsPopupOpen) {
                return cover;
            }
            var corners = new Vector3[4];
            buildBar.popup.box.GetWorldCorners(corners);
            return Rect.MinMaxRect(Mathf.Min(cover.xMin, corners[0].x), Mathf.Min(cover.yMin, corners[0].y), Mathf.Max(cover.xMax, corners[2].x), Mathf.Max(cover.yMax, corners[2].y));
        }

        /// <summary>위쪽 안내 글이 떠 있는 동안 그 칸이 화면에서 차지하는 사각형(픽셀). 안 떠 있으면 빈 칸.</summary>
        public Rect ToastScreenRect() {
            if (toast == null || string.IsNullOrEmpty(toast.text) || toast.color.a <= 0.01f) {
                return default;
            }
            var corners = new Vector3[4];
            toast.rectTransform.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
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
                    bool isBuilt = def.IsDeco ? g.Village.Count(def.Id) > 0 : lv > 0;
                    slot.Show(def.Name, def.IsDeco ? $"x{g.Village.Count(def.Id)}" : lv > 0 ? $"Lv{lv}" : "", isBuilt);
                    bool on = i == g.Build.Index;
                    slot.SetSelected(on);
                    if (on && buildBar.WantsPopup) {
                        buildBar.ShowPopup(BuildInfo.Of(def, lv, g.Village.Count(def.Id), res => g.Wallet.Get(res)), slot.icon.sprite);
                    }
                }
            }
        }

        /// <summary>건물 칸을 고르면 설명 창을 연다 (이미 열려 있으면 내용만 바뀐다).</summary>
        public void OpenBuildPopup() {
            buildBar.WantsPopup = true;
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
            var dn = g.DayNight;
            int h = Mathf.FloorToInt(dn.Hour);
            int m = Mathf.FloorToInt((dn.Hour - h) * 60f);
            string phase = DayClockService.PhaseName(DayClockService.Phase(dn.Clock, g.Data.DayNight.Clock));
            clock.text = $"{DayClockService.SeasonName(dn.Clock.Day)} {DayClockService.DayOfSeason(dn.Clock.Day)}일 · {h:00}:{m:00} {phase}";
            int until = SeasonEventService.DaysUntilEvent(dn.Clock.Day);
            eventText.text = until == 0 ? "오늘 행사!" : $"행사까지 {until}일";
            bool alert = g.InvasionUnlocked && (g.Phase == DayPhase.Dusk || g.Phase == DayPhase.Night);
            clock.color = alert ? HudWood.Readable(UiKit.Bad, IsOnPaper(clock)) : clockColor;
            if (g.Invasion.IsActive) {
                clock.text += $" · 침공 {g.Invasion.WaveNumber}/{g.Invasion.TotalWaves}";
            } else if (alert && g.Phase == DayPhase.Dusk) {
                clock.text += " · 침공 예고";
            }
            bool lvIsOpen = UpdateLv(g, alert);
            for (int i = 0; i < 2; i++) {
                UpdatePanel(panels[i], g.Players[i]);
            }
            UpdateRequests(g);
            UpdateBoss();
            UpdateObjective(g, title, objective);
            KeepOpenPanelsOnScreen();
            ArrangePanels(lvIsOpen);
            UpdateToast();
            UpdateWarn();
            // 터치 화면에는 일시정지 버튼이 따로 있고, 건설 중에는 아래를 건설 막대가 쓴다
            bool showCorner = !g.TouchControls.Enabled && !g.Build.IsOpen;
            settingsButton.gameObject.SetActive(showCorner);
            recordButton.gameObject.SetActive(showCorner);
        }

        // 침공 예고 · 침공 중에는 시각이 보여야 해서 저절로 펼친다
        private bool UpdateLv(Game g, bool alert) {
            bool open = lvOpen || alert || g.Invasion.IsActive;
            lvPanel.SetActive(open);
            villageText.text = GrowthService.BadgeText(g.Growth);
            lvArrow.text = open ? "▲" : "▼";
            return open;
        }

        /// <summary>하이어라키에 놓인 의뢰 · 편지 · 목표 창 자리를 기억한다 (겹침을 피해 밀었다가 돌아올 자리).</summary>
        public void RememberPanelHomes() {
            if (requestRect == null) {
                requestRect = requestBox.GetComponent<RectTransform>();
            }
            requestHome = requestRect.anchoredPosition;
            questHome = ((RectTransform)questButton.transform).anchoredPosition;
            goalHome = ((RectTransform)questTitle.transform.parent).anchoredPosition;
            objectiveHome = ((RectTransform)objectiveButton.transform).anchoredPosition;
        }

        /// <summary>같은 자리에 열리는 창끼리 겹치지 않게: 일정 창이 맨 위, 의뢰 창, 목표 창 순서로 아래로 민다. 닫으면 제자리.</summary>
        public void ArrangePanels(bool lvIsOpen) {
            bool open = lvIsOpen;
            if (requestRect == null) {
                requestRect = requestBox.GetComponent<RectTransform>();
            }
            float down = open ? ((RectTransform)lvPanel.transform).rect.height + 4f : 0f;
            var quest = (RectTransform)questButton.transform;
            var goal = (RectTransform)questTitle.transform.parent;
            requestRect.anchoredPosition = requestHome;
            quest.anchoredPosition = questHome;
            goal.anchoredPosition = goalHome;
            var objective = (RectTransform)objectiveButton.transform;
            objective.anchoredPosition = objectiveHome;
            // 둘이서 하면 2P 체력 칸이 목표 아이콘 · 창 자리를 쓰므로 그 아래로 (닫으면 제자리)
            var second = panels.Length > 1 ? (RectTransform)panels[1].Root.transform : null;
            if (second != null && second.gameObject.activeSelf) {
                var shift = new Vector2(0f, second.rect.height + PanelGap);
                if (Overlaps(second, objective)) {
                    objective.anchoredPosition -= shift;
                }
                if (Overlaps(second, goal)) {
                    goal.anchoredPosition -= shift;
                }
            }
            // Lv 창을 다른 곳에 옮겨 두었으면 의뢰 쪽은 밀지 않는다
            if (open && Overlaps((RectTransform)lvPanel.transform, quest)) {
                requestRect.anchoredPosition -= new Vector2(0f, down);
                quest.anchoredPosition -= new Vector2(0f, down);
            } else if (open && Overlaps((RectTransform)lvPanel.transform, requestRect)) {
                // 날짜 창이 아이콘 줄 아래에 열리면 편지 아이콘은 그대로, 의뢰 창만 그 아래로 (겹침 방지)
                requestRect.anchoredPosition -= new Vector2(0f, down);
            }
            if (!goal.gameObject.activeSelf) {
                return;
            }
            if (open && Overlaps((RectTransform)lvPanel.transform, goal)) {
                goal.anchoredPosition -= new Vector2(0f, down);
            }
            if (requestBox.activeSelf && Overlaps(requestRect, goal)) {
                goal.anchoredPosition -= new Vector2(0f, requestRect.rect.height + 4f);
            }
        }

        private static readonly Vector3[] CornersA = new Vector3[4], CornersB = new Vector3[4];

        private static bool Overlaps(RectTransform a, RectTransform b) {
            a.GetWorldCorners(CornersA);
            b.GetWorldCorners(CornersB);
            return CornersA[0].x < CornersB[2].x && CornersB[0].x < CornersA[2].x
                && CornersA[0].y < CornersB[2].y && CornersB[0].y < CornersA[2].y;
        }

        // 목표 창은 저절로 뜨지 않는다. ! 를 누르면 X 를 누를 때까지 열어 둔다
        private void UpdateObjective(Game g, string title, string objective) {
            string now = title + objective;
            // 진행 숫자(0/4)만 바뀐 것은 새 목표가 아니다
            string goal = System.Text.RegularExpressions.Regex.Replace(now, @"\d+", "");
            shownTitle = title;
            shownBody = objective;
            if (goal != shownObjective) {
                shownObjective = goal;
            }
            bool show = objectivePinned && !bossBar.activeSelf;
            questTitle.transform.parent.gameObject.SetActive(show);
            // ! 는 창에 가려질 때만 숨긴다 — 아래 return 보다 먼저
            bool covered = show && Overlaps((RectTransform)questTitle.transform.parent, (RectTransform)objectiveButton.transform);
            objectiveButton.gameObject.SetActive(!covered && !bossBar.activeSelf);
            if (!show) {
                return;
            }
            ShowGoalRows(g, shownTitle, shownBody);
        }

        // ---------- 목표 목록: 끝낸 목표(초록 ☑) · 지금 목표 · 남은 쪽을 모두 나열 ----------
        private const string GoalHeading = "목표";
        private const string GoalRowsName = "Goal Rows";
        private const float GoalRowMinHeight = 14f;
        private const float GoalRowInset = 8f;
        private readonly List<Text> goalRowTexts = new List<Text>();
        private readonly List<Text> goalRowMarks = new List<Text>();
        private List<GoalLine> goalLines = new List<GoalLine>();
        private string shownTitle = "", shownBody = "";

        private void ShowGoalRows(Game g, string title, string body) {
            var box = (RectTransform)questTitle.transform.parent;
            questTitle.text = GoalHeading;
            questText.enabled = false;
            objectivePrev.gameObject.SetActive(false);
            objectiveNext.gameObject.SetActive(false);
            goalLines = GoalList.Build(g.DoneObjectives(), title, body, g.UpcomingObjectives());
            bool onPaper = IsOnPaper(questTitle);
            var holder = GoalRowsHolder(box);
            var heights = new float[goalLines.Count];
            float y = -GoalList.HeadHeight;
            for (int i = 0; i < goalLines.Count; i++) {
                var label = GoalRowText(holder, i);
                label.gameObject.SetActive(true);
                label.text = GoalList.RowText(goalLines[i]);
                label.color = GoalList.RowColor(goalLines[i].Kind, onPaper);
                goalRowMarks[i].text = GoalList.Mark(goalLines[i].Kind);
                goalRowMarks[i].fontSize = GoalList.MarkSize(goalLines[i].Kind);
                goalRowMarks[i].color = label.color;
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, objectiveWidth - 2f * GoalRowInset - GoalList.MarkWidth);
                heights[i] = Mathf.Max(GoalRowMinHeight, Mathf.Ceil(label.preferredHeight));
                var row = (RectTransform)label.transform.parent;
                row.anchoredPosition = new Vector2(0f, y);
                row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, heights[i]);
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, heights[i]);
                y -= heights[i];
            }
            for (int i = goalLines.Count; i < goalRowTexts.Count; i++) {
                goalRowTexts[i].transform.parent.gameObject.SetActive(false);
            }
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, objectiveWidth);
            box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, GoalList.PanelHeight(heights));
        }

        private static RectTransform GoalRowsHolder(RectTransform box) {
            var found = box.Find(GoalRowsName);
            if (found != null) {
                return (RectTransform)found;
            }
            var holder = UiKit.Area(box, GoalRowsName, Vector2.zero, Vector2.zero, Vector2.zero);
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            return holder;
        }

        // 씬에 있으면 그것을, 없을 때만 한 줄을 만든다
        private Text GoalRowText(RectTransform holder, int index) {
            while (goalRowTexts.Count <= index) {
                int at = goalRowTexts.Count;
                var found = holder.Find("Goal Row " + (at + 1));
                var rowGo = found != null ? found.gameObject : NewGoalRow(holder, at);
                var text = rowGo.transform.Find("Text").GetComponent<Text>();
                goalRowTexts.Add(text);
                goalRowMarks.Add(rowGo.transform.Find("Mark").GetComponent<Text>());
            }
            return goalRowTexts[index];
        }

        private static GameObject NewGoalRow(RectTransform holder, int at) {
            var go = new GameObject("Goal Row " + (at + 1), typeof(RectTransform), typeof(Image));
            go.transform.SetParent(holder, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(0f, 0f);
            rect.offsetMax = new Vector2(0f, 0f);
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // 눈에 보이는 상자 없음
            var mark = UiKit.Label(go.transform, "Mark", new Vector2(0f, 1f), new Vector2(GoalRowInset, 0f), new Vector2(GoalList.MarkWidth, GoalRowMinHeight), 11, TextAnchor.UpperLeft, UiKit.Paper, "");
            mark.raycastTarget = false;
            var label = UiKit.Label(go.transform, "Text", new Vector2(0f, 1f), new Vector2(GoalRowInset + GoalList.MarkWidth, 0f), new Vector2(200f, GoalRowMinHeight), 11, TextAnchor.UpperLeft, UiKit.Paper, "");
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return go;
        }

        // 자원은 필요할 때만: 바뀐 직후, 건설 중, 상점 · 밭 앞
        public static readonly Vector2 ToastPos = new Vector2(0f, -54f);   // 수호자 막대 바로 아래, 목표 창 위쪽 끝 위
        public const float LowHpShare = 0.3f;
        public const float IconRowBottom = 30f;   // 위쪽 아이콘 줄 아래 (캔버스 칸)
        private const float PlayerPanelStep = 36f;

        /// <summary>체력 칸 자리 — 왼쪽 위 아이콘 줄 바로 아래, 1P 아래로 2P.</summary>
        public static Vector2 PlayerPanelHome(int index) => new Vector2(6f, -IconRowBottom - index * PlayerPanelStep);

        /// <summary>체력 30% 이하는 빨강, 그 위는 초록 (마나 파랑과 구분).</summary>
        public static Color HpColor(float share) => share <= LowHpShare ? UiKit.Bad : UiKit.Good;

        public static void ShowHp(Image hp, int current, int max) {
            float share = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);
            hp.fillAmount = share;
            hp.color = HpColor(share);
        }

        /// <summary>체력 칸: 씬에서 화면 안에 놓은 자리는 그대로 두고, 화면 밖으로 펼쳐 둔 칸만 왼쪽 위(아이콘 줄 아래)로 돌린다. 크기는 씬 값 그대로. 갈라진 화면이면 2P 칸만 오른쪽 화면으로.</summary>
        public void PlacePlayerPanels(bool isSplit = false) {
            if (panelPlaces == null) {
                panelPlaces = new Vector2[panels.Length];
                for (int i = 0; i < panels.Length; i++) {
                    panelPlaces[i] = ScenePlaceOrHome((RectTransform)panels[i].Root.transform, i);
                }
            }
            for (int i = 0; i < panels.Length; i++) {
                var r = (RectTransform)panels[i].Root.transform;
                bool atSplit = isSplit && i == 1;
                r.anchorMin = r.anchorMax = PlayerPanelAnchor(i, isSplit);
                r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = atSplit ? PlayerPanelPos(i, true) : panelPlaces[i];
            }
        }

        private Vector2[] panelPlaces;   // 처음 본 씬 자리 (갈라졌다 합쳐질 때 되돌릴 곳)

        // 씬에서 화면 안(왼쪽 위 기준)에 놓은 자리는 그대로 (하이어라키 = 플레이 화면), 펼쳐 둔(화면 밖) 것만 제자리로
        private static Vector2 ScenePlaceOrHome(RectTransform r, int index) {
            bool isTopLeft = r.anchorMin == new Vector2(0f, 1f) && r.anchorMax == new Vector2(0f, 1f) && r.pivot == new Vector2(0f, 1f);
            return isTopLeft && IsInsideScreen(r.anchoredPosition, r.sizeDelta, UiKit.ReferenceResolution) ? r.anchoredPosition : PlayerPanelHome(index);
        }

        /// <summary>왼쪽 위 기준 칸이 화면(기준 해상도) 안에 통째로 들어 있는가.</summary>
        public static bool IsInsideScreen(Vector2 pos, Vector2 size, Vector2 screen) {
            return pos.x >= 0f && pos.y <= 0f && pos.x + size.x <= screen.x && -pos.y + size.y <= screen.y;
        }

        /// <summary>둘이서 화면이 갈라지면 2P 체력 칸은 오른쪽 화면 왼쪽 위로, 그 밖에는 왼쪽 위에 1P 아래로 쌓인다.</summary>
        public static Vector2 PlayerPanelAnchor(int index, bool isSplit) => isSplit && index == 1 ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);

        public static Vector2 PlayerPanelPos(int index, bool isSplit) => isSplit && index == 1 ? new Vector2(SplitPanelInset, -SplitPanelInset) : PlayerPanelHome(index);

        private const float SplitPanelInset = 6f;

        private void UpdatePanel(PlayerPanel p, PlayerController pc) {
            bool visible = pc != null && !pc.Hidden;
            p.Root.SetActive(visible);
            p.Down.gameObject.SetActive(visible && pc.IsDown);
            if (!visible) {
                return;
            }
            p.Name.text = pc.DisplayName + (pc.IsAi ? " (AI)" : "");
            ShowHp(p.Hp, pc.Hp, pc.MaxHp);
            var g = Game.I;
            p.Weapon.text = RecordStatus.WeaponLabel(g.Data.FindWeapon(pc.WeaponId)?.Name ?? pc.WeaponId, g.EnhanceLevelOf(pc.WeaponId));
            p.Weapon.horizontalOverflow = HorizontalWrapMode.Overflow;   // 강화 단계가 붙어도 한 줄로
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

        public const float ToastMinWidth = 120f, ToastMaxWidth = 420f, ToastGap = 6f;

        /// <summary>위쪽 안내 글의 폭 — 가운데에서 오른쪽 창의 왼쪽 끝(가운데로부터 거리)까지 양쪽 같은 폭으로, 창을 가리지 않게.</summary>
        public static float ToastWidth(float maxWidth, float gap, float panelLeftFromCenter) {
            return Mathf.Clamp(2f * (panelLeftFromCenter - gap), ToastMinWidth, maxWidth);
        }

        // 열려 있는 오른쪽 창(일정 · 의뢰 · 목표)이 안내 글과 같은 높이에 있으면 안내 글 폭을 그 앞에서 멈춘다
        public void FitToastWidth() {
            var space = (RectTransform)canvas.transform;
            var area = (RectTransform)toast.transform.parent;
            var band = Bounds(space, area);
            float left = float.MaxValue;
            foreach (var panel in ToastNeighbors()) {
                if (!panel.activeInHierarchy) {
                    continue;
                }
                // 가운데 기준 양쪽으로 같게 줄어드는 글이라, 어느 쪽 창이든 가까운 가장자리 앞에서 멈춘다
                var box = Bounds(space, (RectTransform)panel.transform);
                if (box.yMin < band.yMax && box.yMax > band.yMin) {
                    float center = space.rect.center.x;
                    if (box.xMin > center) {
                        left = Mathf.Min(left, box.xMin - center);
                    } else if (box.xMax < center) {
                        left = Mathf.Min(left, center - box.xMax);
                    }
                }
            }
            float width = left == float.MaxValue ? ToastMaxWidth : ToastWidth(ToastMaxWidth, ToastGap, left);
            area.sizeDelta = new Vector2(width, area.sizeDelta.y);
            toast.rectTransform.sizeDelta = new Vector2(width, toast.rectTransform.sizeDelta.y);
            toast.horizontalOverflow = HorizontalWrapMode.Wrap;
            toast.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // 안내 글과 같은 높이에 놓일 수 있는 창들 (체력 칸은 왼쪽, 일정 · 의뢰 · 목표는 어느 쪽이든)
        private IEnumerable<GameObject> ToastNeighbors() {
            foreach (var p in panels) {
                yield return p.Root;
            }
            yield return lvPanel;
            yield return requestBox;
            yield return questTitle.transform.parent.gameObject;
        }

        private void UpdateToast() {
            TickToast();
            HudWood.ShowToastBack(toast.transform.parent.GetComponent<Image>(), toast);   // 둥근 종이 바탕은 글과 함께
        }

        private void TickToast() {
            FitToastWidth();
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
