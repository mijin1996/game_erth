namespace Erth.Domain.Model {
    /// <summary>이 기기의 설정 (볼륨·흔들림·전체 화면·도움말 본 적 있는지·입체 효과).</summary>
    public sealed record GameSettings(float Music, float Sfx, bool ScreenShake, bool Fullscreen, bool HelpSeen, bool DepthEffects = true) {
        public static GameSettings Default { get; } = new GameSettings(0.8f, 0.8f, true, true, false);

        /// <summary>일부만 바꾼 새 설정 (원본은 그대로). 다른 어셈블리에서도 쓰기 쉬운 형태.</summary>
        public GameSettings With(float? music = null, float? sfx = null, bool? screenShake = null, bool? fullscreen = null, bool? helpSeen = null, bool? depthEffects = null) {
            return new GameSettings(music ?? Music, sfx ?? Sfx, screenShake ?? ScreenShake, fullscreen ?? Fullscreen, helpSeen ?? HelpSeen, depthEffects ?? DepthEffects);
        }
    }
}
