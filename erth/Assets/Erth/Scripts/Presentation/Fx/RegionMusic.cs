namespace Erth.Fx {
    /// <summary>지역(바다 · 시장 · 축제 · 재의 왕국 · 틈새 동굴)과 곡 종류 · 곡 파일 이름의 짝. 규칙이 아니라 연출이라 표현 계층에 둔다.</summary>
    public static class RegionMusic {
        private const string CaveRoomPrefix = "cave_";   // CaveService.RoomPrefix 와 같다 (표현 계층은 문자열만 본다)

        /// <summary>그 지역에서 깔리는 곡 종류. 섬 · 모르는 지역은 Field(= 지역 곡 없음).</summary>
        public static MusicTrack TrackOf(string regionId) {
            if (string.IsNullOrEmpty(regionId)) {
                return MusicTrack.Field;
            }
            if (regionId.StartsWith(CaveRoomPrefix, System.StringComparison.Ordinal)) {
                return MusicTrack.Cave;
            }
            switch (regionId) {
                case "sea":
                    return MusicTrack.Sea;
                case "market":
                    return MusicTrack.Market;
                case "festival":
                    return MusicTrack.Festival;
                case "ash":
                    return MusicTrack.Ash;
                default:
                    return MusicTrack.Field;
            }
        }

        /// <summary>곡 종류의 Resources/Audio 파일 이름 (확장자 없이).</summary>
        public static string FileOf(MusicTrack track) {
            switch (track) {
                case MusicTrack.Boss:
                    return SoundBank.BossMusic;
                case MusicTrack.Night:
                    return SoundBank.NightMusic;
                case MusicTrack.Sea:
                    return SoundBank.SeaMusic;
                case MusicTrack.Market:
                    return SoundBank.MarketMusic;
                case MusicTrack.Festival:
                    return SoundBank.FestivalMusic;
                case MusicTrack.Ash:
                    return SoundBank.AshMusic;
                case MusicTrack.Cave:
                    return SoundBank.CaveMusic;
                default:
                    return SoundBank.FieldMusic;
            }
        }
    }
}
