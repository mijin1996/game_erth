using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests {
    /// <summary>테스트용 설정: 실제 앱과 같은 경로(DataSource → Mapper → Repository)로 공유 JSON을 읽는다.</summary>
    internal static class TestConfig {
        private static GameConfig cached;

        public static GameConfig Load() {
            if (cached != null) {
                return cached;
            }
            var result = new GameConfigRepository(new ResourcesConfigDataSource()).Load();
            if (result is Result<GameConfig, ConfigFailure>.Success ok) {
                cached = ok.Data;
                return cached;
            }
            Assert.Fail("공유 JSON을 읽지 못했어요: " + ((Result<GameConfig, ConfigFailure>.Failure)result).Error);
            return null;
        }
    }
}
