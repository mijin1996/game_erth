using Erth.Domain.Common;
using UnityEngine;

namespace Erth.Data.DataSource {
    /// <summary>DataSource가 내는 날것의 실패 (비즈니스를 모른다).</summary>
    public enum DataError {
        NotFound,
        Unreadable
    }

    /// <summary>설정 JSON 원문을 가져오는 최하단 계층 (개념편 5.2 (1)).</summary>
    public interface IConfigDataSource {
        Result<string, DataError> ReadJson();
    }

    /// <summary>Unity Resources 폴더의 TextAsset에서 읽는다 (실제 게임).</summary>
    public sealed class ResourcesConfigDataSource : IConfigDataSource {
        public const string DefaultName = "erth-data";

        private readonly string resourceName;

        public ResourcesConfigDataSource(string resourceName = DefaultName) {
            this.resourceName = resourceName;
        }

        public Result<string, DataError> ReadJson() {
            var asset = Resources.Load<TextAsset>(resourceName);
            if (asset == null) {
                return Result<string, DataError>.Fail(DataError.NotFound);
            }
            return Result<string, DataError>.Ok(asset.text);
        }
    }

    /// <summary>문자열을 그대로 돌려준다 (테스트·웹 에디터에서 붙여넣은 JSON).</summary>
    public sealed class TextConfigDataSource : IConfigDataSource {
        private readonly string json;

        public TextConfigDataSource(string json) {
            this.json = json;
        }

        public Result<string, DataError> ReadJson() {
            return json == null ? Result<string, DataError>.Fail(DataError.NotFound) : Result<string, DataError>.Ok(json);
        }
    }
}
