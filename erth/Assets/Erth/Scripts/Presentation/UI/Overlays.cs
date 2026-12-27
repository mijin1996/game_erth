using System;
using System.Collections.Generic;
using System.Text;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Fx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>플레이 씬의 전체 화면 메뉴: 일시정지 · 설정 · 마법 도감 · 잠자기 · 하루 정산 · 1권 완성. (타이틀 · 캐릭터 만들기는 각자 씬)</summary>
    public sealed partial class Overlays : MonoBehaviour {
        [Header("화면 조각 (하이어라키에서 고치기 — 화면마다 체크를 켜서 보며 고쳐요)")]
        public Canvas canvas;
        /// <summary>버튼 누름 소리 (테스트에서는 바꿔 끼운다).</summary>
        public Action playClick = Sfx.Click;
        public GameObject pause, settings, codex, clear, sleep, summary;
        [Header("글자 (실행 때 내용이 채워지는 칸)")]
        public Text clearText, codexText, musicText, sfxText, shakeText, fullText, sleepText, threatText, summaryTitle, summaryText;
        [Header("단추")]
        public Button resumeButton, codexButton, settingsButton, titleButton, haruButton;
        public Button musicDown, musicUp, sfxDown, sfxUp, shakeButton, fullButton, backButton, codexClose;
        public Button difficultyButton, controlsButton;
        public Button keepButton, clearTitleButton, notYetButton, sleepButton, tipButton, okButton, morningButton;

        public SummaryCard summaryCard;
        public GameObject bigGoal;
        public Button dexButton;
        public Button bigGoalClose;
        public Button photoButton;
        public Button branchButton;
        public Button talentButton;
        private Image talentIcon;
        public const string TalentIconName = "Focus Icon";
        private const float TalentIconSize = 20f;
        private const float TalentIconInset = 8f;
        private PhotoMode photo;

        private Action tellTip;
        private GameObject returnTo;
        private bool bound;

        private void Awake() {
            Build();
            UiKit.SnapHome(UiKit.FullScreenChildren(canvas.transform));   // 이웃 · 집 · 재능 · 목표 창까지, 펼쳐 둔 창은 모두 제자리로
        }

        public void Build() {
            if (canvas == null) {
                canvas = UiKit.MakeCanvas(transform, "OverlayCanvas", 100);
                CreateLayout(canvas.transform);
            }
            EnsureBigGoal();
            EnsureDexButton();
            EnsurePhotoButton();
            EnsureDifficultyButton();
            EnsureControlsButton();
            EnsureDepthButton();
            EnsureFriendsButton();
            EnsureHomeEnterButton();
            EnsureBranchButton();
            EnsureTalentButton();
            EnsureSummaryCard();
            EnsureMorningButton();
            EnsureStoryBook(canvas.transform);
            EnsureRecord(canvas.transform);
            EnsureFriends(canvas.transform);
            EnsureHome(canvas.transform);
            if (!bound) {
                bound = true;
                Bind();
            }
            HideAll();
        }

        /// <summary>메뉴 화면 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양). 편집 화면에서는 모두 꺼 둔다.</summary>
        public void CreateLayout(Transform t) {
            LayoutPause(t);
            LayoutSettings(t);
            LayoutCodex(t);
            LayoutClear(t);
            LayoutSleep(t);
            LayoutSummary(t);
            EnsureMorningButton();
            EnsureBigGoal();
            EnsurePhotoButton();
            EnsureDifficultyButton();
            EnsureControlsButton();
            EnsureDepthButton();
            EnsureFriendsButton();
            EnsureFriends(t);
            EnsureHomeEnterButton();
            EnsureHome(t);
            EnsureBranchButton();
            EnsureTalentButton();
            EnsureStoryBook(t);
            EnsureRecord(t);
            foreach (var screen in new[] { pause, settings, codex, clear, sleep, summary, storyBook.Root, friends, home }) {
                screen.SetActive(false);
            }
        }

        /// <summary>메뉴 창 이름을 HUD 와 같은 "~ Panel" 로.</summary>
        public bool EnsurePanelNames() {
            return Rename(pause, "Pause Panel")
                | Rename(settings, "Settings Panel")
                | Rename(codex, "Codex Panel")
                | Rename(clear, "Clear Panel")
                | Rename(sleep, "Sleep Panel")
                | Rename(bigGoal, "Big Goal Panel")
                | Rename(summary, "Day Summary Panel");
        }

        private static bool Rename(GameObject screen, string name) {
            if (screen == null || screen.name == name) {
                return false;
            }
            screen.name = name;
            return true;
        }

        private GameObject MakeScreen(Transform canvasT, string name, float dim) {
            return UiKit.Fill(canvasT, name, new Color(0.06f, 0.06f, 0.1f, dim)).gameObject;
        }

        private static Text Heading(Transform parent, string text, float y, int size = 26) {
            return UiKit.Label(parent, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(600f, size + 10f), size, TextAnchor.MiddleCenter, UiKit.Gold, text);
        }

        private static Button CenterButton(Transform parent, string name, float y, string text, Action click) {
            return MenuButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(220f, 26f), text, click);
        }

        private void Open(GameObject screen) {
            screen.SetActive(true);
            UiKit.Select(screen.GetComponentInChildren<Button>());
        }

        // ---------- 일시정지 · 이야기책 ----------
        private void LayoutPause(Transform canvasT) {
            pause = MakeScreen(canvasT, "Pause Panel", 0.75f);
            var t = pause.transform;
            Heading(t, "잠깐 쉬어요", -24f);
            resumeButton = MenuButton(t, "Resume", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(PauseLayout.ContentWidth, 34f), "계속하기", null);
            codexButton = MenuButton(t, "Codex", new Vector2(0.5f, 0.5f), new Vector2(150f, 42f), new Vector2(170f, 26f), "마법 도감", null);
            settingsButton = MenuButton(t, "Settings", new Vector2(0.5f, 0.5f), new Vector2(150f, 10f), new Vector2(170f, 26f), "설정", null);
            titleButton = MenuButton(t, "Title", new Vector2(0.5f, 0.5f), new Vector2(150f, -22f), new Vector2(170f, 26f), "저장하고 타이틀로", null);
            haruButton = MenuButton(t, "Haru", new Vector2(0.5f, 0.5f), new Vector2(150f, -54f), new Vector2(170f, 26f), "하루와 함께: 켜짐", null);
        }

        private void OpenPause() {
            var g = Game.I;
            g.RequestPause(this);
            RefreshHaru(g);
            RefreshBranch(g);
            ArrangePause(g);
            Open(pause);
            UiKit.Select(resumeButton);   // 처음 선택 칸: 맨 위 계속하기
        }

        private int bookGroup;
        private StoryBookScreen storyBook;
        private Text statusLine;

        // 이야기책 창 — 이야기책 카드를 누르면 일시정지 창 대신 열리고, 닫으면 일시정지로 돌아온다
        private void OpenBook() {
            var g = Game.I;
            pause.SetActive(false);
            ShowBook(g);
            storyBook.Open();
            UiKit.Select(storyBook.CloseButton);
        }

        /// <summary>이야기책 창 — 씬에 놓인 것이 있으면 그것을, 없을 때만 만든다. 편집기 메뉴에서도 부른다.</summary>
        public StoryBookScreen EnsureStoryBook(Transform canvasT) {
            if (storyBook == null || storyBook.Root == null) {
                storyBook = StoryBookScreen.Build(canvasT, (parent, name, pos, size, text) => MenuButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null));
                storyBookWired = false;
            }
            return storyBook;
        }

        private bool storyBookWired;

        private void WireStoryBook() {
            if (storyBookWired) {
                return;
            }
            storyBookWired = true;
            storyBook.CloseButton.onClick.AddListener(() => playClick());
            storyBook.SwitchButton.onClick.AddListener(() => playClick());
            storyBook.CloseButton.onClick.AddListener(CloseBook);
            storyBook.SwitchButton.onClick.AddListener(() => {
                bookGroup = PauseLayout.NextBookGroup(bookGroup, BookGroups(Game.I).Count);
                ShowBook(Game.I);
            });
        }

        private bool IsBookOpen => storyBook != null && storyBook.IsOpen;

        private void CloseBook() {
            if (IsRecordOpen) {
                CloseRecord();
                return;
            }
            storyBook.Close();
        }

        private void ShowBook(Game g) {
            var groups = BookGroups(g);
            bookGroup = Mathf.Min(bookGroup, groups.Count - 1);
            var view = new StoryBookView { groupName = groups[bookGroup].name, canSwitch = groups.Count > 1 };
            foreach (var p in groups[bookGroup].pages) {
                view.pages.Add((p.title, p.done));
            }
            var open = view.pages.FindIndex(p => !p.done);
            view.allDone = open < 0;
            if (!view.allDone) {
                view.nowTitle = groups[bookGroup].pages[open].title;
                view.nowLine = groups[bookGroup].pages[open].objective;
            }
            for (int i = 0; i < view.talentLevels.Length; i++) {
                view.talentLevels[i] = GrowthService.TalentLevel(g.Growth, (TalentId)i);
            }
            view.levelText = GrowthService.LevelText(g.Growth);
            (view.xpInto, view.xpNeed) = GrowthService.XpProgress(g.Growth);
            view.footer = $"세상의 색 {Mathf.RoundToInt((1f - g.Story.Gray) * 100f)}%  ·  매력 {g.Village.Charm}  ·  조합 {g.Combos}회";
            view.zones = g.Story.Stage >= StoryStage.Book ? ZoneService.Summary(g.Data.Zones.List, g.Zones) : "";
            storyBook.Show(view);
        }

        // 이야기책의 권: 숲의 이야기 + 열린 각 권
        private static List<(string name, List<(string title, string objective, bool done)> pages)> BookGroups(Game g) {
            var groups = new List<(string name, List<(string title, string objective, bool done)> pages)>();
            var main = new List<(string title, string objective, bool done)>();
            var pages = g.Data.Story.Pages;
            for (int i = 0; i < pages.Count; i++) {
                main.Add((pages[i].Title, pages[i].Objective, g.Story.IsPageDone(i)));
            }
            groups.Add(("숲의 이야기", main));
            foreach (var v in g.Data.Volumes) {
                if (!g.IsVolumeOpen(v.Id)) {
                    continue;
                }
                var progress = VolumeService.Of(g.Volumes, v.Id);
                var list = new List<(string title, string objective, bool done)>();
                for (int i = 0; i < v.Pages.Count; i++) {
                    bool done = i < progress.Pages.Count && progress.Pages[i];
                    list.Add((v.Pages[i].Title, VolumeService.Objective(v.Pages[i], progress), done));
                }
                groups.Add((v.Name, list));
            }
            return groups;
        }

        private static readonly Color WindowEdge = Pal.Hex("#7a4a2a");
        private static readonly Color WindowBack = Pal.Hex("#1b1e36");
        private static readonly Color ResumeBack = Pal.Hex("#3d5a9e");
        private static readonly Color DangerBack = Pal.Hex("#5a2230");
        private static readonly Color DangerText = Pal.Hex("#ffb3b3");

        /// <summary>일시정지 창을 한 장으로 짠다 (씬에 저장된 옛 자리 · 옛 조각은 덮어쓰거나 숨긴다). 틀 · 요약 · 이야기책 카드는 없을 때만 더한다.</summary>
        private void ArrangePause(Game g) {
            // 기록은 화면의 기록 버튼 · 키 B 로 열고, 마법 도감 · 수집 도감 · 주력 재능 · 하루 · 목표 갈래는 기록 창으로 옮겼다 — 일시정지 창에서는 숨긴다
            foreach (var moved in new[] { codexButton, dexButton, talentButton, haruButton, branchButton }) {
                if (moved != null) {
                    moved.gameObject.SetActive(false);
                }
            }
            var oldBook = pause.transform.Find("Story Book");   // 옛 씬에 남은 기록 카드
            if (oldBook != null) {
                oldBook.gameObject.SetActive(false);
            }
            friendsButton.gameObject.SetActive(g.HasNeighbors);   // 하루를 만난 뒤부터
            EnsurePauseWindow();
            statusLine.text = StatusText(g);
            var cards = new Dictionary<string, Button> {
                { "Resume", resumeButton }, { "Codex", codexButton }, { "Settings", settingsButton }, { "Dex", dexButton },
                { "Photo", photoButton }, { "Friends", friendsButton }, { "Branch", branchButton }, { "Haru", haruButton }, { "Talent", talentButton }, { "Title", titleButton }
            };
            var visible = new HashSet<string>();
            foreach (var pair in cards) {
                if (pair.Value != null && pair.Value.gameObject.activeSelf) {
                    visible.Add(pair.Key);
                }
            }
            var slots = PauseLayout.Cards(visible);
            var chips = new Dictionary<string, Color> {
                { "Codex", Pal.Hex("#5fb4e8") }, { "Settings", Pal.Hex("#c8c8d8") }, { "Dex", Pal.Hex("#a7f070") },
                { "Photo", Pal.Hex("#f4a261") }, { "Friends", Pal.Hex("#ff8fa3") }, { "Branch", Pal.Hex("#ffd23f") }, { "Haru", Pal.Hex("#ff8fa3") }, { "Talent", Pal.Hex("#7ad7c1") }, { "Title", Pal.Hex("#e8432f") }
            };
            foreach (var pair in cards) {
                if (pair.Value == null) {
                    continue;
                }
                if (pair.Key == "Resume") {
                    StyleResume();
                } else {
                    CardButton.Apply(pair.Value, CardIconKey(pair.Key), chips[pair.Key]);
                }
            }
            RefreshTalent(g);   // 카드 그림이 만들어진 뒤에 주력 재능 그림과 자리를 나눈다
            CardButton.Tint(titleButton, DangerBack, DangerText);
            UiKit.SetButtonText(resumeButton, "계속하기");
            for (int i = 0; i < slots.Count; i++) {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = NeighborButton(cards, slots, i, Vector2Int.up);
                nav.selectOnDown = NeighborButton(cards, slots, i, Vector2Int.down);
                nav.selectOnLeft = NeighborButton(cards, slots, i, Vector2Int.left);
                nav.selectOnRight = NeighborButton(cards, slots, i, Vector2Int.right);
                cards[slots[i].key].navigation = nav;
            }
            var frame = PauseLayout.FrameFor(slots);   // 보이는 카드 높이에 맞춰 창을 줄이고 가운데에 둔다
            foreach (var slot in slots) {
                var rect = (RectTransform)cards[slot.key].transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = slot.pos + new Vector2(0f, frame.shiftY);
                rect.sizeDelta = slot.size;
            }
            FitPauseWindow(frame);
        }

        // 틀 · 제목 · 구분선 · 요약 줄도 같은 만큼 옮기고 틀 크기를 줄인다
        private void FitPauseWindow(PauseLayout.Frame frame) {
            var t = pause.transform;
            var shift = new Vector2(0f, frame.shiftY);
            Resize(t.Find("Window Frame"), Vector2.zero, frame.outer);
            Resize(t.Find("Window Inner"), Vector2.zero, frame.inner);
            Resize(t.Find("Divider"), new Vector2(0f, PauseLayout.DividerY) + shift, null);
            Resize(t.Find("Heading"), PauseLayout.TitlePos + shift, null);
            Resize(statusLine.transform, PauseLayout.SummaryPos + shift, null);
        }

        private static void Resize(Transform piece, Vector2 pos, Vector2? size) {
            var r = (RectTransform)piece;
            r.anchoredPosition = pos;
            if (size.HasValue) {
                r.sizeDelta = size.Value;
            }
        }

        private static string StatusText(Game g) {
            var dn = g.DayNight;
            int hour = Mathf.FloorToInt(dn.Hour);
            int minute = Mathf.FloorToInt((dn.Hour - hour) * 60f);
            return PauseLayout.Status(DayClockService.SeasonName(dn.Clock.Day), DayClockService.DayOfSeason(dn.Clock.Day), hour, minute);
        }

        // 바깥 틀 · 안 틀 · 제목 · 구분선 · 요약 줄 (옛 이야기 상자와 재능 요약 글은 숨긴다)
        private void EnsurePauseWindow() {
            if (statusLine != null) {
                return;
            }
            var t = pause.transform;
            var center = new Vector2(0.5f, 0.5f);
            foreach (var old in new[] { "Book", "Growth" }) {
                var piece = t.Find(old);
                if (piece != null) {
                    piece.gameObject.SetActive(false);
                }
            }
            var pieces = new[] {
                UiKit.Box(t, "Window Frame", center, Vector2.zero, PauseLayout.WindowSize, WindowEdge),
                UiKit.Box(t, "Window Inner", center, Vector2.zero, PauseLayout.InnerSize, WindowBack),
                UiKit.Line(t, "Divider", new Vector2(0f, PauseLayout.DividerY), new Vector2(PauseLayout.ContentWidth, 2f), Pal.Hex("#3a3d5c"))
            };
            for (int i = 0; i < pieces.Length; i++) {
                pieces[i].raycastTarget = false;
                pieces[i].transform.SetSiblingIndex(i);
            }
            var heading = t.Find("Heading");
            if (heading != null) {
                var title = heading.GetComponent<Text>();
                var r = title.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = center;
                r.anchoredPosition = PauseLayout.TitlePos;
                r.sizeDelta = PauseLayout.TitleSize;
                title.fontSize = 18;
                heading.SetSiblingIndex(pieces.Length);
            }
            statusLine = UiKit.Label(t, "Status", center, PauseLayout.SummaryPos, PauseLayout.SummarySize, 10, TextAnchor.MiddleCenter, UiKit.Paper, "");
            UiKit.SetOutline(statusLine, false);
        }

        // 계속하기: 파란 바탕에 큰 글자, 고른 칸 테두리는 다른 카드와 같다
        private void StyleResume() {
            CardButton.ApplyPlain(resumeButton);
            CardButton.Tint(resumeButton, ResumeBack, UiKit.Paper);
            resumeButton.GetComponentInChildren<Text>().fontSize = 16;
        }

        // 그림 파일 이름(ui_card_*)과 카드 이름이 다른 둘
        private static string CardIconKey(string card) {
            return card == "Dex" ? "collect" : card == "Haru" ? "day" : card.ToLowerInvariant();
        }

        private static Button NeighborButton(Dictionary<string, Button> cards, List<PauseLayout.Slot> slots, int from, Vector2Int dir) {
            int to = PauseLayout.Neighbor(slots, from, dir);
            return to < 0 ? null : cards[slots[to].key];
        }

        private void ClosePause() {
            pause.SetActive(false);
            Game.I.ReleasePause(this);
        }

        // 혼자 할 때, 하루를 만난 뒤에만 보인다
        private void RefreshHaru(Game g) {
            haruButton.gameObject.SetActive(g.Mode == GameMode.Solo && g.Companion.Joined);
            UiKit.SetButtonText(haruButton, "하루와 함께: " + (g.Companion.Resting ? "꺼짐" : "켜짐"));
        }

        private void ToggleHaru() {
            var g = Game.I;
            g.SetCompanion(g.Companion.Toggle());
            g.Save();
            RefreshHaru(g);
        }

        /// <summary>일시정지의 목표 갈래 버튼 (패드로 고르는 곳). 없을 때만 더한다.</summary>
        public bool EnsureBranchButton() {
            if (branchButton != null || pause == null) {
                return false;
            }
            branchButton = MenuButton(pause.transform, "Branch", new Vector2(0.5f, 0.5f), new Vector2(150f, -150f), new Vector2(170f, 26f), "목표 갈래", null);
            return true;
        }

        /// <summary>일시정지의 재능 버튼(주력 재능 고르기)과 레벨 · 재능 요약. 없을 때만 더한다.</summary>
        public bool EnsureTalentButton() {
            if (pause == null) {
                return false;
            }
            bool isNewButton = talentButton == null;
            if (isNewButton) {
                talentButton = MenuButton(pause.transform, "Talent", new Vector2(0.5f, 0.5f), new Vector2(0f, -112f), new Vector2(180f, 30f), "주력 재능: 없음", null);
            }
            // 씬에 저장된 버튼은 살아 있어도 비공개 아이콘 필드는 비어 있으니 이름으로 다시 잇고, 없을 때만 만든다
            if (talentIcon == null) {
                var saved = talentButton.transform.Find(TalentIconName);
                talentIcon = saved != null ? saved.GetComponent<Image>() : null;
            }
            if (talentIcon != null) {
                return isNewButton;
            }
            talentIcon = UiKit.Picture(talentButton.transform, TalentIconName, new Vector2(0f, 0.5f), new Vector2(TalentIconInset, 0f), new Vector2(TalentIconSize, TalentIconSize), null);
            talentIcon.raycastTarget = false;
            talentIcon.gameObject.SetActive(false);
            return true;
        }

        private void RefreshTalent(Game g) {
            UiKit.SetButtonText(talentButton, GrowthService.FocusText(g.Growth));
            // 주력 재능의 아이콘 (주력이 없거나 그림 파일이 없으면 숨긴다)
            var icon = g.Growth.Focus == GrowthState.NoFocus ? null : FileArt.Talent((TalentId)g.Growth.Focus);
            talentIcon.sprite = icon;
            talentIcon.gameObject.SetActive(icon != null);
            var cardIcon = talentButton.transform.Find("Card Icon");
            if (cardIcon != null) {
                cardIcon.gameObject.SetActive(icon == null);   // 주력 재능 그림이 있으면 카드 그림 자리를 대신 쓴다
            }
        }

        private void NextTalentFocus() {
            var g = Game.I;
            g.CycleTalentFocus();
            RefreshTalent(g);
        }

        private void RefreshBranch(Game g) {
            branchButton.gameObject.SetActive(g.IsBranchUnlocked);
            var spec = BranchService.Find(g.Data.Branches, g.Branch.Selected);
            UiKit.SetButtonText(branchButton, "목표 갈래: " + (spec == null ? "고르기" : spec.Name));
        }

        private void NextBranch() {
            var g = Game.I;
            g.SelectBranch(BranchService.NextId(g.Branch, g.Data.Branches));
            RefreshBranch(g);
        }

        public static string StoryLine(bool done, string title, string objective) {
            return done ? $"<color=#a7f070>☑ {title}</color>" : $"□ {title}\n   {objective}";
        }

        // ---------- 설정 ----------
        private void LayoutSettings(Transform canvasT) {
            settings = MakeScreen(canvasT, "Settings Panel", 0.92f);
            var t = settings.transform;
            Heading(t, "설정", -30f);
            musicText = Stepper(t, 50f, "Music", "음악 70%", out musicDown, out musicUp);
            sfxText = Stepper(t, 18f, "Sfx", "효과음 70%", out sfxDown, out sfxUp);
            shakeButton = MenuButton(t, "Shake", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(260f, 26f), "화면 흔들림·번쩍임: 켜짐", null);
            fullButton = MenuButton(t, "Full", new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(260f, 26f), "전체 화면: 켜짐", null);
            backButton = CenterButton(t, "Back", -92f, "X", null);
            shakeText = shakeButton.GetComponentInChildren<Text>();
            fullText = fullButton.GetComponentInChildren<Text>();
        }

        private static Text Stepper(Transform t, float y, string id, string sample, out Button down, out Button up) {
            down = MenuButton(t, id + "Down", new Vector2(0.5f, 0.5f), new Vector2(-110f, y), new Vector2(36f, 26f), "◀", null);
            var text = UiKit.Label(t, id, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(160f, 26f), 14, TextAnchor.MiddleCenter, UiKit.Paper, sample);
            up = MenuButton(t, id + "Up", new Vector2(0.5f, 0.5f), new Vector2(110f, y), new Vector2(36f, 26f), "▶", null);
            return text;
        }

        private void Change(Func<GameSettings, GameSettings> edit) {
            var g = Game.I;
            g.ApplySettings(edit(g.Settings));
            RefreshSettings();
        }

        private void RefreshSettings() {
            var s = Game.I.Settings;
            ArrangeSettings();
            UiKit.SetButtonText(difficultyButton, "난이도");
            difficultyPill.text = SettingsLayout.DifficultyValue(Game.I.DifficultyRule);
            musicText.text = $"{Mathf.RoundToInt(s.Music * 100f)}%";
            sfxText.text = $"{Mathf.RoundToInt(s.Sfx * 100f)}%";
            FillPips(musicPips, s.Music);
            FillPips(sfxPips, s.Sfx);
            shakeText.text = "화면 흔들림·번쩍임";
            RefreshDepthRow(s);
            fullText.text = Application.isMobilePlatform ? "전체 화면 (모바일은 항상)" : "전체 화면";
            SetPill(shakePill, s.ScreenShake);
            SetPill(fullPill, Application.isMobilePlatform || s.Fullscreen);
        }

        private Image[] musicPips, sfxPips;
        private Text shakePill, fullPill, difficultyPill;
        private bool settingsArranged;
        private static readonly Color PipOn = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color PipOff = new Color(0.1f, 0.11f, 0.19f, 1f);

        private static void FillPips(Image[] pips, float value) {
            int filled = SettingsLayout.FilledPips(value);
            for (int i = 0; i < pips.Length; i++) {
                pips[i].color = i < filled ? PipOn : PipOff;
            }
        }

        private static void SetPill(Text pill, bool on) {
            pill.text = on ? "켜짐" : "꺼짐";
            pill.color = on ? UiKit.Good : new Color(0.58f, 0.69f, 0.76f, 1f);
        }

        // 설정 줄을 카드로 한 번 정리한다 (씬에 저장된 옛 자리는 덮어쓴다): 이름 · 조절 · 값
        private void ArrangeSettings() {
            if (settingsArranged) {
                return;
            }
            settingsArranged = true;
            if (IsBaked(settings)) {
                AdoptSettings();
                return;
            }
            var ys = SettingsLayout.Rows();
            var center = new Vector2(0.5f, 0.5f);
            var rowSize = new Vector2(SettingsLayout.RowWidth, SettingsLayout.RowHeight);
            var steppers = new[] { (musicText, musicDown, musicUp, "음악", ys[0]), (sfxText, sfxDown, sfxUp, "효과음", ys[1]) };
            var pipSets = new List<Image[]>();
            foreach (var (percent, down, up, label, y) in steppers) {
                var row = UiKit.Box(settings.transform, label + " Row", center, new Vector2(0f, y), rowSize, new Color(0.17f, 0.19f, 0.31f, 1f));
                row.raycastTarget = false;
                row.transform.SetAsFirstSibling();
                var name = UiKit.Label(row.transform, "Name", center, new Vector2(SettingsLayout.NameX, 0f), new Vector2(SettingsLayout.NameWidth, 20f), 12, TextAnchor.MiddleLeft, UiKit.Paper, label);
                name.alignment = TextAnchor.MiddleLeft;
                Place(down, row.transform, SettingsLayout.DownX, y);
                Place(up, row.transform, SettingsLayout.UpX, y);
                percent.transform.SetParent(row.transform, false);
                var pr = percent.rectTransform;
                pr.anchorMin = pr.anchorMax = center;
                pr.anchoredPosition = new Vector2(SettingsLayout.PercentX, 0f);
                pr.sizeDelta = new Vector2(SettingsLayout.PercentWidth, 20f);
                percent.fontSize = 12;
                percent.alignment = TextAnchor.MiddleRight;
                var pips = new Image[SettingsLayout.PipCount];
                for (int i = 0; i < pips.Length; i++) {
                    pips[i] = UiKit.Box(row.transform, "Pip " + (i + 1), center, new Vector2(SettingsLayout.PipX(i), 0f), new Vector2(SettingsLayout.PipWidth, 14f), PipOff);
                    pips[i].raycastTarget = false;
                }
                pipSets.Add(pips);
            }
            musicPips = pipSets[0];
            sfxPips = pipSets[1];
            shakePill = ValueRow(shakeButton, ys[2], UiKit.Good);
            fullPill = ValueRow(fullButton, ys[3], UiKit.Good);
            difficultyPill = ValueRow(difficultyButton, ys[4], UiKit.Gold);
            LinkSettingsRows();
        }

        // 위쪽 줄의 ◀ ▶ 는 화면 가운데 줄에 두고, 줄 안쪽 좌표로 옮긴다
        private static void Place(Button b, Transform row, float x, float rowY) {
            b.transform.SetParent(row, false);
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, 0f);
            r.sizeDelta = new Vector2(SettingsLayout.StepSize, SettingsLayout.StepSize);
            var label = b.GetComponentInChildren<Text>();
            if (label != null) {
                label.fontSize = 10;
            }
        }

        // 이름은 줄 가운데, 값은 오른쪽 (음량 퍼센트와 같은 오른쪽 끝). 색 칩 · 그림 없이 글자만
        private static Text ValueRow(Button b, float y, Color valueColor) {
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(SettingsLayout.RowWidth, SettingsLayout.RowHeight);
            CardButton.ApplyPlain(b);
            var name = b.GetComponentInChildren<Text>();
            name.fontSize = CardButton.NameSize;
            name.alignment = TextAnchor.MiddleCenter;
            var anchor = new Vector2(0.5f, 0.5f);
            var value = UiKit.Label(b.transform, "Value", anchor, new Vector2(SettingsLayout.ValueRight - SettingsLayout.ValueWidth * 0.5f, 0f), new Vector2(SettingsLayout.ValueWidth, 20f), 12, TextAnchor.MiddleRight, valueColor, "");
            value.alignment = TextAnchor.MiddleRight;
            value.horizontalOverflow = HorizontalWrapMode.Overflow;   // 값은 한 줄 — 줄 밖으로 두 줄 넘치지 않게
            return value;
        }

        private void LinkSettingsRows() {
            Link(musicUp, depthButton, sfxUp, musicDown, null);
            Link(musicDown, depthButton, sfxDown, null, musicUp);
            Link(sfxUp, musicUp, shakeButton, sfxDown, null);
            Link(sfxDown, musicDown, shakeButton, null, sfxUp);
            Link(shakeButton, sfxUp, fullButton, null, null);
            Link(fullButton, shakeButton, difficultyButton, null, null);
            Link(difficultyButton, fullButton, controlsButton, null, null);
            Link(controlsButton, difficultyButton, backButton, null, null);
            Link(backButton, controlsButton, null, null, null);
        }

        private static void Link(Button b, Selectable up, Selectable down, Selectable left, Selectable right) {
            b.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        private void OpenSettings(GameObject from) {
            returnTo = from;
            from.SetActive(false);
            RefreshSettings();
            Open(settings);
            UiKit.Select(musicUp);   // 처음 선택 칸: 첫 줄
        }

        private void CloseSettings() {
            settings.SetActive(false);
            var back = returnTo != null ? returnTo : pause;
            Open(back);
            if (back == pause) {
                UiKit.Select(settingsButton);   // 나온 자리(설정 카드)에 선택을 돌려둔다
            }
        }

        // ---------- 마법 도감 ----------
        private void LayoutCodex(Transform canvasT) {
            codex = MakeScreen(canvasT, "Codex Panel", 0.94f);
            var t = codex.transform;
            Heading(t, "마법 도감", -18f, 20);
            codexText = UiKit.Label(t, "Text", new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 260f), 11, TextAnchor.UpperLeft, UiKit.Paper, "마법 설명이 여기 보여요");
            codexClose = CenterButton(t, "Close", -150f, "X", null);
        }

        private const float CodexWidth = 600f;
        private const int CodexSectionSize = 12;
        private RectTransform codexGrids;

        private void OpenCodex(GameObject from) {
            returnTo = from;
            from.SetActive(false);
            codexText.gameObject.SetActive(false);   // 예전 글 칸 — 카드로 바뀌어 쓰지 않는다
            BuildCodexCards(Game.I);
            Open(codex);
        }

        // 속성 마법 · 조합 마법을 카드 칸으로 (열 때마다 다시 그려 배운 것이 바로 보인다)
        private void BuildCodexCards(Game g) {
            if (codexGrids != null) {
                Destroy(codexGrids.gameObject);
            }
            var heading = codex.transform.Find("Heading");   // 씬에 구워진 옛 제목 글도 같은 이름으로
            if (heading != null) {
                heading.GetComponent<Text>().text = "마법 도감";
            }
            codexGrids = UiKit.Stretch(codex.transform, "Cards");
            var learned = new HashSet<string>();
            foreach (var e in g.LearnedMagic) {
                learned.Add(e.Id);
            }
            var elements = CodexCards.Elements(g.Data.Magic.Elements, learned, i => g.Data.Story.Pages[i].Title);
            var combos = CodexCards.Combos(g.Data.Magic.Combos, id => g.Data.Magic.FindElement(id).Name, new HashSet<string>(g.FoundCombos));
            float y = 44f;
            y = CodexSection(codexGrids, y, $"속성 마법 ({learned.Count}/{elements.Count})", elements, elements.Count, 56f);
            CodexSection(codexGrids, y, $"조합 마법 ({combos.FindAll(c => c.IsFound).Count}/{combos.Count}) — 괴물 머리 위 속성 구슬에 다른 속성을 맞히면 터져요", combos, combos.Count, 46f);
        }

        private static float CodexSection(Transform parent, float top, string title, List<CodexCard> cards, int columns, float cardHeight) {
            var label = UiKit.Label(parent, "Section", new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(CodexWidth, 14f), CodexSectionSize, TextAnchor.MiddleLeft, UiKit.Gold, title);
            UiKit.SetOutline(label, false);
            float gridTop = top + 16f;
            var grid = CodexGrid.Build(parent, "Grid", gridTop, CodexWidth, columns, cardHeight, cards);
            return gridTop + grid.sizeDelta.y + 6f;
        }

        private void CloseCodex() {
            if (IsRecordOpen) {
                CloseRecord();
                return;
            }
            var g = Game.I;
            codex.SetActive(false);
            g.ReleasePause(codex);
            if (returnTo != null) {
                Open(returnTo);
            }
        }

        private void LayoutClear(Transform canvasT) {
            clear = MakeScreen(canvasT, "Clear Panel", 0.85f);
            var t = clear.transform;
            Heading(t, "「숲의 이야기」 완성!", -60f);
            clearText = UiKit.Label(t, "Stats", new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(500f, 60f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "플레이 기록이 여기 보여요");
            keepButton = CenterButton(t, "Keep", -100f, "계속 섬 꾸미기", null);
            clearTitleButton = CenterButton(t, "Title", -132f, "타이틀로", null);
        }

        private const float ClearGridTop = 112f;
        private const float ClearGridWidth = 540f;
        private const float ClearCardHeight = 42f;
        private RectTransform clearGrid;

        public void ShowChapterClear(bool isEnding = false) {
            var g = Game.I;
            HideAll();
            int min = Mathf.FloorToInt(g.PlayTime / 60f);
            if (clearGrid != null) {
                Destroy(clearGrid.gameObject);
            }
            var stats = CodexCards.ClearStats(min, g.Kills, g.Grazes, g.Combos, g.Village.VillageLevel, g.Village.Charm, g.FoundCombos.Count, g.Data.Magic.Combos.Count);
            clearGrid = CodexGrid.Build(clear.transform, "Clear Stats", ClearGridTop, ClearGridWidth, 4, ClearCardHeight, stats);
            ApplyClearLayout();   // 씬에 구워진 자리가 있으면 그대로 둔다
            ShowEndingArt(isEnding);
            clearText.text = isEnding ? "잿빛 왕에게 불씨를 나눠 주었어요. 이야기는 끝났지만 섬은 계속 자라요 — 마을과 도감을 마음껏 채워 보세요." : "이야기책을 모두 채웠어요. 마을과 도감은 계속 채울 수 있어요.";
            g.Sfx.Play("win");
            g.RequestPause(clear);   // 뒤에서 게임이 흐르지 않게. 창이 꺼지면 안전장치가 치운다
            Open(clear);
        }

        /// <summary>화면을 덮는 완성 · 큰 목표 창이 열려 있는가 (그 뒤에 일시정지 창을 열면 가려진 채 남는다).</summary>
        public bool IsCoveringScreenOpen => clear.activeSelf || (bigGoal != null && bigGoal.activeSelf);

        public void HideAll() {
            if (IsRecordOpen) {
                CloseRecord();
                recordTabs.Hide();
            }
            settings.SetActive(false);
            if (clear.activeSelf) {
                clear.SetActive(false);
                Game.I.ReleasePause(clear);
            }
            CloseSleep();
            CloseSummary();
            CloseBigGoal();
            if (codex.activeSelf) {
                codex.SetActive(false);
                Game.I.ReleasePause(codex);
            }
            if (friends != null) {
                friends.SetActive(false);
            }
            if (IsHomeOpen) {
                home.SetActive(false);
                Game.I.ReleasePause(home);
            }
            if (storyBook != null) {
                storyBook.Close();
            }
            if (pause.activeSelf) {
                ClosePause();
            } else if (Game.I != null) {
                Game.I.ReleasePause(this);   // 도감 · 설정이 일시정지 창을 가린 채였어도 멈춤은 푼다
            }
        }

        // ---------- 잠자기 · 하루 정산 ----------
        private void LayoutSleep(Transform canvasT) {
            sleep = MakeScreen(canvasT, "Sleep Panel", 0.75f);
            var t = sleep.transform;
            Heading(t, "따뜻한 모닥불", -60f);
            sleepText = UiKit.Label(t, "Sub", new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(600f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "자면 저장하고 다음 날 아침이 돼요.");
            // "아직"이 첫 버튼: 공격 키를 누른 채 열려도 실수로 잠들지 않게
            notYetButton = CenterButton(t, "NotYet", 10f, "아직", null);
            sleepButton = CenterButton(t, "Sleep", -22f, "잠자기 (다음 날 아침)", null);
            // 침공 세기는 고르지 않고 끝낸 페이지로 정해진다 — 이 밤의 세기만 알려 준다
            threatText = UiKit.Label(t, "Threat", new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(600f, 20f), 12, TextAnchor.MiddleCenter, UiKit.Gold, "오늘 밤 침공: 잔잔");
            tipButton = CenterButton(t, "Tip", -54f, "모모의 팁 듣기", null);
        }

        public void ShowSleep(bool canSleep, Action onTip) {
            tellTip = onTip;
            bool invading = Game.I.Invasion.HasStarted;
            sleepButton.interactable = canSleep && !invading;
            // 집에서 열면 팁 버튼은 없다 (팁은 모모에게 말 걸기)
            tipButton.gameObject.SetActive(onTip != null);
            homeEnterButton.gameObject.SetActive(onTip == null && Game.I.Data.Furniture.Count > 0);
            var title = sleep.transform.Find("Heading");
            if (title != null) {
                title.GetComponent<Text>().text = onTip == null ? "포근한 우리 집" : "따뜻한 모닥불";
            }
            sleepText.text = invading ? "지금은 잘 수 없어 — 침공이 왔어요!"
                : canSleep ? "자면 저장하고 다음 날 아침이 돼요." : "둘 다 여기 있어야 잘 수 있어요.";
            RefreshThreat();
            Game.I.RequestPause(sleep);
            Open(sleep);
        }

        private void RefreshThreat() {
            var g = Game.I;
            threatText.text = g.InvasionUnlocked ? $"오늘 밤 침공: {Game.ThreatName(g.CurrentThreat)}" : "아직 침공이 없어요";
        }

        private void CloseSleep() {
            if (!sleep.activeSelf) {
                return;
            }
            sleep.SetActive(false);
            Game.I.ReleasePause(sleep);
        }

        /// <summary>일시정지의 사진 모드 버튼. 없을 때만 더한다.</summary>
        public bool EnsurePhotoButton() {
            if (photoButton != null || pause == null) {
                return false;
            }
            photoButton = MenuButton(pause.transform, "Photo", new Vector2(0.5f, 0.5f), new Vector2(150f, -118f), new Vector2(170f, 26f), "사진 모드", null);
            return true;
        }

        /// <summary>설정의 난이도 버튼. 없을 때만 더한다.</summary>
        public bool EnsureDifficultyButton() {
            if (difficultyButton != null || settings == null) {
                return false;
            }
            difficultyButton = MenuButton(settings.transform, "Difficulty", new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(260f, 26f), "난이도: 보통", null);
            return true;
        }

        private Text controlsPill;
        public const string ControlsButtonName = "Controls";

        /// <summary>설정의 '조작 안내' 줄 (난이도 줄 아래). 씬에 있으면 그대로 쓰고, 없을 때만 만든다. 새로 만들었으면 true.</summary>
        public bool EnsureControlsButton() {
            if (settings == null) {
                return false;
            }
            if (controlsButton == null) {
                var found = settings.transform.Find(ControlsButtonName);
                controlsButton = found != null ? found.GetComponent<Button>() : null;
            }
            if (controlsButton != null) {
                controlsPill = settingsPillOf(controlsButton);
                return false;
            }
            controlsButton = MenuButton(settings.transform, ControlsButtonName, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, "조작 안내", null);
            controlsPill = ValueRow(controlsButton, SettingsLayout.Rows()[SettingsLayout.RowCount - 1], UiKit.Paper);
            controlsPill.text = "H 키";
            return true;
        }

        // 설정 → 조작 안내: 멈춘 채 모든 조작 화면을 보고, 닫으면 설정으로 돌아온다 (게임 중 H 키는 그대로)
        private void OpenControlsFromSettings() {
            var g = Game.I;
            if (g == null || g.Guide == null) {
                return;
            }
            settings.SetActive(false);
            g.Guide.ShowAllFromMenu(() => {
                Open(settings);
                UiKit.Select(controlsButton);
            });
        }

        // 처음 열 때 만든다. 닫으면 일시정지 창으로 돌아온다
        private void OpenPhotoMode() {
            if (photo == null) {
                photo = gameObject.AddComponent<PhotoMode>();
                photo.store = SceneServices.CreatePhotoStore();
            }
            ClosePause();
            photo.Open(OpenPause);
        }

        /// <summary>일시정지의 수집 도감 버튼. 없을 때만 더한다.</summary>
        public bool EnsureDexButton() {
            if (dexButton != null || pause == null) {
                return false;
            }
            dexButton = MenuButton(pause.transform, "Dex", new Vector2(0.5f, 0.5f), new Vector2(150f, -86f), new Vector2(170f, 26f), "수집 도감", null);
            return true;
        }

        /// <summary>새 게임을 여는 큰 목표 한 장. 예전에 놓은 화면에는 없을 때만 더한다.</summary>
        public bool EnsureBigGoal() {
            if (bigGoal != null || canvas == null && summary == null) {
                return false;
            }
            var root = summary != null ? summary.transform.parent : canvas.transform;
            bigGoal = MakeScreen(root, "Big Goal Panel", 0.88f);
            var t = bigGoal.transform;
            UiKit.Label(t, "Message", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 30f), 16, TextAnchor.MiddleCenter, UiKit.Gold,
                "사라진 사람들을 데려오려면, 마을에 다시 불을 밝혀야 해.");
            bigGoalClose = MenuButton(t, "Close", Vector2.one, new Vector2(-26f, -26f), new Vector2(28f, 28f), "X", null);
            bigGoal.SetActive(false);
            return true;
        }

        public void ShowBigGoal() {
            Game.I.RequestPause(bigGoal);
            Open(bigGoal);
        }

        private void CloseBigGoal() {
            if (bigGoal == null || !bigGoal.activeSelf) {
                return;
            }
            bigGoal.SetActive(false);
            Game.I.ReleasePause(bigGoal);
        }

        private void LayoutSummary(Transform canvasT) {
            summary = MakeScreen(canvasT, "Day Summary Panel", 0.88f);
            var t = summary.transform;
            summaryTitle = Heading(t, "1일째 하루가 끝났어요", -60f);
            summaryText = UiKit.Label(t, "Stats", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(500f, 100f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "물리친 괴물 0\n번 골드 0\n짓거나 강화한 건물 0");
            okButton = CenterButton(t, "Ok", -60f, "아침 시작", null);
            EnsureSummaryCard();
        }

        /// <summary>정산을 카드 모양으로: 제목 · 내일 할 일 · X 를 카드 안으로 옮긴다. 이미 카드면 그대로.</summary>
        public bool EnsureSummaryCard() {
            if (summaryCard != null && summary != null) {
                return SummaryCard.UpgradeOldSize((RectTransform)summaryCard.transform);
            }
            if (summaryCard != null || summary == null) {
                return false;
            }
            summaryCard = SummaryCard.Create(summary.transform);
            var title = summaryTitle.rectTransform;
            title.SetParent(summaryCard.ribbon, false);
            Fit(title, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            summaryTitle.fontSize = 18;
            var goal = summaryText.rectTransform;
            goal.SetParent(summaryCard.next, false);
            Fit(goal, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -20f));
            summaryText.fontSize = 12;
            var ok = (RectTransform)okButton.transform;
            ok.SetParent(summaryCard.transform, false);
            UiKit.DockClose(okButton, 4f, 22f);
            ok.anchoredPosition = new Vector2(-4f, -4f);
            ok.sizeDelta = new Vector2(22f, 22f);
            return true;
        }

        /// <summary>정산 카드 아래의 큰 "아침 시작" 버튼. 작은 X 만으로는 닫는 곳을 못 찾아 멈춘 것처럼 보였다. 없을 때만 더한다.</summary>
        public bool EnsureMorningButton() {
            if (morningButton != null || summaryCard == null) {
                return false;
            }
            morningButton = MenuButton(summaryCard.transform, "Morning", new Vector2(0.5f, 0f), new Vector2(0f, SummaryCard.MorningBottom),
                SummaryCard.MorningSize, "아침 시작", null);
            morningButton.GetComponentInChildren<Text>().fontSize = SummaryCard.MorningFont;
            return true;
        }

        private static void Fit(RectTransform r, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) {
            r.anchorMin = min;
            r.anchorMax = max;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
        }

        // 단추를 코드와 잇는다 (글자 · 위치 · 크기는 씬에 있는 그대로)
        // 누름 소리는 Bind 가 모든 버튼에 한 번만 붙인다 (씬에서 불러온 버튼과 같은 길)
        private static Button MenuButton(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string text, Action onClick) {
            return UiKit.MakeButton(parent, name, anchor, pos, size, text, onClick, false);
        }

        private void Bind() {
            EnsureCloseDocked();
            WireStoryBook();
            // 씬에 놓인 버튼에는 MakeButton 이 붙인 누름 소리가 저장되지 않는다
            foreach (var button in new[] { resumeButton, codexButton, settingsButton, titleButton, haruButton, dexButton,
                musicDown, musicUp, sfxDown, sfxUp, shakeButton, depthButton, fullButton, backButton, codexClose,
                keepButton, clearTitleButton, notYetButton, sleepButton, tipButton, okButton, morningButton, bigGoalClose, photoButton, branchButton, talentButton, difficultyButton, controlsButton, friendsButton, friendsClose }) {
                button.onClick.AddListener(() => playClick());
            }
            AddRecordClickSounds();
            resumeButton.onClick.AddListener(ClosePause);
            codexButton.onClick.AddListener(() => OpenCodex(pause));
            photoButton.onClick.AddListener(OpenPhotoMode);
            friendsButton.onClick.AddListener(OpenFriends);
            friendsClose.onClick.AddListener(CloseFriends);
            BindHome();
            settingsButton.onClick.AddListener(() => OpenSettings(pause));
            UiKit.ConfirmTwice(titleButton, titleButton.GetComponentInChildren<Text>().text, () => Game.I.ReturnToTitle());
            haruButton.onClick.AddListener(ToggleHaru);
            branchButton.onClick.AddListener(NextBranch);
            talentButton.onClick.AddListener(NextTalentFocus);
            musicDown.onClick.AddListener(() => Change(s => s.With(music: Mathf.Clamp01(s.Music - 0.1f))));
            musicUp.onClick.AddListener(() => Change(s => s.With(music: Mathf.Clamp01(s.Music + 0.1f))));
            sfxDown.onClick.AddListener(() => Change(s => s.With(sfx: Mathf.Clamp01(s.Sfx - 0.1f))));
            sfxUp.onClick.AddListener(() => Change(s => s.With(sfx: Mathf.Clamp01(s.Sfx + 0.1f))));
            shakeButton.onClick.AddListener(() => Change(s => s.With(screenShake: !s.ScreenShake)));
            fullButton.onClick.AddListener(() => Change(s => s.With(fullscreen: !s.Fullscreen)));
            backButton.onClick.AddListener(CloseSettings);
            difficultyButton.onClick.AddListener(() => {
                Game.I.ChangeDifficulty();
                RefreshSettings();
            });
            controlsButton.onClick.AddListener(OpenControlsFromSettings);
            depthButton.onClick.AddListener(() => Change(st => st.With(depthEffects: !st.DepthEffects)));
            codexClose.onClick.AddListener(CloseCodex);
            keepButton.onClick.AddListener(HideAll);
            clearTitleButton.onClick.AddListener(() => Game.I.ReturnToTitle());
            notYetButton.onClick.AddListener(CloseSleep);
            sleepButton.onClick.AddListener(() => {
                CloseSleep();
                Game.I.Sfx.Play(SoundBank.Sleep);
                Game.I.DayNight.Sleep();
            });
            tipButton.onClick.AddListener(() => {
                CloseSleep();
                tellTip?.Invoke();
            });
            okButton.onClick.AddListener(CloseSummary);
            morningButton.onClick.AddListener(CloseSummary);
            bigGoalClose.onClick.AddListener(CloseBigGoal);
            dexButton.onClick.AddListener(() => {
                ClosePause();
                Game.I.LifeScreen.OpenBook(OpenPause);   // X 를 누르면 일시정지 창으로 돌아온다
            });
        }

        public void ShowDaySummary(int day, DayTally today, int wood, int stone, string sold, string grown, string objective, string night) {
            EnsureSummaryCard();
            summaryTitle.text = $"{day}일째 하루 끝!";
            summaryCard.Show(today, wood, stone, sold, grown, night);
            summaryText.text = objective;
            Game.I.RequestPause(summary);
            Open(summary);
        }

        /// <summary>창을 닫는 버튼(X · 아직 · 아침 시작)을 모두 오른쪽 위 X 로.</summary>
        public bool EnsureCloseDocked() {
            bool changed = false;
            foreach (var b in new[] { backButton, codexClose, notYetButton, okButton, bigGoalClose, friendsClose }) {
                changed |= UiKit.DockClose(b);
            }
            return changed;
        }

        private void CloseSummary() {
            if (!summary.activeSelf) {
                return;
            }
            summary.SetActive(false);
            if (Game.I != null) {
                Game.I.ShowGrowthAfterSummary();   // 오늘 마을이 이만큼 컸어요 (먼저 열어 둬서 시계가 한 프레임도 안 풀린다)
                Game.I.ReleasePause(summary);
            }
        }

        /// <summary>정산 창이 열려 있고 확인 키(Enter · Space · 패드 A)를 눌렀으면 닫는다. 닫았으면 true.</summary>
        public bool CloseSummaryOnConfirm(bool confirmPressed) {
            if (!confirmPressed || summary == null || !summary.activeSelf) {
                return false;
            }
            CloseSummary();
            return true;
        }

        private static bool ConfirmPressed() {
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) {
                return true;
            }
            foreach (var pad in Gamepad.all) {
                if (pad.buttonSouth.wasPressedThisFrame) {
                    return true;
                }
            }
            return false;
        }

        private static bool PausePressed() {
            var k = Keyboard.current;
            if (k != null && (k.escapeKey.wasPressedThisFrame)) {
                return true;
            }
            foreach (var pad in Gamepad.all) {
                if (pad.startButton.wasPressedThisFrame) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>일시정지 버튼(터치 UI)에서도 부른다.</summary>
        public void TogglePause() {
            var g = Game.I;
            if (g == null || !g.Running) {
                return;
            }
            if (sleep.activeSelf || summary.activeSelf) {
                CloseSleep();
                CloseSummary();
                return;
            }
            if (IsCoveringScreenOpen) {
                return;
            }
            if (pause.activeSelf) {
                ClosePause();
            } else if (!g.Dialogue.IsOpen && !codex.activeSelf && !settings.activeSelf && !IsBookOpen && !IsRecordOpen && !IsFriendsOpen && !IsHomeOpen) {
                OpenPause();
            }
        }

        private void Update() {
            if (summary != null && summary.activeSelf && CloseSummaryOnConfirm(ConfirmPressed())) {
                return;
            }
            UpdateRecordInput();
            if (!PausePressed()) {
                return;
            }
            // 사진 모드의 Esc · B 는 사진 모드가 처리한다
            if (photo != null && (photo.IsOpen || Time.frameCount - photo.ClosedFrame <= 1)) {
                return;
            }
            // 옷장이 열려 있거나 방금 Esc로 닫았으면 일시정지를 열지 않는다
            if (Game.I != null && Game.I.Wardrobe != null && (Game.I.Wardrobe.IsOpen || Time.frameCount - Game.I.Wardrobe.ClosedFrame <= 1)) {
                return;
            }
            if (Game.I != null && Game.I.LifeScreen != null && (Game.I.LifeScreen.IsOpen || Time.frameCount - Game.I.LifeScreen.ClosedFrame <= 1)) {
                return;
            }
            if (IsRecordOpen) {
                CloseRecord();
                return;
            }
            if (IsBookOpen) {
                CloseBook();
                return;
            }
            if (IsHomeOpen) {
                CloseHome();
                return;
            }
            if (IsFriendsOpen) {
                CloseFriends();
                return;
            }
            if (codex.activeSelf) {
                CloseCodex();
                return;
            }
            if (settings.activeSelf) {
                CloseSettings();
                return;
            }
            TogglePause();
        }
    }
}
