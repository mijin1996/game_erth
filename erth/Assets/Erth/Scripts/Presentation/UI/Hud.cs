using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.Player;
using Erth.Village;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>플레이 중 화면 정보: 목표, 체력, 자원, 시계, 무기, 건설 막대, 쓰러짐, 알림, 수호자 체력.</summary>
    public sealed class Hud : MonoBehaviour {
        private const float ToastSeconds = 2.6f;

        /// <summary>한 플레이어의 체력·무기·쓰러짐 표시.</summary>
        private sealed class PlayerPanel {
            public GameObject Root;
            public Text Name;
            public Image Hp;
            public Text Weapon;
            public Image WeaponIcon;
            public Image Mana;
            public Text Magic;
            public GameObject Down;
            public Image Bleed;
            public Image Revive;
            public Text DownText;
        }

        private Canvas canvas;
        private Text questTitle, questText, clock, buildInfo, toast, woodText, stoneText, goldText, villageText;
        private readonly PlayerPanel[] panels = new PlayerPanel[2];
        private GameObject buildBar, bossBar;
        private Image bossFill;
        private readonly List<Button> buildButtons = new List<Button>();
        private readonly Queue<string> toasts = new Queue<string>();
        private float toastTimer;

        private void Awake() {
            canvas = UiKit.MakeCanvas(transform, "HudCanvas", 10);
            var t = canvas.transform;
            var quest = UiKit.Box(t, "Quest", new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(230f, 40f), UiKit.Panel);
            questTitle = UiKit.Label(quest.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(214f, 16f), 11, TextAnchor.UpperLeft, UiKit.Gold);
            questText = UiKit.Label(quest.transform, "Text", new Vector2(0f, 1f), new Vector2(8f, -19f), new Vector2(214f, 18f), 12, TextAnchor.UpperLeft, UiKit.Paper);
            panels[0] = MakePanel(t, 0, new Vector2(6f, -52f));
            panels[1] = MakePanel(t, 1, new Vector2(6f, -96f));

            // 자원: 게임 속 줍는 그림(나무 · 돌 · 골드)을 아이콘으로
            var res = UiKit.Box(t, "Resources", new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(214f, 44f), UiKit.Panel);
            woodText = ResourceChip(res.transform, "wood", 8f);
            stoneText = ResourceChip(res.transform, "stone", 58f);
            goldText = ResourceChip(res.transform, "gold", 108f);
            villageText = UiKit.Label(res.transform, "Village", new Vector2(0f, 1f), new Vector2(160f, -5f), new Vector2(50f, 16f), 11, TextAnchor.UpperLeft, UiKit.Gold);
            var clockBtn = UiKit.MakeButton(res.transform, "Clock", new Vector2(0f, 1f), new Vector2(6f, -23f), new Vector2(202f, 17f), "", () => Game.I.DayNight.ToggleFast());
            UiKit.Ghost(clockBtn);
            clock = clockBtn.GetComponentInChildren<Text>();
            clock.fontSize = 11;

            var toastBox = UiKit.Area(t, "Toast", new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(420f, 22f));
            toast = UiKit.Label(toastBox, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 22f), 13, TextAnchor.MiddleCenter, UiKit.Gold);

            bossBar = UiKit.Area(t, "Boss", new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(240f, 18f)).gameObject;
            UiKit.Label(bossBar.transform, "Name", new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(240f, 12f), 10, TextAnchor.LowerCenter, UiKit.Paper, "숲의 수호자 — 재에 물든 마음");
            bossFill = UiKit.Bar(bossBar.transform, "Hp", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 8f), UiKit.Bad);
            bossBar.SetActive(false);

            BuildBuildBar(t);
            Show(false);
        }

        private static Text ResourceChip(Transform parent, string res, float x) {
            UiKit.Picture(parent, res + "Icon", new Vector2(0f, 1f), new Vector2(x, -5f), new Vector2(14f, 14f), WorldArt.Pickup(res));
            return UiKit.Label(parent, res, new Vector2(0f, 1f), new Vector2(x + 16f, -5f), new Vector2(34f, 16f), 12, TextAnchor.UpperLeft, UiKit.Paper);
        }

        private static PlayerPanel MakePanel(Transform parent, int index, Vector2 pos) {
            var p = new PlayerPanel();
            var box = UiKit.Box(parent, "Player" + (index + 1), new Vector2(0f, 1f), pos, new Vector2(150f, 40f), UiKit.Panel);
            p.Root = box.gameObject;
            p.Name = UiKit.Label(box.transform, "Name", new Vector2(0f, 1f), new Vector2(6f, -2f), new Vector2(80f, 13f), 10, TextAnchor.UpperLeft, index == 0 ? UiKit.Gold : Pal.Hex("#73eff7"));
            p.Weapon = UiKit.Label(box.transform, "Weapon", new Vector2(1f, 1f), new Vector2(-20f, -2f), new Vector2(50f, 13f), 10, TextAnchor.UpperRight, UiKit.Paper);
            p.WeaponIcon = UiKit.Picture(box.transform, "WeaponIcon", new Vector2(1f, 1f), new Vector2(-5f, -2f), new Vector2(13f, 13f), null);
            p.WeaponIcon.enabled = false; // 첫 갱신 전 흰 칸이 보이지 않게
            p.Hp = UiKit.Bar(box.transform, "Hp", new Vector2(0f, 1f), new Vector2(6f, -17f), new Vector2(138f, 7f), UiKit.Good);
            p.Mana = UiKit.Bar(box.transform, "Mana", new Vector2(0f, 0f), new Vector2(6f, 4f), new Vector2(80f, 6f), Pal.Hex("#6fb0ff"));
            p.Magic = UiKit.Label(box.transform, "Magic", new Vector2(1f, 0f), new Vector2(-6f, 1f), new Vector2(60f, 12f), 9, TextAnchor.LowerRight, Pal.Hex("#bfe8ff"));
            var down = UiKit.Area(parent, "Down" + (index + 1), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f - index * 44f), new Vector2(220f, 40f));
            p.Down = down.gameObject;
            p.DownText = UiKit.Label(down, "Text", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(220f, 16f), 12, TextAnchor.UpperCenter, UiKit.Paper);
            p.Bleed = UiKit.Bar(down, "Bleed", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(200f, 7f), UiKit.Bad);
            p.Revive = UiKit.Bar(down, "Revive", new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(200f, 7f), UiKit.Good);
            p.Down.SetActive(false);
            return p;
        }

        private void BuildBuildBar(Transform t) {
            var bar = UiKit.Box(t, "BuildBar", new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(628f, 62f), UiKit.Panel);
            buildBar = bar.gameObject;
            buildInfo = UiKit.Label(bar.transform, "Info", new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(612f, 16f), 12, TextAnchor.UpperCenter, UiKit.Gold);
            var defs = Game.I.Data.Buildings;
            float w = Mathf.Min(64f, 612f / defs.Count);
            for (int i = 0; i < defs.Count; i++) {
                int index = i;
                var pos = new Vector2(8f + i * w, 4f);
                var b = UiKit.MakeButton(bar.transform, defs[i].Id, new Vector2(0f, 0f), pos, new Vector2(w - 2f, 38f), "", () => Game.I.Build.Select(index));
                var label = b.GetComponentInChildren<Text>();
                label.fontSize = 9;
                label.alignment = TextAnchor.LowerCenter;
                UiKit.Picture(b.transform, "Icon", new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(w - 8f, 22f), WorldArt.Building(defs[i].Id, 1));
                buildButtons.Add(b);
            }
            buildBar.SetActive(false);
        }

        // ---------- 외부 호출 ----------
        public void Show(bool on) {
            canvas.gameObject.SetActive(on);
        }

        public void Toast(string text) {
            if (toasts.Count < 4 && !toasts.Contains(text) && toast.text != text) {
                toasts.Enqueue(text);
            }
        }

        public void ShowBuildBar(bool on) {
            buildBar.SetActive(on);
            if (on) {
                RefreshBuildBar();
            }
        }

        public void RefreshBuildBar() {
            var g = Game.I;
            for (int i = 0; i < buildButtons.Count; i++) {
                var def = g.Data.Buildings[i];
                int lv = g.Village.LevelOf(def.Id);
                string state = def.IsDeco ? $"x{g.Village.Count(def.Id)}" : lv > 0 ? $"Lv{lv}" : "";
                UiKit.SetButtonText(buildButtons[i], $"{def.Name} {state}");
                UiKit.Highlight(buildButtons[i], i == g.Build.Index);
            }
        }

        public void SetBuildInfo(string text) {
            buildInfo.text = text;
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
            woodText.text = g.Wallet.Get("wood").ToString();
            stoneText.text = g.Wallet.Get("stone").ToString();
            goldText.text = g.Wallet.Get("gold").ToString();
            villageText.text = $"마을 Lv{g.Village.VillageLevel}";
            var dn = g.DayNight;
            int h = Mathf.FloorToInt(dn.Hour);
            int m = Mathf.FloorToInt((dn.Hour - h) * 60f);
            clock.text = $"{h:00}:{m:00} {DayNightService.PhaseName(dn.Hour, g.Data.DayNight)}" + (dn.FastMode ? " ▶▶" : "  (눌러서 빨리)");
            for (int i = 0; i < 2; i++) {
                UpdatePanel(panels[i], g.Players[i]);
            }
            UpdateBoss();
            UpdateToast();
        }

        private void UpdatePanel(PlayerPanel p, PlayerController pc) {
            bool visible = pc != null && !pc.Hidden;
            p.Root.SetActive(visible);
            p.Down.SetActive(visible && pc.IsDown);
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
                p.DownText.text = $"{pc.DisplayName} 쓰러짐! 동료가 곁에 오면 부활 ({pc.Downed.BleedLeft:0.0}초)";
                p.Bleed.fillAmount = pc.Downed.BleedRatio;
                p.Revive.fillAmount = pc.Downed.ReviveRatio;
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
