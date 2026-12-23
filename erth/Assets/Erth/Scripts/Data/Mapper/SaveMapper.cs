using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Data.Dto;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Data.Mapper {
    /// <summary>저장 DTO ↔ 도메인 SaveState. 옛 버전(1) 파일도 빈 칸을 기본값으로 채워 읽는다.</summary>
    public static class SaveMapper {
        public const int CurrentVersion = 2;

        public static bool IsSupported(this SaveDto d) {
            return d != null && d.version >= 1 && d.version <= CurrentVersion;
        }

        public static SaveState ToModel(this SaveDto d) {
            var buildings = new List<PlacedBuildingState>();
            if (d.buildings != null) {
                foreach (var b in d.buildings) {
                    if (b != null && !string.IsNullOrEmpty(b.id)) {
                        buildings.Add(new PlacedBuildingState(b.id, b.x, b.y, b.level, b.damaged));
                    }
                }
            }
            var stage = (StoryStage)Math.Max(0, Math.Min(5, d.stage));
            return new SaveState(
                string.IsNullOrEmpty(d.playerName) ? "나" : d.playerName,
                Look.FromArray(d.look),
                d.wood, d.stone, d.gold,
                buildings,
                new StorySnapshot(stage, d.pages ?? Array.Empty<bool>(), d.nightSeconds, d.boriFound, d.boriHome, d.guardian, d.gray),
                d.haruJoined, d.playTime, d.maxHp0, d.maxHp1, d.kills, d.combos,
                d.foundCombos ?? Array.Empty<string>(),
                new ClockState(Math.Max(1, d.day), Math.Max(0f, d.daySeconds)),
                new DayTally(d.dayKills, d.dayGold, d.dayBuilt),
                (ThreatLevel)Math.Max(0, Math.Min(2, d.threat)),
                d.haruResting,
                d.ownedLooks == null || d.ownedLooks.Length == 0 ? null : OwnedLooks.FromArray(d.ownedLooks),
                RequestsFrom(d),
                LifeFrom(d),
                d.guide, d.guideDay, d.dayWood, d.dayStone,
                d.found, d.deliveredDay, d.daySold ?? Array.Empty<int>(), d.daySoldGold);
        }

        // 생활 칸이 없는 옛 저장은 빈 상태. 0은 딸기라서 버프는 요리 번호만 인정한다 (LifeService.Restore)
        private static LifeState LifeFrom(SaveDto d) {
            var plots = new List<FarmPlot>();
            if (d.plotX != null && d.plotY != null && d.plotCrop != null && d.plotDays != null && d.plotWatered != null) {
                int n = Math.Min(d.plotX.Length, Math.Min(d.plotY.Length, Math.Min(d.plotCrop.Length, Math.Min(d.plotDays.Length, d.plotWatered.Length))));
                for (int i = 0; i < n; i++) {
                    if (d.plotCrop[i] >= 0 && d.plotCrop[i] < (int)ItemId.Jam) {
                        plots.Add(new FarmPlot(d.plotX[i], d.plotY[i], (ItemId)d.plotCrop[i], Math.Max(0, d.plotDays[i]), d.plotWatered[i]));
                    }
                }
            }
            return LifeService.Restore(plots, d.items, d.stall, d.buff);
        }

        // 의뢰 칸이 없거나 모양이 맞지 않는 옛 저장은 "의뢰 없음"으로 읽는다
        private static DailyRequestState RequestsFrom(SaveDto d) {
            if (d.requestDay <= 0 || d.requestKinds == null || d.requestProgress == null || d.requestDone == null
                || d.requestKinds.Length != d.requestProgress.Length || d.requestKinds.Length != d.requestDone.Length) {
                return null;
            }
            var slots = new List<RequestSlot>();
            for (int i = 0; i < d.requestKinds.Length; i++) {
                int kind = d.requestKinds[i];
                if (Enum.IsDefined(typeof(RequestKind), kind)) {
                    slots.Add(new RequestSlot((RequestKind)kind, Math.Max(0, d.requestProgress[i]), d.requestDone[i]));
                }
            }
            return new DailyRequestState(d.requestDay, slots, d.requestBonus, d.requestCollapsed);
        }

        public static SaveDto ToDto(this SaveState s) {
            var buildings = new PlacedBuildingDto[s.Buildings.Count];
            for (int i = 0; i < buildings.Length; i++) {
                var b = s.Buildings[i];
                buildings[i] = new PlacedBuildingDto { id = b.Id, x = b.X, y = b.Y, level = b.Level, damaged = b.IsDamaged };
            }
            var found = new string[s.FoundCombos.Count];
            for (int i = 0; i < found.Length; i++) {
                found[i] = s.FoundCombos[i];
            }
            var life = s.Life ?? LifeService.Empty;
            var plots = new List<FarmPlot>(life.Plots);
            var stall = new List<ItemId>(life.Stall);
            return new SaveDto {
                plotX = plots.ConvertAll(p => p.X).ToArray(),
                plotY = plots.ConvertAll(p => p.Y).ToArray(),
                plotCrop = plots.ConvertAll(p => (int)p.Crop).ToArray(),
                plotDays = plots.ConvertAll(p => p.Days).ToArray(),
                plotWatered = plots.ConvertAll(p => p.Watered).ToArray(),
                items = new List<int>(life.Items).ToArray(),
                stall = stall.ConvertAll(i => (int)i).ToArray(),
                buff = life.Buff,
                guide = s.Guide,
                guideDay = s.GuideDay,
                dayWood = s.DayWood,
                dayStone = s.DayStone,
                found = s.Found,
                deliveredDay = s.DeliveredDay,
                daySold = s.DaySold == null ? null : new List<int>(s.DaySold).ToArray(),
                daySoldGold = s.DaySoldGold,
                version = CurrentVersion,
                playerName = s.PlayerName,
                look = s.Look.ToArray(),
                wood = s.Wood,
                stone = s.Stone,
                gold = s.Gold,
                buildings = buildings,
                stage = (int)s.Story.Stage,
                pages = s.Story.Pages,
                nightSeconds = s.Story.NightSeconds,
                boriFound = s.Story.BoriFound,
                boriHome = s.Story.BoriHome,
                guardian = s.Story.Guardian,
                haruJoined = s.HaruJoined,
                haruResting = s.HaruResting,
                gray = s.Story.Gray,
                playTime = s.PlayTime,
                maxHp0 = s.MaxHp0,
                maxHp1 = s.MaxHp1,
                kills = s.Kills,
                combos = s.Combos,
                foundCombos = found,
                day = (s.Clock ?? ClockState.Start).Day,
                daySeconds = (s.Clock ?? ClockState.Start).Seconds,
                dayKills = (s.Today ?? DayTally.Empty).Kills,
                dayGold = (s.Today ?? DayTally.Empty).Gold,
                dayBuilt = (s.Today ?? DayTally.Empty).Built,
                threat = (int)s.Threat,
                ownedLooks = s.Owned?.ToArray(),
                requestDay = s.Requests?.Day ?? 0,
                requestKinds = s.Requests == null ? null : s.Requests.Slots.Select(r => (int)r.Kind).ToArray(),
                requestProgress = s.Requests == null ? null : s.Requests.Slots.Select(r => r.Progress).ToArray(),
                requestDone = s.Requests == null ? null : s.Requests.Slots.Select(r => r.IsDone).ToArray(),
                requestBonus = s.Requests?.BonusGiven ?? false,
                requestCollapsed = s.Requests?.IsCollapsed ?? false
            };
        }
    }
}
