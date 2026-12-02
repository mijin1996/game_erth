using Erth.Domain.Repository;
using UnityEngine;

namespace Erth.Data.Repository {
    /// <summary>
    /// 기본 구현: 기기 안에만 기록. Steam 빌드는 SteamAchievementRepository(STEAMWORKS_NET),
    /// Play 스토어 빌드는 PlayGamesAchievementGateway로 바꿔 끼우면 된다 (GameBootstrap에서 한 줄).
    /// </summary>
    public sealed class LocalAchievementRepository : IAchievementRepository {
        private const string Prefix = "erth.ach.";

        public bool IsUnlocked(string id) {
            return PlayerPrefs.GetInt(Prefix + id, 0) == 1;
        }

        public void Unlock(string id) {
            if (IsUnlocked(id)) {
                return;
            }
            PlayerPrefs.SetInt(Prefix + id, 1);
            PlayerPrefs.Save();
            Debug.Log("[erth] 업적 달성: " + id);
        }
    }

#if STEAMWORKS_NET
    /// <summary>Steamworks.NET 패키지를 넣고 Scripting Define에 STEAMWORKS_NET을 추가하면 켜진다.</summary>
    public sealed class SteamAchievementRepository : IAchievementRepository {
        public bool IsUnlocked(string id) {
            return Steamworks.SteamUserStats.GetAchievement(id, out bool done) && done;
        }

        public void Unlock(string id) {
            if (IsUnlocked(id)) {
                return;
            }
            Steamworks.SteamUserStats.SetAchievement(id);
            Steamworks.SteamUserStats.StoreStats();
        }
    }
#endif
}
