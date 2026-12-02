using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Repository {
    /// <summary>게임 설정을 어디서 읽는지 숨기는 창구 (DIP: Domain이 정의하고 Data가 구현).</summary>
    public interface IGameConfigRepository {
        Result<GameConfig, ConfigFailure> Load();
    }
}
