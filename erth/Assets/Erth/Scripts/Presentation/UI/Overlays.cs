using System;
using System.Collections.Generic;
using System.Text;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>플레이 씬의 전체 화면 메뉴: 일시정지 · 설정 · 조작/마법 도감 · 게임오버 · 1권 완성. (타이틀 · 캐릭터 만들기는 각자 씬)</summary>
    public sealed class Overlays : MonoBehaviour {
        private Canvas canvas;
        private GameObject pause, settings, codex, gameOver, clear;
        private Text bookText, clearText, codexText, musicText, sfxText, shakeText, fullText;
        private GameObject returnTo;

        private void Awake() {
            canvas = UiKit.MakeCanvas(transform, "OverlayCanvas", 100);
            BuildPause();
            BuildSettings();
            BuildCodex();
            BuildGameOver();
            BuildClear();
            HideAll();
        }

        private GameObject MakeScreen(string name, float dim) {
            return UiKit.Fill(canvas.transform, name, new Color(0.06f, 0.06f, 0.1f, dim)).gameObject;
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
        private void BuildPause() {
            pause = MakeScreen("Pause", 0.75f);
            var t = pause.transform;
            Heading(t, "잠깐 쉬어요", -24f);
            var book = UiKit.Box(t, "Book", new Vector2(0.5f, 0.5f), new Vector2(-110f, 10f), new Vector2(300f, 200f), Pal.Hex("#5d275d"));
            bookText = UiKit.Label(book.transform, "Text", new Vector2(0f, 1f), new Vector2(10f, -8f), new Vector2(280f, 186f), 12, TextAnchor.UpperLeft, UiKit.Paper);
            UiKit.MakeButton(t, "Resume", new Vector2(0.5f, 0.5f), new Vector2(150f, 74f), new Vector2(170f, 26f), "계속하기", ClosePause);
            UiKit.MakeButton(t, "Codex", new Vector2(0.5f, 0.5f), new Vector2(150f, 42f), new Vector2(170f, 26f), "조작·마법 도감", () => OpenCodex(pause));
            UiKit.MakeButton(t, "Settings", new Vector2(0.5f, 0.5f), new Vector2(150f, 10f), new Vector2(170f, 26f), "설정", () => OpenSettings(pause));
            UiKit.MakeButton(t, "Fast", new Vector2(0.5f, 0.5f), new Vector2(150f, -22f), new Vector2(170f, 26f), "시간 빨리 / 현실 시계", () => Game.I.DayNight.ToggleFast());
            var toTitle = UiKit.MakeButton(t, "Title", new Vector2(0.5f, 0.5f), new Vector2(150f, -54f), new Vector2(170f, 26f), "저장하고 타이틀로", null);
            UiKit.ConfirmTwice(toTitle, "저장하고 타이틀로", () => Game.I.ReturnToTitle());
        }

        private void OpenPause() {
            var g = Game.I;
            g.RequestPause(this);
            bookText.text = BookText(g);
            Open(pause);
        }

        private void ClosePause() {
            pause.SetActive(false);
            Game.I.ReleasePause(this);
        }

        private static string BookText(Game g) {
            var sb = new StringBuilder();
            sb.AppendLine("할머니의 이야기책 1권 · 숲의 이야기\n");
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
        private void BuildSettings() {
            settings = MakeScreen("Settings", 0.92f);
            var t = settings.transform;
            Heading(t, "설정", -30f);
            musicText = Stepper(t, 50f, "Music", d => Change(s => s.With(music: Mathf.Clamp01(s.Music + d))));
            sfxText = Stepper(t, 18f, "Sfx", d => Change(s => s.With(sfx: Mathf.Clamp01(s.Sfx + d))));
            shakeText = UiKit.MakeButton(t, "Shake", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(260f, 26f), "", () => Change(s => s.With(screenShake: !s.ScreenShake))).GetComponentInChildren<Text>();
            fullText = UiKit.MakeButton(t, "Full", new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(260f, 26f), "", () => Change(s => s.With(fullscreen: !s.Fullscreen))).GetComponentInChildren<Text>();
            CenterButton(t, "Back", -92f, "돌아가기", CloseSettings);
        }

        private Text Stepper(Transform t, float y, string id, Action<float> change) {
            UiKit.MakeButton(t, id + "Down", new Vector2(0.5f, 0.5f), new Vector2(-110f, y), new Vector2(36f, 26f), "◀", () => change(-0.1f));
            var text = UiKit.Label(t, id, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(160f, 26f), 14, TextAnchor.MiddleCenter, UiKit.Paper);
            UiKit.MakeButton(t, id + "Up", new Vector2(0.5f, 0.5f), new Vector2(110f, y), new Vector2(36f, 26f), "▶", () => change(0.1f));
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
        private void BuildCodex() {
            codex = MakeScreen("Codex", 0.94f);
            var t = codex.transform;
            Heading(t, "조작 · 마법 도감", -18f, 20);
            codexText = UiKit.Label(t, "Text", new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 260f), 11, TextAnchor.UpperLeft, UiKit.Paper);
            CenterButton(t, "Close", -150f, "알겠어요", CloseCodex);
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
            sb.AppendLine("<b>조작</b>  키보드: WASD·방향키 이동 · X 공격(말 걸기·설치) · Z 점프 · C 구르기 · V 마법 · E 속성 · Q 무기 · B 건설");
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

        // ---------- 게임오버 · 완성 ----------
        private void BuildGameOver() {
            gameOver = MakeScreen("GameOver", 0.8f);
            var t = gameOver.transform;
            Heading(t, "둘 다 쓰러졌어요…", -70f);
            UiKit.Label(t, "Sub", new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(600f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Paper, "할머니의 결계가 너희를 마을로 데려다줄 거야. (골드 절반 유지)");
            CenterButton(t, "Retry", -10f, "마을에서 다시 일어나기", () => {
                HideAll();
                Game.I.RetryFromVillage();
            });
            var toTitle = CenterButton(t, "Title", -42f, "타이틀로", null);
            UiKit.ConfirmTwice(toTitle, "타이틀로", () => Game.I.ReturnToTitle());
        }

        public void ShowGameOver() {
            HideAll();
            Open(gameOver);
        }

        private void BuildClear() {
            clear = MakeScreen("Clear", 0.85f);
            var t = clear.transform;
            Heading(t, "1권 「숲의 이야기」 완성!", -60f);
            clearText = UiKit.Label(t, "Stats", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(500f, 80f), 13, TextAnchor.MiddleCenter, UiKit.Paper);
            CenterButton(t, "Keep", -40f, "계속 섬 꾸미기", HideAll);
            CenterButton(t, "Title", -72f, "타이틀로", () => Game.I.ReturnToTitle());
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
            gameOver.SetActive(false);
            clear.SetActive(false);
            if (codex.activeSelf) {
                codex.SetActive(false);
                Game.I.ReleasePause(codex);
            }
            if (pause.activeSelf) {
                ClosePause();
            }
        }

        private static bool PausePressed() {
            var k = Keyboard.current;
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) {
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
            if (g == null || !g.Running || g.Over) {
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
