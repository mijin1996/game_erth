using System.Collections.Generic;
using UnityEngine;

namespace Erth.Art {
    /// <summary>
    /// PNG 파일로만 있는 장식 그림 (행사 좌판 · 기념품 · 숲 구역 표지).
    /// 코드로 그리는 쪽이 따로 있어서, 파일이 없으면 null 을 돌려주고 부르는 쪽이 원래 모양을 쓴다.
    /// </summary>
    public static class FileArt {
        private const string StallKey = "stall_festival";
        private const string StakeKey = "zone_stake";
        private const string NametagKey = "zone_nametag";
        private const string FogKey = "zone_fog";
        private const string MoonKey = "b_spring_moon";

        // 봄 · 여름 · 가을 · 겨울 순서 (SeasonEventService 의 기념품 순서와 같다)
        private static readonly string[] SouvenirKeys = { "souv_wreath", "souv_lantern", "souv_strawdoll", "souv_candle" };

        public static IReadOnlyList<string> Keys { get; } = new List<string> {
            StallKey, StakeKey, NametagKey, FogKey, MoonKey,
            SouvenirKeys[0], SouvenirKeys[1], SouvenirKeys[2], SouvenirKeys[3]
        };

        public static Sprite Stall() => SpriteStore.Find(StallKey);

        public static Sprite ZoneStake() => SpriteStore.Find(StakeKey);

        public static Sprite ZoneNametag() => SpriteStore.Find(NametagKey);

        public static Sprite ZoneFog() => SpriteStore.Find(FogKey);

        public static Sprite SpringMoon() => SpriteStore.Find(MoonKey);

        public static Sprite Souvenir(int season) {
            return season >= 0 && season < SouvenirKeys.Length ? SpriteStore.Find(SouvenirKeys[season]) : null;
        }
    }
}
