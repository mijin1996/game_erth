using System.Collections.Generic;
using Erth.Domain.Model;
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
        private const string BubbleKey = "ui_bubble_talk";
        private const string NoticeKey = "ui_bubble_notice";
        private const string WaveKey = "fx_wave";
        private const string CakeKey = "item_cake";
        private const string WaterKey = "tile_water";
        private const string SandKey = "tile_sand";
        private const string MudKey = "tile_mud";
        private const string BoatKey = "boat_row";
        private const string PierKey = "pier_ferry";
        private const string WispKey = "enemy_wisp_0";
        private const string TurtleKey = "boss_turtle_0";
        private const string LightningWarnKey = "fx_lightning_warn";
        private const string LightningKey = "fx_lightning";
        private const string LanternLitKey = "lantern_lit";
        private const string EmberKey = "ember_0";
        // 광장 그림 (그림 담당이 Resources/Art 에 넣는다. 없으면 PlazaArt 가 코드 도형으로 대신한다. 파일이 들어오면 Keys 에도 더한다)
        public const string PlazaBoardKey = "plaza_board";
        public const string PlazaMonumentKey = "plaza_monument";
        public const string PlazaPedestalKey = "plaza_pedestal";
        public const string EndingKey = "ending_art";
        // 땅 종류 → 타일 그림 (3권 시장 · 4권 눈 · 마지막 장 재)
        private static readonly string[] GroundKeys = { "market", "snow", "ash", "cave" };
        // 지역 장식 그림 (RegionProp.Id 와 같은 이름)
        private static readonly string[] PropKeys = { "stall_market", "tent_festival" };
        private static readonly string[] SueKeys = { "npc_sue_0", "npc_sue_1" };

        // 봄 · 여름 · 가을 · 겨울 순서 (SeasonEventService 의 기념품 순서와 같다)
        private static readonly string[] SouvenirKeys = { "souv_wreath", "souv_lantern", "souv_strawdoll", "souv_candle" };

        // TalentId 순서 (검술 · 궁술 · 마법 · 농사 · 제작)
        private static readonly string[] TalentKeys = { "talent_sword", "talent_bow", "talent_magic", "talent_farm", "talent_craft" };

        // 야간 재료 4종: 아이콘(테두리 16x16) · 월드 채집 지점(평면 색). 봄 · 여름 · 가을 · 겨울 순서
        private static readonly string[] NightIconKeys = { "item_night_0", "item_night_1", "item_night_2", "item_night_3" };
        private static readonly string[] NightSpotKeys = { "spot_night_0", "spot_night_1", "spot_night_2", "spot_night_3" };

        private static readonly string[] SeasonHatKeys = { "hat_spring", "hat_summer", "hat_autumn", "hat_winter" };

        // 메뉴 카드 아이콘 (CardButton 이 ui_card_이름 으로 찾는다)
        public static readonly string[] CardKeys = { "ui_card_book", "ui_card_codex", "ui_card_settings", "ui_card_collect", "ui_card_photo", "ui_card_branch", "ui_card_day", "ui_card_talent", "ui_card_title" };

        public static IReadOnlyList<string> Keys { get; } = new List<string> {
            StallKey, StakeKey, NametagKey, FogKey, MoonKey,
            SouvenirKeys[0], SouvenirKeys[1], SouvenirKeys[2], SouvenirKeys[3],
            BubbleKey, NoticeKey, CakeKey, SeasonHatKeys[0], SeasonHatKeys[1], SeasonHatKeys[2], SeasonHatKeys[3],
            TalentKeys[0], TalentKeys[1], TalentKeys[2], TalentKeys[3], TalentKeys[4],
            "enemy_boar_0", "boss_scale_0", "enemy_wraith_0", "boss_clown_0", "boss_king_0",
            "npc_dori_0", "npc_dori_1", "npc_mori_0", "npc_mori_1", "npc_ruru_0", "npc_ruru_1",
            "npc_pipi_0", "npc_pipi_1", "npc_dudu_0", "npc_dudu_1", "npc_byeol_0", "npc_byeol_1",
            WaterKey, SandKey, MudKey, BoatKey, PierKey, WispKey, TurtleKey, SueKeys[0], SueKeys[1],
            "npc_con_0", "npc_con_1", "portrait_con", "portrait_sue", "weapon_dagger", LightningWarnKey, LightningKey, WaveKey, "bullet_water_0", "bullet_water_1",
            "tile_market", "tile_snow", "tile_ash", PropKeys[0], PropKeys[1], LanternLitKey, EmberKey,
            "enemy_spore_0", NightIconKeys[0], NightIconKeys[1], NightIconKeys[2], NightIconKeys[3],
            NightSpotKeys[0], NightSpotKeys[1], NightSpotKeys[2], NightSpotKeys[3],
            "tile_cave", "tile_cave_wall", "cave_spike_0", "cave_spike_1", "cave_spike_2", "cave_door_0", "cave_chest_0", "cave_spring_0",
            "boss_bigslime_0", "boss_twinwisp_0",
            EndingKey, CardKeys[0], CardKeys[1], CardKeys[2], CardKeys[3], CardKeys[4], CardKeys[5], CardKeys[6], CardKeys[7], CardKeys[8]
        };

        /// <summary>땅 종류("market" · "snow" · "ash" · "cave")의 16도트 타일. 모르는 땅이거나 파일이 없으면 null — 부르는 쪽이 단색을 쓴다.</summary>
        public static Sprite TileGround(string ground) {
            return !string.IsNullOrEmpty(ground) && System.Array.IndexOf(GroundKeys, ground) >= 0 ? SpriteStore.Find("tile_" + ground) : null;
        }

        // 틈새 동굴 (파일이 없으면 null — 그리는 쪽이 단색으로 대신한다)
        public static Sprite TileCaveWall() => SpriteStore.Find("tile_cave_wall");

        /// <summary>가시 그림: 0 꺼짐 · 1 곧 켜짐 · 2 켜짐.</summary>
        public static Sprite CaveSpike(int state) => SpriteStore.Find("cave_spike_" + Mathf.Clamp(state, 0, 2));

        public static Sprite CaveDoor() => SpriteStore.Find("cave_door_0");

        public static Sprite CaveChest() => SpriteStore.Find("cave_chest_0");

        public static Sprite CaveSpring() => SpriteStore.Find("cave_spring_0");

        public static Sprite BigSlimeBoss() => SpriteStore.Find("boss_bigslime_0");

        public static Sprite TwinWispBoss() => SpriteStore.Find("boss_twinwisp_0");

        /// <summary>지역 장식 그림 (stall_market · tent_festival). 없으면 null.</summary>
        public static Sprite Prop(string id) {
            return !string.IsNullOrEmpty(id) && System.Array.IndexOf(PropKeys, id) >= 0 ? SpriteStore.Find(id) : null;
        }

        /// <summary>켠 등불 그림. 없으면 null — 가로등 그림을 쓴다.</summary>
        public static Sprite LanternLit() => SpriteStore.Find(LanternLitKey);

        /// <summary>마지막 장 불씨 그림. 없으면 null — 모닥불에 색을 입힌다.</summary>
        public static Sprite Ember() => SpriteStore.Find(EmberKey);

        public static Sprite PlazaBoard() => SpriteStore.Find(PlazaBoardKey);

        public static Sprite PlazaMonument() => SpriteStore.Find(PlazaMonumentKey);

        public static Sprite PlazaPedestal() => SpriteStore.Find(PlazaPedestalKey);

        public static Sprite Stall() => SpriteStore.Find(StallKey);

        public static Sprite ZoneStake() => SpriteStore.Find(StakeKey);

        public static Sprite ZoneNametag() => SpriteStore.Find(NametagKey);

        public static Sprite ZoneFog() => SpriteStore.Find(FogKey);

        public static Sprite SpringMoon() => SpriteStore.Find(MoonKey);

        public static Sprite Talent(TalentId id) {
            int i = (int)id;
            return i >= 0 && i < TalentKeys.Length ? SpriteStore.Find(TalentKeys[i]) : null;
        }

        /// <summary>엔딩 완성 창의 그림 (잿빛 왕이 물러나고 불씨가 다시 피는 장면). 파일이 없으면 null — 창은 그림 자리 없이 그대로.</summary>
        public static Sprite Ending() => SpriteStore.Find(EndingKey);

        public static Sprite TalkBubble() => SpriteStore.Find(BubbleKey);

        public static Sprite BubbleNotice() => SpriteStore.Find(NoticeKey);

        public static Sprite Cake() => SpriteStore.Find(CakeKey);

        public static Sprite TileWater() => SpriteStore.Find(WaterKey);

        public static Sprite TileSand() => SpriteStore.Find(SandKey);

        public static Sprite TileMud() => SpriteStore.Find(MudKey);

        public static Sprite Boat() => SpriteStore.Find(BoatKey);

        public static Sprite Pier() => SpriteStore.Find(PierKey);

        public static Sprite Wisp() => SpriteStore.Find(WispKey);

        public static Sprite LightningWarn() => SpriteStore.Find(LightningWarnKey);

        /// <summary>데이터가 고른 종류의 탄 그림 (frame 0 · 1). 종류가 없거나 그림이 없으면 null — 기본 탄을 쓴다.</summary>
        public static Sprite Bullet(string kind, int frame) {
            return string.IsNullOrEmpty(kind) ? null : SpriteStore.Find($"bullet_{kind}_{Mathf.Abs(frame) % 2}");
        }

        public static Sprite Wave() => SpriteStore.Find(WaveKey);

        public static Sprite Lightning() => SpriteStore.Find(LightningKey);

        public static Sprite Turtle() => SpriteStore.Find(TurtleKey);

        // 3 · 4권 · 마지막 장 몬스터 · 보스 그림 (파일이 없으면 null — 그리는 쪽이 기존 그림으로 대신한다)
        public static Sprite Boar() => SpriteStore.Find("enemy_boar_0");

        public static Sprite ScaleBoss() => SpriteStore.Find("boss_scale_0");

        public static Sprite Spore() => SpriteStore.Find("enemy_spore_0");

        public static Sprite NightIcon(int kind) => kind >= 0 && kind < NightIconKeys.Length ? SpriteStore.Find(NightIconKeys[kind]) : null;

        public static Sprite NightSpot(int kind) => kind >= 0 && kind < NightSpotKeys.Length ? SpriteStore.Find(NightSpotKeys[kind]) : null;

        public static Sprite Wraith() => SpriteStore.Find("enemy_wraith_0");

        public static Sprite KingBoss() => SpriteStore.Find("boss_king_0");

        public static Sprite ClownBoss() => SpriteStore.Find("boss_clown_0");

        public static Sprite Portrait(string id) => SpriteStore.Find($"portrait_{id}");

        public static Sprite Neighbor(string id, int frame) => SpriteStore.Find($"npc_{id}_{Mathf.Abs(frame) % 2}");

        public static Sprite Sue(int frame) => SpriteStore.Find(SueKeys[Mathf.Abs(frame) % SueKeys.Length]);

        /// <summary>기념품 팝업에 곁들이는 계절 모자 그림 (옷으로는 쓰지 않는다).</summary>
        public static Sprite SeasonHat(int season) {
            return season >= 0 && season < SeasonHatKeys.Length ? SpriteStore.Find(SeasonHatKeys[season]) : null;
        }

        public static Sprite Souvenir(int season) {
            return season >= 0 && season < SouvenirKeys.Length ? SpriteStore.Find(SouvenirKeys[season]) : null;
        }
    }
}
