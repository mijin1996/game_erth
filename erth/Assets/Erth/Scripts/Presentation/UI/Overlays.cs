using System;
using System.Collections.Generic;
using System.Text;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>플레이 씬의 전체 화면 메뉴: 일시정지 · 설정 · 조작/마법 도감 · 잠자기 · 하루 정산 · 1권 완성. (타이틀 · 캐릭터 만들기는 각자 씬)</summary>
    public sealed class Overlays : MonoBehaviour {
        [Header("화면 조각 (하이어라키에서 고치기 — 화면마다 체크를 켜서 보며 고쳐요)")]
        public Canvas canvas;
        public GameObject pause, settings, codex, clear, sleep, summary;
        [Header("글자 (실행 때 내용이 채워지는 칸)")]
        public Text bookText, clearText, codexText, musicText, sfxText, shakeText, fullText, sleepText, threatText, summaryTitle, summaryText;
        [Header("단추")]
        public Button resumeButton, codexButton, settingsButton, titleButton, haruButton;
        public Button musicDown, musicUp, sfxDown, sfxUp, shakeButton, fullButton, backButton, codexClose;
        public Button keepButton, clearTitleButton, notYetButton, sleepButton, tipButton, okButton;

        private Action tellTip;
        private GameObject returnTo;
        private bool bound;

        private void Awake() {
            Build();
        }

        public void Build() {
            if (canvas == null) {
                canvas = UiKit.MakeCanvas(transform, "OverlayCanvas", 100);
                CreateLayout(canvas.transform);
            }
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
            foreach (var screen in new[] { pause, settings, codex, clear, sleep, summary }) {
                screen.SetActive(false);
            }
        }

        private GameObject MakeScreen(Transform canvasT, string name, float dim) {
            return UiKit.Fill(canvasT, name, new Color(0.06f, 0.06f, 0.1f, dim)).gameObject;
        }

        private static Text Heading(Transform parent, string text, float y, int size = 26) {
            return UiKit.Label(parent, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(600f, size + 10f), size, TextAnchor.MiddleCenter, UiKit.Gold, text);
        }

        private static Button CenterButton(Transform parent, string name, float y, string text, Action click) {
            return UiKit.MakeButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(220f, 26f), text, click);
        }

        private void Open(GameObject screen) {
            screen.SetActive(true);
            UiKit.Select(screen.GetComponentInChildren<Button>());
        }

        // ---------- 일시정지 · 이야기책 ----------
        private void LayoutPause(Transform canvasT) {
            pause = MakeScreen(canvasT, "Pause", 0.75f);
            var t = pause.transform;
            Heading(t, "잠깐 쉬어요", -24f);
            var book = UiKit.Box(t, "Book", new Vector2(0.5f, 0.5f), new Vector2(-110f, 10f), new Vector2(300f, 200f), Pal.Hex("#5d275d"));
            bookText = UiKit.Label(book.transform, "Text", new Vector2(0f, 1f), new Vector2(10f, -8f), new Vector2(280f, 186f), 12, TextAnchor.UpperLeft, UiKit.Paper, "할머니의 이야기책 · 숲의 이야기\n\n☆ 이야기 페이지\n   목표가 여기 보여요");
            resumeButton = UiKit.MakeButton(t, "Resume", new Vector2(0.5f, 0.5f), new Vector2(150f, 74f), new Vector2(170f, 26f), "X", null);
            codexButton = UiKit.MakeButton(t, "Codex", new Vector2(0.5f, 0.5f), new Vector2(150f, 42f), new Vector2(170f, 26f), "조작·마법 도감", null);
            settingsButton = UiKit.MakeButton(t, "Settings", new Vector2(0.5f, 0.5f), new Vector2(150f, 10f), new Vector2(170f, 26f), "설정", null);
            titleButton = UiKit.MakeButton(t, "Title", new Vector2(0.5f, 0.5f), new Vector2(150f, -22f), new Vector2(170f, 26f), "저장하고 타이틀로", null);
            haruButton = UiKit.MakeButton(t, "Haru", new Vector2(0.5f, 0.5f), new Vector2(150f, -54f), new Vector2(170f, 26f), "하루와 함께: 켜짐", null);
        }

        private void OpenPause() {
            var g = Game.I;
            g.RequestPause(this);
            bookText.text = BookText(g);
            RefreshHaru(g);
            Open(pause);
        }

        private void ClosePause() {
            pause.SetActive(false);
            Game.I.ReleasePause(this);
        }

        // 혼자 할 때만. 만나기 전에는 눌리지 않는다
        private void RefreshHaru(Game g) {
            haruButton.gameObject.SetActive(g.Mode == GameMode.Solo);
            haruButton.interactable = g.Companion.Joined;
            UiKit.SetButtonText(haruButton, !g.Companion.Joined ? "하루: 아직 만나지 않음"
                : "하루와 함께: " + (g.Companion.Resting ? "꺼짐" : "켜짐"));
        }

        private void ToggleHaru() {
            var g = Game.I;
            g.SetCompanion(g.Companion.Toggle());
            g.Save();
            RefreshHaru(g);
        }

        private static string BookText(Game g) {
            var sb = new StringBuilder();
            sb.AppendLine("할머니의 이야기책 · 숲의 이야기\n");
            var pages = g.Data.Story.Pages;
            for (int i = 0; i < pages.Count; i++) {
                bool ok = g.Story.IsPageDone(i);
                sb.AppendLine($"{(ok ? "★" : "☆")} {pages[i].Title}");
                sb.AppendLine($"   {(ok ? "완성!" : pages[i].Objective)}");
            }
            sb.AppendLine($"\n세상의 색: {Mathf.RoundToInt((1f - g.Story.Gray) * 100f)}%  · 매력 {g.Village.Charm} · 조합 마법 {g.Combos}회");
            return sb.ToString();
        }

        // ---------- 설정 ----------
        private void LayoutSettings(Transform canvasT) {
            settings = MakeScreen(canvasT, "Settings", 0.92f);
            var t = settings.transform;
            Heading(t, "설정", -30f);
            musicText = Stepper(t, 50f, "Music", "음악 70%", out musicDown, out musicUp);
            sfxText = Stepper(t, 18f, "Sfx", "효과음 70%", out sfxDown, out sfxUp);
            shakeButton = UiKit.MakeButton(t, "Shake", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(260f, 26f), "화면 흔들림·번쩍임: 켜짐", null);
            fullButton = UiKit.MakeButton(t, "Full", new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(260f, 26f), "전체 화면: 켜짐", null);
            backButton = CenterButton(t, "Back", -92f, "X", null);
            shakeText = shakeButton.GetComponentInChildren<Text>();
            fullText = fullButton.GetComponentInChildren<Text>();
        }

        private static Text Stepper(Transform t, float y, string id, string sample, out Button down, out Button up) {
            down = UiKit.MakeButton(t, id + "Down", new Vector2(0.5f, 0.5f), new Vector2(-110f, y), new Vector2(36f, 26f), "◀", null);
            var text = UiKit.Label(t, id, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(160f, 26f), 14, TextAnchor.MiddleCenter, UiKit.Paper, sample);
            up = UiKit.MakeButton(t, id + "Up", new Vector2(0.5f, 0.5f), new Vector2(110f, y), new Vector2(36f, 26f), "▶", null);
            return text;
        }

        private void Change(Func<GameSettings, GameSettings> edit) {
            var g = Game.I;
            g.ApplySettings(edit(g.Settings));
            RefreshSettings();
        }

        private void RefreshSettings() {
            var s = Game.I.Settings;
            musicText.text = $"음악 {Mathf.RoundToInt(s.Music * 100f)}%";
            sfxText.text = $"효과음 {Mathf.RoundToInt(s.Sfx * 100f)}%";
            shakeText.text = "화면 흔들림·번쩍임: " + (s.ScreenShake ? "켜짐" : "꺼짐");
            fullText.text = Application.isMobilePlatform ? "전체 화면 (모바일은 항상)" : "전체 화면: " + (s.Fullscreen ? "켜짐" : "꺼짐");
        }

        private void OpenSettings(GameObject from) {
            returnTo = from;
            from.SetActive(false);
            RefreshSettings();
            Open(settings);
        }

        private void CloseSettings() {
            settings.SetActive(false);
            Open(returnTo != null ? returnTo : pause);
        }

        // ---------- 조작 · 마법 도감 ----------
        private void LayoutCodex(Transform canvasT) {
            codex = MakeScreen(canvasT, "Codex", 0.94f);
            var t = codex.transform;
            Heading(t, "조작 · 마법 도감", -18f, 20);
            codexText = UiKit.Label(t, "Text", new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 260f), 11, TextAnchor.UpperLeft, UiKit.Paper, "조작과 마법 설명이 여기 보여요");
            codexClose = CenterButton(t, "Close", -150f, "X", null);
        }

        private void OpenCodex(GameObject from) {
            returnTo = from;
            from.SetActive(false);
            codexText.text = CodexText(Game.I);
            Open(codex);
        }

        private void CloseCodex() {
            var g = Game.I;
            codex.SetActive(false);
            g.ReleasePause(codex);
            if (returnTo != null) {
                Open(returnTo);
            }
        }

        private static string CodexText(Game g) {
            var sb = new StringBuilder();
            sb.AppendLine("<b>조작</b>  키보드: WASD 이동 · X 공격(말 걸기·설치) · Space 점프 · C 구르기 · V 마법 · E 속성 · Q 무기 · Z 건설");
            sb.AppendLine("       마우스: 왼클릭 공격 · 오른클릭 마법 (커서 쪽으로 조준)   패드: X 공격 · A 점프 · B 구르기 · RT 마법 · LB 속성 · Y 무기");
            sb.AppendLine("       2P(같은 키보드): 방향키 · Enter 공격 · ' 마법 · ; 속성 · / 점프 · 오른쪽 Shift 구르기\n");
            var learned = g.LearnedMagic;
            sb.AppendLine($"<b>속성 마법 ({learned.Count}/{g.Data.Magic.Elements.Count})</b>");
            foreach (var e in g.Data.Magic.Elements) {
                bool known = Contains(learned, e.Id);
                sb.AppendLine(known ? $"  <color={e.Colors[2]}>●</color> {e.Spell} ({e.Name}) — {e.Desc} · 마나 {e.ManaCost}" : "  ● ??? — 이야기를 진행하면 배워요");
            }
            sb.AppendLine($"\n<b>조합 마법 ({g.FoundCombos.Count}/{g.Data.Magic.Combos.Count})</b>  괴물 머리 위 속성 구슬에 다른 속성을 맞히면 터져요. 둘이 다른 속성을 쓰면 더 쉬워요.");
            foreach (var c in g.Data.Magic.Combos) {
                string a = Contains(learned, c.A) ? g.Data.Magic.FindElement(c.A).Name : "???";
                string b = Contains(learned, c.B) ? g.Data.Magic.FindElement(c.B).Name : "???";
                sb.AppendLine(Found(g, c.Id) ? $"  ★ {c.Name} = {a} + {b}" : $"  ☆ ??? = {a} + {b}");
            }
            return sb.ToString();
        }

        private static bool Contains(IReadOnlyList<ElementSpec> list, string id) {
            foreach (var e in list) {
                if (e.Id == id) {
                    return true;
                }
            }
            return false;
        }

        private static bool Found(Game g, string comboId) {
            foreach (var id in g.FoundCombos) {
                if (id == comboId) {
                    return true;
                }
            }
            return false;
        }

        private void LayoutClear(Transform canvasT) {
            clear = MakeScreen(canvasT, "Clear", 0.85f);
            var t = clear.transform;
            Heading(t, "「숲의 이야기」 완성!", -60f);
            clearText = UiKit.Label(t, "Stats", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(500f, 80f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "플레이 기록이 여기 보여요");
            keepButton = CenterButton(t, "Keep", -40f, "계속 섬 꾸미기", null);
            clearTitleButton = CenterButton(t, "Title", -72f, "타이틀로", null);
        }

        public void ShowChapterClear() {
            var g = Game.I;
            HideAll();
            int min = Mathf.FloorToInt(g.PlayTime / 60f);
            clearText.text = $"플레이 {min}분 · 정화한 몬스터 {g.Kills} · 스치기 {g.Grazes} · 조합 마법 {g.Combos}회\n마을 Lv {g.Village.VillageLevel} · 매력 {g.Village.Charm} · 발견한 조합 {g.FoundCombos.Count}/{g.Data.Magic.Combos.Count}\n\n다음 권: 「바다의 이야기」 — 준비 중";
            g.Sfx.Play("win");
            Open(clear);
        }

        public void HideAll() {
            settings.SetActive(false);
            clear.SetActive(false);
            CloseSleep();
            CloseSummary();
            if (codex.activeSelf) {
                codex.SetActive(false);
                Game.I.ReleasePause(codex);
            }
            if (pause.activeSelf) {
                ClosePause();
            }
        }

        // ---------- 잠자기 · 하루 정산 ----------
        private void LayoutSleep(Transform canvasT) {
            sleep = MakeScreen(canvasT, "Sleep", 0.75f);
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
            sleepText.text = invading ? "지금은 잘 수 없어 — 침공이 왔어요!"
                : canSleep ? "자면 저장하고 다음 날 아침이 돼요." : "둘 다 모닥불 앞에 있어야 잘 수 있어요.";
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

        private void LayoutSummary(Transform canvasT) {
            summary = MakeScreen(canvasT, "DaySummary", 0.88f);
            var t = summary.transform;
            summaryTitle = Heading(t, "1일째 하루가 끝났어요", -60f);
            summaryText = UiKit.Label(t, "Stats", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(500f, 100f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "물리친 괴물 0\n번 골드 0\n짓거나 강화한 건물 0");
            okButton = CenterButton(t, "Ok", -60f, "아침 시작", null);
        }

        // 단추를 코드와 잇는다 (글자 · 위치 · 크기는 씬에 있는 그대로)
        private void Bind() {
            resumeButton.onClick.AddListener(ClosePause);
            codexButton.onClick.AddListener(() => OpenCodex(pause));
            settingsButton.onClick.AddListener(() => OpenSettings(pause));
            UiKit.ConfirmTwice(titleButton, titleButton.GetComponentInChildren<Text>().text, () => Game.I.ReturnToTitle());
            haruButton.onClick.AddListener(ToggleHaru);
            musicDown.onClick.AddListener(() => Change(s => s.With(music: Mathf.Clamp01(s.Music - 0.1f))));
            musicUp.onClick.AddListener(() => Change(s => s.With(music: Mathf.Clamp01(s.Music + 0.1f))));
            sfxDown.onClick.AddListener(() => Change(s => s.With(sfx: Mathf.Clamp01(s.Sfx - 0.1f))));
            sfxUp.onClick.AddListener(() => Change(s => s.With(sfx: Mathf.Clamp01(s.Sfx + 0.1f))));
            shakeButton.onClick.AddListener(() => Change(s => s.With(screenShake: !s.ScreenShake)));
            fullButton.onClick.AddListener(() => Change(s => s.With(fullscreen: !s.Fullscreen)));
            backButton.onClick.AddListener(CloseSettings);
            codexClose.onClick.AddListener(CloseCodex);
            keepButton.onClick.AddListener(HideAll);
            clearTitleButton.onClick.AddListener(() => Game.I.ReturnToTitle());
            notYetButton.onClick.AddListener(CloseSleep);
            sleepButton.onClick.AddListener(() => {
                CloseSleep();
                Game.I.DayNight.Sleep();
            });
            tipButton.onClick.AddListener(() => {
                CloseSleep();
                tellTip?.Invoke();
            });
            okButton.onClick.AddListener(CloseSummary);
        }

        public void ShowDaySummary(int day, DayTally today, string objective, string night) {
            summaryTitle.text = $"{day}일째 하루가 끝났어요";
            summaryText.text = (night.Length > 0 ? night + "\n\n" : "") + $"물리친 괴물 {today.Kills}\n번 골드 {today.Gold}\n짓거나 강화한 건물 {today.Built}\n\n내일 할 일: {objective}";
            Game.I.RequestPause(summary);
            Open(summary);
        }

        private void CloseSummary() {
            if (!summary.activeSelf) {
                return;
            }
            summary.SetActive(false);
            Game.I.ReleasePause(summary);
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
            if (pause.activeSelf) {
                ClosePause();
            } else if (!g.Dialogue.IsOpen && !codex.activeSelf && !settings.activeSelf) {
                OpenPause();
            }
        }

        private void Update() {
            if (!PausePressed()) {
                return;
            }
            // 옷장이 열려 있거나 방금 Esc로 닫았으면 일시정지를 열지 않는다
            if (Game.I != null && Game.I.Wardrobe != null && (Game.I.Wardrobe.IsOpen || Time.frameCount - Game.I.Wardrobe.ClosedFrame <= 1)) {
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
