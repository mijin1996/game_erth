using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Data.Dto;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Data.Mapper {
    /// <summary>저장 DTO ↔ 도메인 SaveState. 옛 버전(1) 파일도 빈 칸을 기본값으로 채워 읽는다.</summary>
    public static class SaveMapper {
        private const int AllSeasonBits = 0b1111;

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
                d.found, d.deliveredDay, d.daySold ?? Array.Empty<int>(), d.daySoldGold,
                EventFrom(d), BranchFrom(d), d.keepsakes,
                Enum.IsDefined(typeof(DifficultyId), d.difficulty) ? (DifficultyId)d.difficulty : DifficultyId.Normal,
                NeighborsFrom(d), ZonesFrom(d), RegionsFrom(d), GrowthFrom(d), VolumesFrom(d), LightFrom(d), new PatternState(Math.Max(0, d.patternOwned), Math.Max(0, d.patternWorn) - 1),
                ForgeState.Restore(d.forgeMaterials, d.forgeLevels, d.forgeOrder - 1), HomeFrom(d), CaveRecord.Restore(d.caveBestRooms, d.caveClears), VillageFrom(d));
        }

        // 주민 칸이 없는 옛 저장은 호감 0 에서
        private static NeighborState NeighborsFrom(SaveDto d) {
            var friends = (d.friends ?? Array.Empty<FriendDto>())
                .Select(f => new Friend(f.id, f.affinity, f.talkedDay, f.giftDay, f.birthdayGifted, f.thanksGot, f.furnitureGot, f.welcomed, f.housed)).ToArray();
            return new NeighborState(d.newsDay, string.IsNullOrEmpty(d.news) ? null : d.news, d.newsHeard, friends);
        }

        // 권 칸이 없는 옛 저장은 모든 권이 시작 전
        private static VolumeState VolumesFrom(SaveDto d) {
            return new VolumeState((d.volumes ?? Array.Empty<VolumeProgressDto>())
                .Where(v => !string.IsNullOrEmpty(v.id))
                .Select(v => new VolumeProgress(v.id, v.pages ?? Array.Empty<bool>(), Math.Max(0, v.catches), v.opened, Math.Max(0, v.sold), Math.Max(0, v.dishes))).ToArray());
        }

        // 마을 칸이 없는 옛 저장은 null — Game 이 현재 상태(건물 · 호감)로 단계와 칭호를 계산한다
        private static VillageState VillageFrom(SaveDto d) {
            if (!d.villageSaved) {
                return null;
            }
            var titleIds = d.villageTitleIds ?? Array.Empty<string>();
            var titleDays = d.villageTitleDays ?? Array.Empty<int>();
            var titles = titleIds.Select((id, i) => new EarnedTitle(id, i < titleDays.Length ? titleDays[i] : 0)).ToArray();
            var baseIds = d.villageBaseIds ?? Array.Empty<string>();
            var baseAffinity = d.villageBaseAffinity ?? Array.Empty<int>();
            var baseline = baseIds.Where((_, i) => i < baseAffinity.Length).Select((id, i) => new AffinityMark(id, baseAffinity[i])).ToArray();
            var letter = d.villageLetterDay <= 0 ? null
                : new VillageLetter(d.villageLetterDay, d.villageLetterKind ?? "", d.villageLetterSender ?? "", Math.Max(0, d.villageLetterPick), d.villageLetterArg ?? "", d.villageLetterRead);
            return new VillageState(d.villageName ?? "", Math.Max(0, d.villageStage), d.villageStageDays ?? Array.Empty<int>(), titles,
                Math.Max(0, d.villageGuests), Math.Max(0, d.villageDayGuests), Math.Max(0, d.villagePrevGuests),
                d.villageDayBuilds ?? Array.Empty<string>(), d.villagePrevBuilds ?? Array.Empty<string>(), baseline, letter, Math.Max(0, d.villageSeenReal),
                Math.Max(0, d.villageGifts), Math.Max(0, d.villageSeasons) & AllSeasonBits);
        }

        // 집 칸이 없는 옛 저장은 빈 방. 방 안인지 · 겹침은 설정이 있어야 알아서 Game 이 HomeService.Sanitize 로 고른다
        private static HomeState HomeFrom(SaveDto d) {
            var ids = d.homeFurnitureId ?? Array.Empty<string>();
            var xs = d.homeFurnitureX ?? Array.Empty<int>();
            var ys = d.homeFurnitureY ?? Array.Empty<int>();
            var placed = new List<PlacedFurniture>();
            for (int i = 0; i < ids.Length && i < xs.Length && i < ys.Length; i++) {
                if (!string.IsNullOrEmpty(ids[i])) {
                    placed.Add(new PlacedFurniture(ids[i], xs[i], ys[i]));
                }
            }
            var stockIds = d.homeStockId ?? Array.Empty<string>();
            var counts = d.homeStockCount ?? Array.Empty<int>();
            var stock = new List<FurnitureStock>();
            for (int i = 0; i < stockIds.Length && i < counts.Length; i++) {
                if (!string.IsNullOrEmpty(stockIds[i]) && counts[i] > 0) {
                    stock.Add(new FurnitureStock(stockIds[i], counts[i]));
                }
            }
            return new HomeState(placed, stock, (d.homeStorage ?? Array.Empty<int>()).Select(n => Math.Max(0, n)).ToArray());
        }

        // 등불 칸이 없는 옛 저장은 등불 없음
        private static LanternState LightFrom(SaveDto d) {
            return new LanternState((d.lanterns ?? Array.Empty<LanternDto>())
                .Where(l => !string.IsNullOrEmpty(l.region))
                .Select(l => new Lantern(l.region, new GridPoint(l.x, l.y))).ToArray());
        }

        // 지역 칸이 없는 옛 저장은 집만 열린 상태. 이어하기는 늘 집에서
        private static RegionState RegionsFrom(SaveDto d) {
            var state = RegionState.Start;
            foreach (var id in d.regionsUnlocked ?? Array.Empty<string>()) {
                if (!string.IsNullOrEmpty(id)) {
                    state = state.Unlock(id);
                }
            }
            foreach (var id in d.regionsCleared ?? Array.Empty<string>()) {
                if (!string.IsNullOrEmpty(id)) {
                    state = state.Clear(id);
                }
            }
            return state;
        }

        // 성장 칸이 없는 옛 저장은 null (레벨 1 · 재능 0)
        private static GrowthState GrowthFrom(SaveDto d) {
            if (d.xp <= 0 && (d.talentActions == null || d.talentActions.Length == 0) && d.talentFocus <= 0) {
                return null;
            }
            return GrowthState.Restore(d.xp, d.talentActions, d.talentFocus - 1);
        }

        private static ZoneState ZonesFrom(SaveDto d) {
            return new ZoneState((d.zones ?? Array.Empty<ZoneProgressDto>())
                .Select(z => new ZoneProgress(z.id, z.value, z.done)).ToArray());
        }

        // 갈래 칸이 없는 옛 저장은 고르지 않은 상태
        private static BranchState BranchFrom(SaveDto d) {
            if (d.branchSteps == null || d.branchCounts == null) {
                return null;
            }
            var state = BranchState.None.Select(Enum.IsDefined(typeof(BranchId), d.branch) ? (BranchId)d.branch : BranchId.None);
            int n = Math.Min(BranchState.BranchCount, Math.Min(d.branchSteps.Length, d.branchCounts.Length));
            for (int i = 0; i < n; i++) {
                state = state.With((BranchId)(i + 1), new BranchProgress(Math.Max(0, d.branchSteps[i]), Math.Max(0, d.branchCounts[i])));
            }
            return state;
        }

        private static DailyEventState EventFrom(SaveDto d) {
            if (d.eventDay <= 0) {
                return null;
            }
            var kind = Enum.IsDefined(typeof(DailyEventKind), d.eventKind) ? (DailyEventKind)d.eventKind : DailyEventKind.None;
            return new DailyEventState(d.eventDay, kind, d.eventClaimed);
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
                keepsakes = s.Keepsakes,
                regionsUnlocked = (s.Regions ?? RegionState.Start).Unlocked.ToArray(),
                regionsCleared = (s.Regions ?? RegionState.Start).Cleared?.ToArray() ?? new string[0],
                volumes = (s.Volumes ?? VolumeState.None).List
                    .Select(v => new VolumeProgressDto { id = v.Id, pages = v.Pages.ToArray(), catches = v.Catch, opened = v.IsOpened, sold = v.Sold, dishes = v.Dishes }).ToArray(),
                patternOwned = (s.Pattern ?? PatternState.None).Owned,
                patternWorn = (s.Pattern ?? PatternState.None).Worn + 1,
                homeFurnitureId = (s.Home ?? HomeState.Empty).Placed.Select(f => f.Id).ToArray(),
                homeFurnitureX = (s.Home ?? HomeState.Empty).Placed.Select(f => f.X).ToArray(),
                homeFurnitureY = (s.Home ?? HomeState.Empty).Placed.Select(f => f.Y).ToArray(),
                homeStockId = (s.Home ?? HomeState.Empty).Stock.Select(f => f.Id).ToArray(),
                homeStockCount = (s.Home ?? HomeState.Empty).Stock.Select(f => f.Count).ToArray(),
                homeStorage = (s.Home ?? HomeState.Empty).Storage.ToArray(),
                forgeMaterials = (s.Forge ?? ForgeState.None).Materials.ToArray(),
                forgeLevels = (s.Forge ?? ForgeState.None).Levels.ToArray(),
                forgeOrder = (s.Forge ?? ForgeState.None).Pending + 1,
                caveBestRooms = (s.CaveLog ?? CaveRecord.None).BestRooms,
                caveClears = (s.CaveLog ?? CaveRecord.None).Clears,
                villageSaved = s.Village != null,
                villageName = s.Village?.Name ?? "",
                villageStage = s.Village?.Stage ?? 0,
                villageStageDays = s.Village?.StageDays.ToArray() ?? new int[0],
                villageTitleIds = s.Village?.Titles.Select(t => t.Id).ToArray() ?? new string[0],
                villageTitleDays = s.Village?.Titles.Select(t => t.Day).ToArray() ?? new int[0],
                villageGuests = s.Village?.TotalGuests ?? 0,
                villageDayGuests = s.Village?.DayGuests ?? 0,
                villagePrevGuests = s.Village?.PrevGuests ?? 0,
                villageGifts = s.Village?.GiftCount ?? 0,
                villageSeasons = s.Village?.SeasonMask ?? 0,
                villageDayBuilds = s.Village?.DayBuilds.ToArray() ?? new string[0],
                villagePrevBuilds = s.Village?.PrevBuilds.ToArray() ?? new string[0],
                villageBaseIds = s.Village?.Baseline.Select(m => m.Id).ToArray() ?? new string[0],
                villageBaseAffinity = s.Village?.Baseline.Select(m => m.Affinity).ToArray() ?? new int[0],
                villageLetterDay = s.Village?.Letter?.Day ?? 0,
                villageLetterKind = s.Village?.Letter?.Kind ?? "",
                villageLetterSender = s.Village?.Letter?.Sender ?? "",
                villageLetterPick = s.Village?.Letter?.Pick ?? 0,
                villageLetterArg = s.Village?.Letter?.Arg ?? "",
                villageLetterRead = s.Village?.Letter?.IsRead ?? false,
                villageSeenReal = s.Village?.SeenReal ?? 0,
                lanterns = (s.Light ?? LanternState.None).Lanterns
                    .Select(l => new LanternDto { region = l.RegionId, x = l.At.X, y = l.At.Y }).ToArray(),
                zones = (s.Zones ?? ZoneState.None).Zones
                    .Select(z => new ZoneProgressDto { id = z.Id, value = z.Value, done = z.IsDone }).ToArray(),
                newsDay = s.Neighbors?.Day ?? 0,
                news = s.Neighbors?.News,
                newsHeard = s.Neighbors?.IsNewsHeard ?? false,
                friends = (s.Neighbors ?? NeighborState.None).Friends.Select(f => new FriendDto {
                    id = f.Id, affinity = f.Affinity, talkedDay = f.TalkedDay, giftDay = f.GiftDay, birthdayGifted = f.IsBirthdayGifted,
                    thanksGot = f.IsThanksGot, furnitureGot = f.IsFurnitureGot, welcomed = f.IsWelcomed, housed = f.IsHoused
                }).ToArray(),
                eventDay = s.Event?.Day ?? 0,
                eventKind = (int)(s.Event?.Kind ?? DailyEventKind.None),
                eventClaimed = s.Event?.IsClaimed ?? false,
                branch = (int)(s.Branch?.Selected ?? BranchId.None),
                branchSteps = (s.Branch ?? BranchState.None).Progress.Select(p => p.Step).ToArray(),
                branchCounts = (s.Branch ?? BranchState.None).Progress.Select(p => p.Count).ToArray(),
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
                difficulty = (int)s.Difficulty,
                xp = s.Growth?.Xp ?? 0,
                talentActions = s.Growth == null ? null : s.Growth.Actions.ToArray(),
                talentFocus = (s.Growth?.Focus ?? GrowthState.NoFocus) + 1,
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
