using Erth.Input;
using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.World;
using UnityEngine;

namespace Erth.Story {
    /// <summary>스토리 진행(StoryService)을 화면·대화·NPC와 잇는다. 대사는 모두 공유 JSON에서 온다.</summary>
    public sealed class StoryDirector : MonoBehaviour, IStoryWorld {
        private StoryService story;
        private Npc grandma, momo, haru, bori;
        private bool meeting;
        private float boriBread = -999f;

        public bool IsNight => Game.I.DayNight.IsNight;

        public bool AnyPlayerInForest {
            get {
                foreach (var p in Game.I.ActivePlayers()) {
                    if (Game.I.Map.InForest(p.Position)) {
                        return true;
                    }
                }
                return false;
            }
        }

        public int CountBuilt(string id) {
            return Game.I.Village.Count(id);
        }

        public void Bind(StoryService progress) {
            if (story != null) {
                story.StageChanged -= OnStageChanged;
                story.PageCompleted -= OnPageCompleted;
                story.BookCompleted -= OnBookCompleted;
                story.BoriMovedIn -= OnBoriMovedIn;
            }
            story = progress;
            story.StageChanged += OnStageChanged;
            story.PageCompleted += OnPageCompleted;
            story.BookCompleted += OnBookCompleted;
            story.BoriMovedIn += OnBoriMovedIn;
            meeting = false;
            boriBread = -999f;
            BuildNpcs();
        }

        private void BuildNpcs() {
            var g = Game.I;
            foreach (Transform c in transform) {
                Destroy(c.gameObject);
            }
            var w = g.Data.World;
            // 할머니 · 보리 자리는 플레이 씬 MapPreview 의 표식(옮기면 그대로), 없으면 기본 자리
            var grandmaSpot = MapMarker.PositionOr(MapMarkerKind.Grandma, g.Map.Fire + new Vector2(-28f, -2f) * Map.Px);
            grandma = Npc.Create(transform, "grandma", new[] { WorldArt.Grandma(0), WorldArt.Grandma(1) }, grandmaSpot, GrandmaMarkerHeight);
            // 모모는 모닥불 그 자체 — 몸 스프라이트 없이 대화 지점만 둔다.
            momo = Npc.Create(transform, "momo", new Sprite[] { null }, g.Map.Fire + Vector2.down * 0.3f, 0.9f);
            var haruFrames = HeroArt.Build(Look.Haru, g.Data.Look);
            haru = Npc.Create(transform, "haru", haruFrames.Idle, g.Map.Tile(w.Ruin.X, w.Ruin.Y) + Vector2.down * 0.3f, HaruMarkerHeight);
            haru.SetFps(2.2f);
            haru.transform.localScale = new Vector3(-1f, 1f, 1f);
            bori = Npc.Create(transform, "bori", new[] { WorldArt.Bori(0, false), WorldArt.Bori(1, false) }, BoriSpot(), 1.6f);
        }

        private Vector2 BoriSpot() {
            var g = Game.I;
            var house = g.Village.Find("house");
            if (story.BoriHome && house != null) {
                return g.Map.Tile(house.X + 2.4f, house.Y + 2f);
            }
            return MapMarker.PositionOr(MapMarkerKind.Bori, g.Map.Tile(g.Data.World.Cave.X, g.Data.World.Cave.Y) + Vector2.down * 0.6f);
        }

        // ---------- 대화 ----------
        private IReadOnlyList<DialogueLine> Lines(string id) {
            var d = Game.I.Data.Story.FindDialogue(id);
            return d == null ? new DialogueLine[0] : d.Lines;
        }

        private void Say(string id, Action done = null) {
            Game.I.Dialogue.Show(Lines(id), done);
        }

        private void SayLines(IReadOnlyList<DialogueLine> lines, Action done = null) {
            Game.I.Dialogue.Show(lines, done);
        }

        private static DialogueLine L(string speaker, string text) {
            return new DialogueLine(speaker, text);
        }

        /// <summary>안내 화살표가 가리킬 할머니 자리.</summary>
        private const float GrandmaMarkerHeight = 1.3f, HaruMarkerHeight = 1.6f;

        /// <summary>안내 화살표가 가리킬 자리: 머리 위 말풍선보다 위.</summary>
        public Vector2 GrandmaMarkTop => (Vector2)grandma.transform.position + Vector2.up * Npc.BubbleTop(GrandmaMarkerHeight);

        /// <summary>폐허에서 기다리는 하루 머리 위 말풍선보다 위.</summary>
        public Vector2 HaruMarkTop => (Vector2)haru.transform.position + Vector2.up * Npc.BubbleTop(HaruMarkerHeight);

        public void PlayIntro() {
            if (story.Stage == StoryStage.Intro) {
                Say("intro", () => {
                    story.FinishIntro();
                    Game.I.Save();
                    Game.I.FirstMinutes.BeginMoveHint();
                });
            }
        }

        private const float ClickRadius = 1.2f;

        public bool TryTalk(PlayerController p, Vector2? click = null) {
            Npc best = null;
            float bd = Npc.TalkRadius;
            foreach (var n in Active()) {
                float d = Vector2.Distance(n.transform.position, p.Position);
                if (d < bd) {
                    bd = d;
                    best = n;
                }
            }
            // 클릭이면 그 주민(발 위 반 칸이 몸 가운데)을 눌러야 한다
            if (best == null || !PointerTarget.Hits(click, (Vector2)best.transform.position + new Vector2(0f, 0.5f), ClickRadius)) {
                return false;
            }
            Talk(best.Id);
            return true;
        }

        /// <summary>말 걸 거리 안의 가장 가까운 주민 (없으면 null).</summary>
        public string NpcNear(Vector2 pos, out Vector2 at) {
            at = Vector2.zero;
            string best = null;
            float bd = Npc.TalkRadius;
            foreach (var n in Active()) {
                float d = Vector2.Distance(n.transform.position, pos);
                if (d < bd) {
                    bd = d;
                    best = n.Id;
                    at = n.transform.position;
                }
            }
            return best;
        }

        // 소식은 파랑, 생일은 분홍 표시 (전용 그림이 생기기 전까지 색으로 구분)
        private static void MarkNeighbor(Game g, Npc npc) {
            bool birthday = g.IsBirthday(npc.Id);
            bool news = g.HasNews(npc.Id) || g.HasReward(npc.Id);
            npc.Wants |= birthday || news;
            npc.HasNotice = news;
            npc.MarkerColor = birthday ? Pal.Hex("#ff8fb1") : news ? Pal.Hex("#7fd4ff") : Color.white;
        }

        private IEnumerable<Npc> Active() {
            yield return grandma;
            yield return momo;
            if (haru.gameObject.activeSelf) {
                yield return haru;
            }
            if (bori.gameObject.activeSelf) {
                yield return bori;
            }
        }

        private void Talk(string id) {
            var g = Game.I;
            if (g.TryDeliver(id) || g.TryNeighborNews(id)) {
                return;
            }
            switch (id) {
                case "momo":
                    // 잠은 집에서. 집이 아직 없을 때만 모닥불에서 잔다
                    if (g.HasHouse) {
                        TellTip();
                    } else {
                        g.Overlays.ShowSleep(CanSleep(g), TellTip);
                    }
                    break;
                case "grandma":
                    TalkGrandma(g);
                    break;
                case "haru":
                    MeetHaru();
                    break;
                case "bori":
                    TalkBori(g);
                    break;
            }
        }

        private void TellTip() {
            var tips = Game.I.Data.Story.MomoTips;
            SayLines(new[] { L("모모", tips.Count == 0 ? "…" : tips[UnityEngine.Random.Range(0, tips.Count)]) });
        }

        // 2인이면 둘 다 모닥불 앞에 있어야 잔다 (혼자면 AI 하루는 따라온다)
        private bool CanSleep(Game g) {
            if (g.Mode == GameMode.Solo) {
                return true;
            }
            foreach (var p in g.Players) {
                if (Vector2.Distance(momo.transform.position, p.Position) >= Npc.TalkRadius * 2f) {
                    return false;
                }
            }
            return true;
        }

        private void TalkGrandma(Game g) {
            if (story.Stage == StoryStage.TalkToGrandma) {
                Say("seed", () => {
                    story.TalkToGrandma(g.Wallet);
                    g.Save();
                });
                return;
            }
            if (story.Stage <= StoryStage.PlantFlower) {
                SayLines(new[] { L("할머니", "꽃밭은 마을 땅에서 건설(Z) → 꽃밭으로 심을 수 있단다.") });
            } else if (story.Stage == StoryStage.FindForest) {
                SayLines(new[] { L("할머니", "동쪽으로 가 보렴. 무너진 성벽 근처에 누가 있을지도 몰라.") });
            } else if (story.Stage == StoryStage.Book) {
                var page = g.Data.Story.Pages[Mathf.Max(0, story.NextPageIndex)];
                SayLines(new[] { L("할머니", page.Grandma), L("할머니", $"(이야기책: {page.Objective})") });
            } else if (g.TryVolumePage(out _, out var volumePage, out var volumeProgress)) {
                SayLines(new[] { L("할머니", volumePage.Grandma), L("할머니", $"(이야기책: {VolumeService.Objective(volumePage, volumeProgress, g.VolumeNow)})") });
            } else if (g.IsFinalOpen && !g.IsFinalCleared) {
                SayLines(new[] { L("할머니", "재의 왕국의 나루터가 열렸단다. 불씨를 함께 지켜 주렴.") });
            } else {
                SayLines(new[] { L("할머니", "이제 너희가 이야기를 들려주렴. 섬을 마음껏 꾸며 보거라.") });
            }
        }

        private void TalkBori(Game g) {
            if (!story.BoriFound) {
                story.FindBori();
                var lines = new List<DialogueLine>(Lines("boriFind"));
                lines.Add(g.Village.Count("house") > 0 ? L("보리", "벌써 집이 있다고? 당장 가자!") : L("", "마을에 집을 지으면 보리가 이사 와요."));
                SayLines(lines);
                g.Save();
                return;
            }
            if (story.BoriHome && Time.time - boriBread > 60f) {
                boriBread = Time.time;
                foreach (var p in g.Players) {
                    p.HealFull();
                }
                Say("boriHome");
                g.Fx.Play("revive", bori.transform.position);
                return;
            }
            SayLines(new[] { L("보리", story.BoriHome ? "빵은 조금 있다 또 구워 줄게. 할머니께 안부 전해 주렴." : "마을에 집이 생기면 꼭 불러 주렴.") });
        }

        private void MeetHaru() {
            if (story.Stage != StoryStage.FindForest || meeting) {
                return;
            }
            meeting = true;
            var g = Game.I;
            bool solo = !g.Companion.Joined;
            Say(solo ? "meet" : "meetCoop", () => {
                if (solo) {
                    var h = g.Players[1];
                    g.SetCompanion(g.Companion.Join());
                    h.PlaceAt(haru.transform.position);
                    h.HealFull();
                    g.Fx.Play("revive", h.Position);
                }
                story.MeetHaru();
                g.Fx.Play("page", g.Players[0].Position, 0f, "새 이야기");
                g.Save();
            });
        }

        public void OnGuardianPurified() {
            story.PurifyGuardian();
        }

        // ---------- 이벤트 ----------
        private void OnStageChanged(StoryStage stage) {
            var g = Game.I;
            if (stage == StoryStage.FindForest) {
                g.Fx.Play("page", g.Players[0].Position, 0f, "새 이야기");
                Say("bloom");
                g.Save();
            }
        }

        private void OnPageCompleted(int i) {
            var g = Game.I;
            g.Fx.Play("page", g.Players[0].Position, 0f, "이야기!");
            g.Hud.Toast($"이야기책 「{g.Data.Story.Pages[i].Title}」 완성!");
            g.Save();
        }

        private void OnBookCompleted() {
            Say("end", () => Game.I.ChapterClear());
        }

        private void OnBoriMovedIn() {
            var g = Game.I;
            bori.transform.position = BoriSpot();
            bori.SetFrames(new[] { WorldArt.Bori(0, true), WorldArt.Bori(1, true) });
            g.Fx.Play("build", bori.transform.position);
            g.Hud.Toast("보리가 마을로 이사 왔어요!");
        }

        // ---------- 마법 배우기 ----------
        /// <summary>이야기 진행으로 새 속성을 배운 순간: 연출 + 모모의 설명.</summary>
        public void AnnounceMagic(ElementSpec e) {
            var g = Game.I;
            var p = g.Players[0];
            g.Fx.MagicLearn(p.Position, g.Fx.PaletteOf(e.Colors), e.Spell);
            g.Hud.Toast($"새 마법 「{e.Spell}」을 배웠어요! ({e.Name} 속성)");
            if (!string.IsNullOrEmpty(e.LearnLine)) {
                pendingLearn.Enqueue(e.LearnLine);
            }
        }

        private readonly Queue<string> pendingLearn = new Queue<string>();

        // ---------- 매 프레임 ----------
        private void Update() {
            var g = Game.I;
            if (g == null || story == null || !g.Running) {
                return;
            }
            bool notMet = !g.Companion.Joined;
            haru.gameObject.SetActive(notMet && story.Stage >= StoryStage.FindForest);
            bori.gameObject.SetActive(story.Stage >= StoryStage.Book);
            if (story.BoriHome) {
                bori.SetFrames(new[] { WorldArt.Bori(0, true), WorldArt.Bori(1, true) });
                bori.transform.position = BoriSpot();
            }
            grandma.Wants = story.Stage == StoryStage.TalkToGrandma;
            haru.Wants = true;
            bori.Wants = !story.BoriFound || (story.BoriHome && Time.time - boriBread > 60f) || g.IsRequester("bori");
            grandma.Wants |= g.IsRequester("grandma");
            momo.Wants = g.IsRequester("momo");
            MarkNeighbor(g, grandma);
            MarkNeighbor(g, momo);
            MarkNeighbor(g, bori);
            if (g.Paused) {
                return;
            }
            if (pendingLearn.Count > 0 && !g.Dialogue.IsOpen) {
                SayLines(new[] { L("모모", pendingLearn.Dequeue()) });
                return;
            }
            if (story.Stage == StoryStage.FindForest && !g.Dialogue.IsOpen) {
                Vector2 ruin = g.Map.Tile(g.Data.World.Ruin.X, g.Data.World.Ruin.Y);
                float r = (notMet ? 30f : 60f) * Map.Px;
                foreach (var p in g.ActivePlayers()) {
                    if (Vector2.Distance(p.Position, ruin) < r) {
                        MeetHaru();
                        break;
                    }
                }
            }
            if (IsNight && AnyPlayerInForest && story.Stage == StoryStage.Book && UnityEngine.Random.value < 0.3f) {
                g.Fx.Firefly(g.Players[0].Position + UnityEngine.Random.insideUnitCircle * 2f);
            }
        }

        /// <summary>HUD 왼쪽 위 목표 (제목, 할 일).</summary>
        public (string title, string objective) QuestText() {
            if (Game.I.TryZoneQuest(out var zoneQuest)) {
                return zoneQuest;
            }
            var g = Game.I;
            if (g.TryGuideText(out var guide)) {
                return guide;
            }
            var pages = g.Data.Story.Pages;
            switch (story.Stage) {
                case StoryStage.Intro:
                case StoryStage.TalkToGrandma:
                    return ("프롤로그", "할머니에게 말 걸기");
                case StoryStage.PlantFlower:
                    return ("프롤로그", "마을 땅에 꽃밭 심기");
                case StoryStage.FindForest:
                    return ("프롤로그", "동쪽 폐허에서 이야기 속 숲 찾기");
                case StoryStage.Book:
                    int i = Mathf.Max(0, story.NextPageIndex);
                    return ($"숲의 이야기 {story.CompletedCount}/{pages.Count}", PageObjective(g, pages[i]));
                default:
                    return g.TryVolumeQuest(out var volumeQuest) ? volumeQuest : ("숲의 이야기 완성", "마을을 꾸미고 수집 도감을 채워 보세요.");
            }
        }

        private string PageObjective(Game g, PageSpec page) {
            switch (page.Type) {
                case PageType.BuildCount:
                    var def = g.Data.FindBuilding(page.Target);
                    return $"{(def == null ? page.Target : def.Name)} 짓기 {Mathf.Min(page.Count, g.Village.Count(page.Target))}/{page.Count}";
                case PageType.RescueNpc:
                    return !story.BoriFound ? "숲 남쪽 동굴의 보리 찾기" : "마을에 집을 지어 보리 초대하기";
                case PageType.NightInZone:
                    return IsNight ? $"밤의 숲에서 반딧불이 보기 {Mathf.Min(page.Seconds, story.NightSeconds):0}/{page.Seconds:0}초" : "밤에 숲에서 반딧불이 보기";
                case PageType.PurifyBoss:
                    return g.Village.GateOpen ? "바위문 너머 수호자 정화 → 숲의 균열 닫기" : $"마을 Lv {g.Village.VillageLevel}/{g.Data.World.GateVillageLevel} → 바위문 열기";
                default:
                    return page.Objective;
            }
        }
    }
}
