using System;
using System.Collections.Generic;
using Erth.Data.Dto;
using Erth.Domain.Model;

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
                        buildings.Add(new PlacedBuildingState(b.id, b.x, b.y, b.level));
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
                d.foundCombos ?? Array.Empty<string>());
        }

        public static SaveDto ToDto(this SaveState s) {
            var buildings = new PlacedBuildingDto[s.Buildings.Count];
            for (int i = 0; i < buildings.Length; i++) {
                var b = s.Buildings[i];
                buildings[i] = new PlacedBuildingDto { id = b.Id, x = b.X, y = b.Y, level = b.Level };
            }
            var found = new string[s.FoundCombos.Count];
            for (int i = 0; i < found.Length; i++) {
                found[i] = s.FoundCombos[i];
            }
            return new SaveDto {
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
                gray = s.Story.Gray,
                playTime = s.PlayTime,
                maxHp0 = s.MaxHp0,
                maxHp1 = s.MaxHp1,
                kills = s.Kills,
                combos = s.Combos,
                foundCombos = found
            };
        }
    }
}
