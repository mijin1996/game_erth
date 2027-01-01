using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 기록 창 — 펼친 책(RecordBook) 하나에 이야기 · 목표 · 수집 · 마법 · 재능 탭이 들어간다. 책이 어디를 펼쳤는지는 RecordBookState,
    /// 탭마다의 내용은 RecordPages 가 만들고 여기서는 게임 데이터를 넘겨 주고 누름을 이어 준다. 일시정지의 '기록' 카드 또는 키 B 로 연다.
    /// </summary>
    public sealed partial class Overlays {
        private RecordBook book;
        private readonly RecordBookState bookState = new RecordBookState();
        private RecordSeen recordSeen;
        private BookPage bookPage;
        private readonly int[] recordCounts = new int[RecordLayout.TabCount];   // 열 때 센 탭별 얻은 수 (N 배지용)
        private bool recordWired;
        private readonly object recordPauseKey = new object();   // 게임 중에 B 로 열었을 때의 멈춤 표

        public bool IsRecordOpen { get; private set; }

        /// <summary>책이 씬에 없으면 만든다 (있으면 그대로). 편집기 메뉴에서도 부른다.</summary>
        public void EnsureRecord(Transform canvasT) {
            if (book == null || book.Root == null) {
                book = RecordBook.Build(canvasT);
                recordWired = false;
            }
            WireRecord();
        }

        /// <summary>책의 단추 누름 소리 — 씬에서 불러온 버튼에도 붙도록 Bind 가 한 번 부른다.</summary>
        private void AddRecordClickSounds() {
            var buttons = new List<Button>(book.Tabs);
            buttons.AddRange(book.Chips);
            buttons.AddRange(book.Cells);
            buttons.AddRange(new[] { book.Prev, book.Next, book.Close, book.Haru, book.CornerPrev, book.CornerNext });
            foreach (var button in buttons) {
                button.onClick.AddListener(() => playClick());
            }
        }

        private void WireRecord() {
            if (recordWired) {
                return;
            }
            recordWired = true;
            for (int i = 0; i < book.Tabs.Length; i++) {
                var tab = (RecordTab)i;
                book.Tabs[i].onClick.AddListener(() => SelectRecordTab(tab));
            }
            for (int i = 0; i < book.Chips.Length; i++) {
                int chip = i;
                book.Chips[i].onClick.AddListener(() => {
                    if (!IsRecordOpen) {
                        return;
                    }
                    bookState.SelectChip(chip);
                    RefreshRecord(true);
                });
            }
            for (int i = 0; i < book.Cells.Length; i++) {
                int slot = i;
                book.Cells[i].onClick.AddListener(() => {
                    if (!IsRecordOpen) {
                        return;
                    }
                    bookState.Selected = bookState.Page * RecordBookLayout.PerPage(bookPage.Columns) + slot;
                    ApplyRecordSelection();
                });
            }
            book.Prev.onClick.AddListener(() => TurnRecordPage(false));
            book.CornerPrev.onClick.AddListener(() => TurnRecordPage(false));
            book.Next.onClick.AddListener(() => TurnRecordPage(true));
            book.CornerNext.onClick.AddListener(() => TurnRecordPage(true));
            book.Close.onClick.AddListener(CloseRecord);
            book.Haru.onClick.AddListener(() => {
                if (Game.I == null) {
                    return;
                }
                ToggleHaru();
                RefreshRecordHaru(Game.I);
            });
        }

        /// <summary>기록을 열 수 있는 때 — 게임이 돌아가는 중이고, 일시정지 · 대화 · 건설 · 가림 창이 없을 때.</summary>
        public static bool CanOpenRecordFrom(bool isRunning, bool isPaused, bool hasBlocker) {
            return isRunning && !isPaused && !hasBlocker;
        }

        /// <summary>화면의 기록 버튼 · 키 B: 게임을 멈추고 기록 창을 바로 연다. 열었으면 true.</summary>
        public bool TryOpenRecord() {
            var g = Game.I;
            if (g == null || IsRecordOpen) {
                return false;
            }
            bool hasBlocker = g.Dialogue.IsOpen || g.Build.IsOpen || IsBuildShopOpen || IsCoveringScreenOpen || (photo != null && photo.IsOpen);
            if (!CanOpenRecordFrom(g.Running, g.Paused, hasBlocker)) {
                return false;
            }
            g.RequestPause(recordPauseKey);
            BeginRecord();
            return true;
        }

        private void BeginRecord() {
            IsRecordOpen = true;
            recordSeen = recordSeen ?? new RecordSeen(new PlayerPrefsRecordSeenStore());
            var g = Game.I;
            for (int i = 0; i < recordCounts.Length; i++) {
                recordCounts[i] = PageFor(g, (RecordTab)i, 0).FoundCount;   // 기록을 여는 동안 게임은 멈춰 있어 개수가 안 변한다
            }
            ShowRecordTab(RecordLayout.FirstTab);
        }

        /// <summary>탭을 바꾼다 — 같은 책 안에서 내용만 바뀌고, 책장이 짧게 넘어간다.</summary>
        public void SelectRecordTab(RecordTab tab) {
            if (!IsRecordOpen) {
                return;
            }
            var kind = tab == bookState.Tab ? PageTurnKind.None : (int)tab > (int)bookState.Tab ? PageTurnKind.TabNext : PageTurnKind.TabPrev;
            ShowRecordTab(tab, kind);
        }

        private void ShowRecordTab(RecordTab tab, PageTurnKind kind = PageTurnKind.None) {
            bookState.SelectTab(tab);
            RefreshRecord(true, kind);
        }

        // 쪽을 넘긴다. 실제로 쪽이 바뀐 때만 책장이 넘어간다 (첫 쪽에서 이전 · 끝 쪽에서 다음은 아무 일 없음)
        private void TurnRecordPage(bool isNext) {
            if (!IsRecordOpen) {
                return;
            }
            int perPage = RecordBookLayout.PerPage(bookPage.Columns);
            int before = bookState.Page;
            if (isNext) {
                bookState.NextPage(bookPage.Tiles.Length, perPage);
            } else {
                bookState.PrevPage(perPage);
            }
            RefreshRecord(false, KindOfPageChange(before));
        }

        private PageTurnKind KindOfPageChange(int pageBefore) {
            return bookState.Page == pageBefore ? PageTurnKind.None : bookState.Page > pageBefore ? PageTurnKind.PageNext : PageTurnKind.PagePrev;
        }

        // 책을 다시 그린다. startAtDefault: 탭 · 분류를 막 바꿨을 때 그 쪽이 원하는 칸(지금 읽는 쪽 · 주력)부터
        private void RefreshRecord(bool startAtDefault, PageTurnKind kind = PageTurnKind.None) {
            var g = Game.I;
            bookPage = PageFor(g, bookState.Tab, bookState.Chip);
            if (startAtDefault) {
                bookState.Selected = bookPage.StartSelected;
                bookState.MoveSelection(0, bookPage.Tiles.Length, RecordBookLayout.PerPage(bookPage.Columns));
            }
            recordCounts[(int)bookState.Tab] = bookPage.FoundCount;
            var hasNew = new bool[RecordLayout.TabCount];
            for (int i = 0; i < hasNew.Length; i++) {
                hasNew[i] = i != (int)bookState.Tab && recordSeen.HasNew((RecordTab)i, recordCounts[i]);
            }
            recordSeen.MarkSeen(bookState.Tab, bookPage.FoundCount);   // 지금 보는 탭은 본 것
            book.Show(bookPage, bookState, hasNew, kind);
            RefreshRecordHaru(g);
        }

        private void RefreshRecordHaru(Game g) {
            book.ShowHaru(g.Mode == GameMode.Solo && g.Companion.Joined, "하루와 함께: " + (g.Companion.Resting ? "꺼짐" : "켜짐"));
        }

        // 목표 · 재능은 칸을 고르면 곧 그 갈래 · 주력이 된다. 나머지 탭은 오른쪽 쪽에 자세히 보일 뿐
        private void ApplyRecordSelection() {
            var g = Game.I;
            int index = bookState.Selected;
            if (bookState.Tab == RecordTab.Goal && g.IsBranchUnlocked && index < g.Data.Branches.Count) {
                g.SelectBranch(g.Data.Branches[index].Id);
            } else if (bookState.Tab == RecordTab.Talent) {
                g.SelectTalentFocus(index - 1);
            }
            RefreshRecord(false);
        }

        private BookPage PageFor(Game g, RecordTab tab, int chip) {
            switch (tab) {
                case RecordTab.Story:
                    return RecordPages.Story(StoryGroupsOf(g), chip, StoryFooter(g), g.Story.Stage >= StoryStage.Book ? ZoneService.Summary(g.Data.Zones.List, g.Zones) : "");
                case RecordTab.Goal:
                    return GoalPage(g);
                case RecordTab.Collection:
                    return RecordPages.Collection(g.Found, g.Keepsakes, g.Forge, chip);
                case RecordTab.Magic:
                    var learned = new HashSet<string>();
                    foreach (var e in g.LearnedMagic) {
                        learned.Add(e.Id);
                    }
                    return RecordPages.Magic(g.Data.Magic.Elements, learned, i => g.Data.Story.Pages[i].Title, g.Data.Magic.Combos,
                        id => g.Data.Magic.FindElement(id).Name, new HashSet<string>(g.FoundCombos), chip);
                default:
                    return RecordPages.Talent(g.Growth);
            }
        }

        private BookPage GoalPage(Game g) {
            var names = new List<string>();
            foreach (var w in g.Data.Weapons) {
                names.Add(w.Name);
            }
            return RecordPages.Goal(g.Data.Branches, g.Branch, g.Village.Count, g.IsBranchUnlocked,
                RecordStatus.Cave(g.IsCaveOpen, g.CaveLog, CaveService.RunLength), RecordStatus.Materials(g.Forge), RecordStatus.Forge(g.Forge, names));
        }

        private static List<StoryGroup> StoryGroupsOf(Game g) {
            var groups = new List<StoryGroup>();
            foreach (var (name, pages) in BookGroups(g)) {
                var list = new List<StoryPageInfo>();
                foreach (var p in pages) {
                    list.Add(new StoryPageInfo(p.title, p.objective, p.done));
                }
                groups.Add(new StoryGroup(name, list));
            }
            return groups;
        }

        private static string StoryFooter(Game g) {
            return $"세상의 색 {Mathf.RoundToInt((1f - g.Story.Gray) * 100f)}%  ·  매력 {g.Village.Charm}  ·  조합 {g.Combos}회";
        }

        /// <summary>기록 창을 닫고 게임으로 돌아간다.</summary>
        public void CloseRecord() {
            if (!IsRecordOpen) {
                return;
            }
            IsRecordOpen = false;
            book.Hide();
            Game.I.ReleasePause(recordPauseKey);
        }

        // 키 B 로 열고 닫기. 열려 있는 동안 ← → · 패드 LB / RB 로 탭, ↑ ↓ 로 칸, PageUp / PageDown 으로 쪽, Enter · 스페이스 · 패드 A 로 고르기
        private void UpdateRecordInput() {
            var k = Keyboard.current;
            if (k != null && k.bKey.wasPressedThisFrame) {
                if (IsRecordOpen) {
                    CloseRecord();
                } else {
                    TryOpenRecord();
                }
                return;
            }
            if (!IsRecordOpen) {
                return;
            }
            int step = 0, move = 0, turn = 0;
            bool isPick = false;
            if (k != null) {
                step += (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                move += (k.downArrowKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame ? 1 : 0);
                turn += (k.pageDownKey.wasPressedThisFrame ? 1 : 0) - (k.pageUpKey.wasPressedThisFrame ? 1 : 0);
                isPick |= k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            }
            foreach (var pad in Gamepad.all) {
                step += (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
                move += (pad.dpad.down.wasPressedThisFrame ? 1 : 0) - (pad.dpad.up.wasPressedThisFrame ? 1 : 0);
                isPick |= pad.buttonSouth.wasPressedThisFrame;
            }
            if (step != 0) {
                playClick();
                SelectRecordTab(RecordLayout.Step(bookState.Tab, step > 0 ? 1 : -1));
            } else if (move != 0) {
                int perPage = RecordBookLayout.PerPage(bookPage.Columns);
                int before = bookState.Page;
                bookState.MoveSelection(move * (bookPage.Columns <= 1 ? 1 : RecordBookLayout.Columns), bookPage.Tiles.Length, perPage);
                RefreshRecord(false, KindOfPageChange(before));
            } else if (turn != 0) {
                TurnRecordPage(turn > 0);
            } else if (isPick) {
                ApplyRecordSelection();
            }
        }
    }
}
