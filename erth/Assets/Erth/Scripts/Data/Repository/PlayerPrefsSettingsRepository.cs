using Erth.Domain.Model;
using Erth.Domain.Repository;
using UnityEngine;

namespace Erth.Data.Repository {
    /// <summary>PlayerPrefs(기기별 키-값 저장소)에 설정을 둔다. PC·모바일 모두 같은 코드.</summary>
    public sealed class PlayerPrefsSettingsRepository : ISettingsRepository {
        private readonly string prefix;

        public PlayerPrefsSettingsRepository(string prefix = "erth.") {
            this.prefix = prefix;
        }

        public GameSettings Load() {
            var d = GameSettings.Default;
            return new GameSettings(
                PlayerPrefs.GetFloat(prefix + "music", d.Music),
                PlayerPrefs.GetFloat(prefix + "sfx", d.Sfx),
                PlayerPrefs.GetInt(prefix + "shake", d.ScreenShake ? 1 : 0) == 1,
                PlayerPrefs.GetInt(prefix + "fullscreen", d.Fullscreen ? 1 : 0) == 1,
                PlayerPrefs.GetInt(prefix + "helpSeen", d.HelpSeen ? 1 : 0) == 1,
                PlayerPrefs.GetInt(prefix + "depth", d.DepthEffects ? 1 : 0) == 1);
        }

        public void Save(GameSettings s) {
            PlayerPrefs.SetFloat(prefix + "music", Mathf.Clamp01(s.Music));
            PlayerPrefs.SetFloat(prefix + "sfx", Mathf.Clamp01(s.Sfx));
            PlayerPrefs.SetInt(prefix + "shake", s.ScreenShake ? 1 : 0);
            PlayerPrefs.SetInt(prefix + "fullscreen", s.Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(prefix + "helpSeen", s.HelpSeen ? 1 : 0);
            PlayerPrefs.SetInt(prefix + "depth", s.DepthEffects ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>테스트가 남긴 키를 지운다.</summary>
        public void Clear() {
            foreach (var k in new[] { "music", "sfx", "shake", "fullscreen", "helpSeen", "depth" }) {
                PlayerPrefs.DeleteKey(prefix + k);
            }
        }
    }
}
