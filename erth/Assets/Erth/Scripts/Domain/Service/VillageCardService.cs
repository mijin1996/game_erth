using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>마을 상태에서 카드에 적을 값을 만든다 (순수 함수).</summary>
    public static class VillageCardService {
        public static VillageCard Make(string playerName, int day, int villageLevel, int charm, float gray,
            IReadOnlyList<PlacedBuilding> buildings, GameConfig config) {
            int built = 0, deco = 0;
            foreach (var b in buildings) {
                var spec = config.FindBuilding(b.Id);
                if (spec == null) {
                    continue;
                }
                if (spec.IsDeco) {
                    deco++;
                } else {
                    built++;
                }
            }
            string title = string.IsNullOrWhiteSpace(playerName) ? "우리 마을" : $"{playerName.Trim()}의 마을";
            int color = (int)Math.Round((1f - Math.Max(0f, Math.Min(1f, gray))) * 100f);
            return new VillageCard(title, day, villageLevel, built, deco, charm, color);
        }
    }
}
