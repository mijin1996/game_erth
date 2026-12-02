using Erth.Domain.Model;

namespace Erth.Domain.Repository {
    /// <summary>설정 창구. 없으면 기본값을 돌려준다 (설정이 없는 건 실패가 아니다).</summary>
    public interface ISettingsRepository {
        GameSettings Load();

        void Save(GameSettings settings);
    }
}
