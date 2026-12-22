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
        }

        // 실행 때 코드가 하는 일: 단추 잇기, 코드로 그리는 그림 끼우기, 처음엔 숨길 것 숨기기
        private void Bind() {
            requestToggle.onClick.AddListener(() => {
                Sfx.Click();
                Game.I.ToggleRequestsCollapsed();
            });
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
        }

        private void BuildRequests(Transform t) {
            var box = UiKit.Box(t, "Requests", new Vector2(0f, 1f), new Vector2(6f, -140f), new Vector2(230f, 66f), UiKit.Panel);
            requestBox = box.gameObject;
            requestTitle = UiKit.Label(box.transform, "Title", new Vector2(0f, 1f), new Vector2(8f, -3f), new Vector2(170f, 14f), 11, TextAnchor.UpperLeft, UiKit.Gold, "오늘의 의뢰");
            requestToggle = UiKit.MakeButton(box.transform, "Toggle", new Vector2(1f, 1f), new Vector2(-4f, -3f), new Vector2(22f, 14f), "-", null);
            requestRows = new Text[DailyRequestService.SlotCount];
            string[] sample = { "나무 모으기  0/10  (+8)", "몬스터 정화  0/15  (+12)", "탄 스치기  0/20  (+12)" };
            for (int i = 0; i < requestRows.Length; i++) {
                requestRows[i] = UiKit.Label(box.transform, "Row" + (i + 1), new Vector2(0f, 1f), new Vector2(8f, -18f - i * 14f), new Vector2(214f, 14f), 11, TextAnchor.UpperLeft, UiKit.Paper, sample[i]);
            }
        }

        private void UpdateRequests(Game g) {
            var r = g.Requests;
            bool any = r.Slots.Count > 0;
            requestBox.SetActive(any);
            if (!any) {
                return;
            }
            int rowsShown = r.IsCollapsed ? 0 : r.Slots.Count;
            // 접으면 높이만 줄인다 — 너비 · 위치는 하이어라키에서 고친 그대로
            requestBox.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 20f + rowsShown * 14f);
            UiKit.SetButtonText(requestToggle, r.IsCollapsed ? "+" : "-");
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
                            (g.TouchControls.Enabled ? "공격 = 설치/강화, 건설 = 닫기" : "X = 설치/강화, Q = 다음, Z = 닫기");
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
            woodText.text = g.Wallet.Get("wood").ToString();
            stoneText.text = g.Wallet.Get("stone").ToString();
            goldText.text = g.Wallet.Get("gold").ToString();
            villageText.text = $"마을 Lv{g.Village.VillageLevel}";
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
            for (int i = 0; i < 2; i++) {
                UpdatePanel(panels[i], g.Players[i]);
            }
            UpdateRequests(g);
            UpdateBoss();
            UpdateToast();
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
