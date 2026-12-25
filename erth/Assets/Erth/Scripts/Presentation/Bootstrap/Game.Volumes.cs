using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 이야기책 2권부터: 열림 · 장 진행 · 목표 글 (명세 add-volume-2-sea-story). 권 번호는 데이터의 id 이고, 바다 권의 id 는 지역 id 와 같다.</summary>
    public sealed partial class Game {
        private VolumeState volumes = VolumeState.None;

        public VolumeState Volumes => volumes;

        /// <summary>장 조건을 따질 지금 세상: 지역 표식 · 지은 건물 수 · 사귄 주민 수.</summary>
        public VolumeWorld VolumeNow => new VolumeWorld(regions, Village.Count, NeighborService.FriendCount(neighbors));
        public IReadOnlyList<string> CompletedVolumeIds => VolumeService.CompletedIds(Data.Volumes, volumes);
        private bool IsBookOneDone => Story.Stage == StoryStage.Done;

        private void RestoreVolumes(VolumeState state) {
            volumes = state ?? VolumeState.None;
        }

        public bool IsVolumeOpen(string id) {
            return id != null && VolumeService.IsOpen(Data.Volumes, volumes, id, IsBookOneDone);
        }

        public bool IsVolumePageDone(string id, int page) {
            return VolumeService.IsPageDone(Data.Volumes, volumes, id, page);
        }

        /// <summary>지금 하는 권(열렸고 아직 안 끝난 첫 권)과 그 권의 다음 장.</summary>
        public bool TryVolumePage(out VolumeSpec spec, out PageSpec page, out VolumeProgress progress) {
            foreach (var v in Data.Volumes) {
                int next = VolumeService.NextPage(v, volumes);
                if (next >= 0 && IsVolumeOpen(v.Id)) {
                    spec = v;
                    page = v.Pages[next];
                    progress = VolumeService.Of(volumes, v.Id);
                    return true;
                }
            }
            spec = null;
            page = null;
            progress = null;
            return false;
        }

        /// <summary>왼쪽 위 목표 창의 제목과 목표.</summary>
        public bool TryVolumeQuest(out (string title, string objective) quest) {
            quest = default;
            var lines = new List<string>();
            string title = null;
            foreach (var spec in Data.Volumes) {
                int next = VolumeService.NextPage(spec, volumes);
                if (next < 0 || !IsVolumeOpen(spec.Id)) {
                    continue;
                }
                var progress = VolumeService.Of(volumes, spec.Id);
                int done = 0;
                foreach (bool p in progress.Pages) {
                    done += p ? 1 : 0;
                }
                title ??= $"{spec.Name} {done}/{spec.Pages.Count}";
                lines.Add(VolumeService.Objective(spec.Pages[next], progress, VolumeNow));
            }
            if (lines.Count == 0) {
                return TryFinalQuest(out quest);
            }
            // 권이 둘 이상 열려 있으면 순서가 자유이니 목표를 모두 보여 준다
            quest = lines.Count == 1 ? (title, lines[0]) : ("이야기책", string.Join("\n", lines));
            return true;
        }

        private void UpdateVolumes() {
            if (Dialogue.IsOpen) {
                return;
            }
            var step = VolumeService.Tick(Data.Volumes, volumes, IsBookOneDone, VolumeNow);
            volumes = step.State;
            UpdateFinalOpen();
            foreach (var (id, index) in step.Completed) {
                var spec = Data.Volumes.First(v => v.Id == id);
                Fx.Play("page", Players[0].Position, 0f, "STORY!");
                Hud.Toast($"{spec.Name} 「{spec.Pages[index].Title}」 완성!");
                Save();
            }
            foreach (var spec in Data.Volumes) {
                if (IsVolumeOpen(spec.Id) && !VolumeService.Of(volumes, spec.Id).IsOpened) {
                    volumes = VolumeService.MarkOpened(Data.Volumes, volumes, spec.Id);
                    Fx.Play("page", Players[0].Position, 0f, "NEW BOOK");
                    SayDialogue("volume" + char.ToUpperInvariant(spec.Id[0]) + spec.Id.Substring(1), Save);
                    return;
                }
            }
        }

        private void RecordNightCatch() {
            volumes = VolumeService.RecordNightCatch(Data.Volumes, volumes);
        }

        private void RecordSale() {
            volumes = VolumeService.RecordSale(Data.Volumes, volumes, IsBookOneDone);
        }

        private void RecordDish(ItemId dish) {
            volumes = VolumeService.RecordDish(Data.Volumes, volumes, dish);
        }

        // ---------- 저울 시세 (3권이 열린 뒤) ----------
        private const string MarketId = "market";

        public bool IsScaleActive => IsVolumeOpen(MarketId);

        /// <summary>오늘 시세를 반영한 값. 3권이 열리기 전에는 그대로.</summary>
        private int ScaledPrice(ItemId item, int basePrice) {
            return IsScaleActive ? ScaleService.Price(basePrice, item, DayNight.Clock.Day, Data.Scale) : basePrice;
        }

        /// <summary>도리 상점에서 하나 판다 (오늘 시세 · 상점 레벨 · 하루 사건을 모두 반영).</summary>
        public void SellToDori(ItemId item) {
            var sale = MarketService.SellToDori(Life, item, Village.PowerOf("shop"), DayNight.Clock.Day, Data.Scale);
            if (sale.Gold <= 0) {
                return;
            }
            int gold = DailyEventService.SaleGold(sale.Gold, DailyEvent, Data.Events);
            Life = sale.State;
            daySold.Add((int)item);
            daySoldGold += gold;
            soldToday = true;
            Wallet.Add("gold", gold);
            Fx.PopItem(WorldArt.Item(item), Players[0].Position, $"+{gold}골드");
            Sfx.Play("coin");
            Save();
        }

        private string ScaleNotice() {
            return IsScaleActive ? ScaleService.Summary(DayNight.Clock.Day, Data.Scale) : "";
        }
    }
}
