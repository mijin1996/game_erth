using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 기록 창 — 이야기 · 마법 · 수집 · 재능 탭. 내용은 기존 창(이야기책 · 마법 도감 · 수집 도감)을 그대로 쓰고,
    /// 재능만 새 목록 창이다. 아래의 탭 줄이 다른 창 위에 떠서 탭 이동을 맡는다. 일시정지의 '기록' 카드 또는 키 B 로 연다.
    /// </summary>
    public sealed partial class Overlays {
        private RecordTabs recordTabs;
        private TalentScreen talentScreen;
        private RecordTab recordTab;
        private bool recordSwitching, recordWired;
        private readonly object recordPauseKey = new object();   // 게임 중에 B 로 열었을 때의 멈춤 표

        private GoalScreen goalScreen;
        private Button recordHaru;

        public bool IsRecordOpen { get; private set; }

        /// <summary>탭 줄과 재능 창이 씬에 없으면 만든다 (있으면 그대로). 편집기 메뉴에서도 부른다.</summary>
        public void EnsureRecord(Transform canvasT) {
            if (recordTabs == null || recordTabs.Strip == null) {
                recordTabs = RecordTabs.Build(canvasT, (parent, name, pos, size, text) => MenuButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null));
                recordWired = false;
            }
            if (talentScreen == null || talentScreen.Root == null) {
                talentScreen = TalentScreen.Build(canvasT, (parent, name, pos, size, text) => MenuButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null));
                recordWired = false;
            }
            EnsureRecordExtras();
            WireRecord();
        }

        // 일시정지에서 옮겨 온 하루와 함께: 탭 줄 오른쪽의 작은 단추 (동료 기능이라 목표 탭에 넣지 않고, 탭을 늘리지도 않는다)
        private void EnsureRecordExtras() {
            if (recordHaru != null) {
                return;
            }
            var strip = recordTabs.Strip;
            var found = strip.Find("Haru");
            recordHaru = found != null ? found.GetComponent<Button>() : ExtraButton(strip, "Haru", RecordLayout.ExtraCenterX);
            recordHaru.gameObject.SetActive(false);
            recordWired = false;
        }

        private Button ExtraButton(RectTransform strip, string name, float x) {
            var button = MenuButton(strip, name, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(RecordLayout.ExtraWidth, RecordLayout.ExtraHeight), "", null);
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 10;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        private void RefreshRecordExtras(Game g) {
            bool hasHaru = g.Mode == GameMode.Solo && g.Companion.Joined;
            recordHaru.gameObject.SetActive(hasHaru);
            UiKit.SetButtonText(recordHaru, "하루와 함께: " + (g.Companion.Resting ? "꺼짐" : "켜짐"));
        }

        /// <summary>탭 · 재능 칸의 누름 소리 — 씬에서 불러온 버튼에도 붙도록 Bind 가 한 번 부른다.</summary>
        private void AddRecordClickSounds() {
            foreach (var button in recordTabs.Tabs) {
                button.onClick.AddListener(() => playClick());
            }
            foreach (var button in talentScreen.Cells) {
                button.onClick.AddListener(() => playClick());
            }
            recordHaru.onClick.AddListener(() => playClick());
        }

        private void WireRecord() {
            if (recordWired) {
                return;
            }
            recordWired = true;
            recordHaru.onClick.AddListener(() => {
                if (Game.I == null) {
                    return;
                }
                ToggleHaru();
                RefreshRecordExtras(Game.I);
            });
            for (int i = 0; i < recordTabs.Tabs.Length; i++) {
                var tab = (RecordTab)i;
                recordTabs.Tabs[i].onClick.AddListener(() => SelectRecordTab(tab));
            }
            for (int i = 0; i < talentScreen.Cells.Length; i++) {
                int cell = i;
                talentScreen.Cells[i].onClick.AddListener(() => {
                    var g = Game.I;
                    if (g == null) {
                        return;
                    }
                    g.SelectTalentFocus(cell - 1);
                    talentScreen.Show(g.Growth);
                    UiKit.Select(talentScreen.Cells[cell]);
                });
            }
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
            bool hasBlocker = g.Dialogue.IsOpen || g.Build.IsOpen || IsCoveringScreenOpen || (photo != null && photo.IsOpen);
            if (!CanOpenRecordFrom(g.Running, g.Paused, hasBlocker)) {
                return false;
            }
            g.RequestPause(recordPauseKey);
            BeginRecord();
            return true;
        }

        private void BeginRecord() {
            IsRecordOpen = true;
            bookGroup = 0;
            ShowRecordTab(RecordLayout.FirstTab);
        }

        /// <summary>탭을 바꾼다 — 지금 탭의 창을 조용히 닫고 새 탭의 창을 연다.</summary>
        public void SelectRecordTab(RecordTab tab) {
            if (!IsRecordOpen) {
                return;
            }
            ShowRecordTab(tab);
        }

        private void ShowRecordTab(RecordTab tab) {
            var g = Game.I;
            HideRecordContent(g);
            recordTab = tab;
            switch (tab) {
                case RecordTab.Story:
                    ShowBook(g);
                    storyBook.Open();
                    UiKit.Select(storyBook.CloseButton);
                    break;
                case RecordTab.Goal:
                    ShowGoal(g);
                    UiKit.Select(goalScreen.Rows[goalScreen.FirstRow(g.Branch)]);
                    break;
                case RecordTab.Magic:
                    codexText.gameObject.SetActive(false);
                    BuildCodexCards(g);
                    Open(codex);
                    UiKit.Select(codexClose);
                    break;
                case RecordTab.Collection:
                    g.LifeScreen.OpenBook(OnRecordLifeClosed);
                    break;
                default:
                    talentScreen.Show(g.Growth);
                    UiKit.Select(talentScreen.Cells[TalentScreen.FocusCell(g.Growth)]);
                    break;
            }
            recordTabs.Show(tab);
            RefreshRecordExtras(g);
        }

        // 목표 창은 게임 데이터(갈래)가 있어야 만들 수 있어 처음 열 때 만든다 (씬에 있으면 그것을 쓴다)
        private void EnsureGoal(Game g) {
            if (goalScreen != null && goalScreen.Root != null) {
                return;
            }
            goalScreen = GoalScreen.Build(canvas.transform, g.Data.Branches, (parent, name, pos, size, text) => MenuButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null));
            for (int i = 0; i < goalScreen.Rows.Length; i++) {
                int row = i;
                goalScreen.Rows[i].onClick.AddListener(() => playClick());
                goalScreen.Rows[i].onClick.AddListener(() => {
                    var game = Game.I;
                    if (game == null) {
                        return;
                    }
                    game.SelectBranch(goalScreen.IdAt(row));
                    ShowGoal(game);
                    UiKit.Select(goalScreen.Rows[row]);
                });
            }
        }

        private void ShowGoal(Game g) {
            EnsureGoal(g);
            var names = new List<string>();
            foreach (var w in g.Data.Weapons) {
                names.Add(w.Name);
            }
            goalScreen.Show(g.Data.Branches, g.Branch, g.Village.Count, g.IsBranchUnlocked);
            goalScreen.ShowStatus(RecordStatus.Cave(g.IsCaveOpen, g.CaveLog, CaveService.RunLength),
                RecordStatus.Materials(g.Forge), RecordStatus.Forge(g.Forge, names));
        }

        private void HideRecordContent(Game g) {
            storyBook.Close();
            codex.SetActive(false);
            talentScreen.Hide();
            goalScreen?.Hide();
            if (g.LifeScreen != null && g.LifeScreen.IsOpen) {
                recordSwitching = true;   // 탭을 옮기려고 닫는 것은 기록 창을 닫는 일이 아니다
                g.LifeScreen.Close();
                recordSwitching = false;
            }
        }

        private void OnRecordLifeClosed() {
            if (!recordSwitching && IsRecordOpen) {
                CloseRecord();
            }
        }

        /// <summary>기록 창을 닫고 게임으로 돌아간다.</summary>
        public void CloseRecord() {
            if (!IsRecordOpen) {
                return;
            }
            var g = Game.I;
            IsRecordOpen = false;
            HideRecordContent(g);
            recordTabs.Hide();
            g.ReleasePause(recordPauseKey);
        }

        // 키 B 로 열고 닫기, 열려 있는 동안 ← → · 패드 LB / RB 로 탭 옮기기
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
            int step = 0;
            if (k != null) {
                step += (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            }
            foreach (var pad in Gamepad.all) {
                step += (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
            }
            if (step != 0) {
                playClick();
                SelectRecordTab(RecordLayout.Step(recordTab, step > 0 ? 1 : -1));
            }
        }
    }
}
