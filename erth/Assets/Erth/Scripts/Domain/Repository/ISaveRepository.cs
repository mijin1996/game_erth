using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Repository {
    /// <summary>저장·불러오기 창구. 파일인지 서버인지 호출자는 모른다.</summary>
    public interface ISaveRepository {
        bool Exists { get; }

        Result<SaveState, SaveError> Load();

        Result<Unit, SaveError> Save(SaveState state);
    }
}
