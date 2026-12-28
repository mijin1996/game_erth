using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using Erth.World;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 마을 성장 · 인정: 이름 · 단계 · 칭호 · 아침 편지 · 정산 · 광장 (명세 add-village-recognition). 규칙은 VillageGrowthService.</summary>
    public sealed partial class Game {
        private const float VillageCheckSeconds = 1f;
        private const float PlazaReach = 2.2f;   // 게시판 · 비석 앞에서 이 안이면 누를 수 있다 (칸)
        private static readonly DateTime RealEpoch = new DateTime(2020, 1, 1);

        private VillageState villageLog = VillageState.Fresh;
        private IReadOnlyList<VillageLine> growthLines = new VillageLine[0];
        private bool growthStageUp;
        private float villageTimer;

        public PlazaWorld Plaza { get; private set; }
        public VillageScreens Recognition { get; private set; }

        /// <summary>캐릭터 만들기에서 지은 마을 이름 (새 게임 시작 때만 쓴다. 비면 기본 이름).</summary>
        public string PendingVillageName { get; set; } = "";

        public VillageState VillageLog => villageLog;
        private VillageSpec VillageData => Data.Village;
        private bool IsVillageOn => VillageData.Stages.Count > 0;

        // 닉네임이 기본("나")이면 없는 것으로 본다 — "어서 와, 나!" 대신 "어서 와, 너!"
        private string NicknameForText => PlayerName == GameSession.DefaultName ? "" : PlayerName;

        /// <summary>이름을 비웠을 때 쓰이는 기본 마을 이름 ("하루의 마을").</summary>
        public string DefaultVillageName => VillageGrowthService.DisplayName(VillageState.Fresh, NicknameForText);

        public string VillageDisplayName => VillageGrowthService.DisplayName(villageLog, NicknameForText);

        /// <summary>대사 · 편지의 {이름} · {마을} 을 바꾼다.</summary>
        public string FillNames(string text) => VillageGrowthService.Fill(text, NicknameForText, VillageDisplayName);

        public int VillageScore => VillageGrowthService.Score(Village.VillageLevel, neighbors, villageLog.TotalGuests);
        public int VillageStage => villageLog.Stage;
        public string VillageStageName => VillageData.Stages.Count > villageLog.Stage ? VillageData.Stages[villageLog.Stage].Name : "";

        // 나루터를 고쳐 연 지역 수 (집 제외) — 개척 칭호의 재료
        private int OpenedRegionCount => regions.Unlocked.Count;

        private int RealDay => (int)(DateTime.Now.Date - RealEpoch).TotalDays + 1;

        // ---------- 시작 · 저장 · 불러오기 ----------
        private void ResetVillage() {
            growthLines = new VillageLine[0];
            growthStageUp = false;
            villageTimer = 0f;
            villageLog = VillageState.Fresh;
        }

        private void StartVillage() {
            villageLog = VillageGrowthService.Rename(VillageState.Fresh, PendingVillageName);
            PendingVillageName = "";
            villageLog = VillageGrowthService.Seen(VillageGrowthService.EnsureBaseline(villageLog, neighbors), RealDay);
            Plaza?.Refresh(VillageStage, PlayerLook, Data.Look);
        }

        private void RestoreVillage(VillageState saved) {
            ResetVillage();
            if (!IsVillageOn) {
                return;
            }
            int day = DayNight.Clock.Day;
            // 칸이 없는 옛 저장은 지금 건물 · 호감으로 단계와 칭호를 계산한다 (얻은 날은 0)
            var up = VillageGrowthService.Refresh(saved ?? VillageState.Fresh, VillageData, Village.VillageLevel, neighbors, day, saved == null, OpenedRegionCount);
            var s = VillageGrowthService.EnsureBaseline(up.State, neighbors);
            bool isAway = VillageGrowthService.IsAway(s.SeenReal, RealDay);
            s = VillageGrowthService.IssueLetter(s, VillageData, day, ResidentSpecs(), isAway);
            villageLog = VillageGrowthService.Seen(s, RealDay);
            Plaza?.Refresh(VillageStage, PlayerLook, Data.Look);
        }

        private IReadOnlyList<NeighborSpec> ResidentSpecs() {
            return Data.Neighbors.Where(n => IsNeighborHome(n.Id)).ToList();
        }

        // ---------- 기록 ----------
        private void RecordVillageGuest() {
            villageLog = VillageGrowthService.AddGuest(villageLog);
            RefreshVillage();
        }

        private void RecordVillageGift() {
            villageLog = VillageGrowthService.AddGift(villageLog);
            RefreshVillage();
        }

        private void RecordVillageBuild(PlacedBuilding b) {
            if (Data.FindBuilding(b.Id)?.IsDeco == false) {
                villageLog = VillageGrowthService.AddBuild(villageLog, b.Id, b.Level);
            }
            RefreshVillage();
        }

        private void UpdateVillage(float dt) {
            if (!IsVillageOn || (villageTimer += dt) < VillageCheckSeconds) {
                return;
            }
            villageTimer = 0f;
            RefreshVillage();
        }

        private void RefreshVillage() {
            if (!IsVillageOn) {
                return;
            }
            RefreshVillage(DayNight.Clock.Day);
        }

        private void RefreshVillage(int day) {
            var up = VillageGrowthService.Refresh(villageLog, VillageData, Village.VillageLevel, neighbors, day, false, OpenedRegionCount);
            villageLog = up.State;
            foreach (var t in up.NewTitles) {
                Hud.Toast("새 칭호: " + (VillageData.FindTitle(t.Id)?.Name ?? t.Id));
            }
            if (up.IsStageUp) {
                Sfx.Play(Erth.Fx.SoundBank.Upgrade);
                Hud.Toast($"{VillageDisplayName}이 {VillageStageName}로 자랐어요!");
                Plaza?.Refresh(VillageStage, PlayerLook, Data.Look, true);
            }
        }

        // ---------- 하루 끝 · 아침 ----------
        /// <summary>하루가 끝날 때: 정산 줄을 만들어 두고, 오늘 기록을 어제로 넘기고, 새 아침 편지를 받는다.</summary>
        private void VillageNewDay(int endedDay) {
            if (!IsVillageOn) {
                return;
            }
            RefreshVillage(endedDay);
            growthStageUp = villageLog.StageDay(villageLog.Stage) == endedDay && villageLog.Stage > 0;
            growthLines = VillageGrowthService.Settlement(villageLog, VillageData, VillageScore, neighbors, endedDay, BuildingNameOf, NeighborNameOf);
            var s = VillageGrowthService.BeginDay(villageLog, neighbors);
            s = VillageGrowthService.IssueLetter(s, VillageData, DayNight.Clock.Day, ResidentSpecs(), false);
            villageLog = VillageGrowthService.Seen(s, RealDay);
        }

        private string BuildingNameOf(string id) => Data.FindBuilding(id)?.Name ?? id;

        private string NeighborNameOf(string id) => Data.Neighbors.FirstOrDefault(n => n.Id == id)?.Name ?? id;

        /// <summary>정산 창을 닫은 뒤: "오늘 마을이 이만큼 컸어요" 쪽을 연다 (한 번만).</summary>
        public void ShowGrowthAfterSummary() {
            if (growthLines.Count == 0 || Recognition == null) {
                return;
            }
            var lines = growthLines;
            growthLines = new VillageLine[0];
            Recognition.ShowGrowth($"오늘 {VillageDisplayName}이 이만큼 컸어요", lines, growthStageUp);
            growthStageUp = false;
        }

        /// <summary>건물 그림이 그려진 사각형(월드) — 클릭이 이 안이면 건물을 눌렀다고 본다.</summary>
        public Rect BuildingRect(PlacedBuilding b) {
            var def = Data.FindBuilding(b.Id);
            return Input.PointerTarget.SpriteRect(Map.Tile(b.X, b.Y + def.Size), Erth.Art.WorldArt.Building(def.Id, b.Level));
        }

        // ---------- 편지 ----------
        public bool HasLetter => villageLog.Letter != null;
        public bool HasUnreadLetter => VillageGrowthService.HasUnread(villageLog);

        /// <summary>편지 제목 — 보낸 사람의 편지 (없으면 이웃의 편지).</summary>
        public string LetterHeading => villageLog.Letter == null || string.IsNullOrEmpty(villageLog.Letter.Sender)
            ? "이웃의 편지" : $"{NeighborNameOf(villageLog.Letter.Sender)}의 편지";

        public bool IsLetterRead => villageLog.Letter != null && villageLog.Letter.IsRead;

        /// <summary>편지함 목록에서 한 통을 눌렀을 때: 메시지 패널을 열고 읽음으로 바꾼다.</summary>
        public void OpenLetter() {
            var letter = villageLog.Letter;
            if (letter == null || Recognition == null) {
                return;
            }
            string text = VillageGrowthService.LetterText(letter, VillageData, villageLog, NicknameForText, BuildingNameOf);
            Recognition.ShowLetter(LetterHeading, text);
            villageLog = VillageGrowthService.ReadLetter(villageLog);
            Save();
        }

        // ---------- 마을 이름 ----------
        public string VillageNameTyped => villageLog.Name;

        public void RenameVillage(string raw) {
            villageLog = VillageGrowthService.Rename(villageLog, raw);
            Save();
        }

        // ---------- 광장 게시판 · 비석 · 동상 ----------
        private bool NearPlaza(Vector2 pos, Transform piece) {
            return piece != null && piece.gameObject.activeInHierarchy && Vector2.Distance(pos, piece.position) <= PlazaReach;
        }

        private InteractionPrompt PlazaPrompt(Vector2 pos) {
            if (Plaza == null || IsAway) {
                return null;
            }
            var piece = NearPlaza(pos, Plaza.board) ? Plaza.board : NearPlaza(pos, Plaza.monument) ? Plaza.monument : null;
            if (piece == null) {
                return null;
            }
            return new InteractionPrompt((Vector2)piece.position + new Vector2(0f, 0.6f), new Vector2(2f, 2f), "보기", "");
        }

        /// <summary>게시판 · 비석 앞에서 공격 키(클릭): 창을 연다. 열었으면 true.</summary>
        public bool TryPlaza(PlayerController p, Vector2? click) {
            if (Plaza == null || IsAway || Recognition == null || !IsVillageOn) {
                return false;
            }
            bool board = NearPlaza(p.Position, Plaza.board) && Input.PointerTarget.Hits(click, Plaza.board.position, PlazaReach);
            bool monument = !board && NearPlaza(p.Position, Plaza.monument) && Input.PointerTarget.Hits(click, Plaza.monument.position, PlazaReach);
            if (board) {
                RefreshVillage();
                var ids = PresentNeighbors();
                var lines = VillageGrowthService.Board(villageLog, VillageData, Village.Buildings.Count(b => Data.FindBuilding(b.Id)?.IsDeco == false), neighbors, ids);
                Recognition.ShowBoard($"{VillageDisplayName} 오늘의 마을", lines);
                return true;
            }
            if (monument) {
                Recognition.ShowMonument("마을 비석", VillageGrowthService.Monument(villageLog, VillageData));
                return true;
            }
            return false;
        }
    }
}
