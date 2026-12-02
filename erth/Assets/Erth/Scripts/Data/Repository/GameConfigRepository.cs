using System;
using Erth.Data.DataSource;
using Erth.Data.Dto;
using Erth.Data.Mapper;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using UnityEngine;

namespace Erth.Data.Repository {
    /// <summary>
    /// DataSource(원문) → JSON 파싱(DTO) → 검사 → Mapper(도메인 모델) → 메모리 캐시.
    /// 실패는 예외 대신 Result로 돌려준다.
    /// </summary>
    public sealed class GameConfigRepository : IGameConfigRepository {
        private readonly IConfigDataSource source;
        private GameConfig cache;

        public GameConfigRepository(IConfigDataSource source) {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public Result<GameConfig, ConfigFailure> Load() {
            if (cache != null) {
                return Result<GameConfig, ConfigFailure>.Ok(cache);
            }
            var raw = source.ReadJson();
            if (raw is not Result<string, DataError>.Success text) {
                return Fail(ConfigError.NotFound, "Resources/erth-data.json");
            }
            GameDataDto dto;
            try {
                dto = JsonUtility.FromJson<GameDataDto>(text.Data);
            } catch (ArgumentException e) {
                return Fail(ConfigError.InvalidJson, e.Message);
            }
            string missing = dto.MissingSection();
            if (missing != null) {
                return Fail(ConfigError.MissingSection, missing);
            }
            cache = dto.ToModel();
            return Result<GameConfig, ConfigFailure>.Ok(cache);
        }

        private static Result<GameConfig, ConfigFailure> Fail(ConfigError kind, string detail) {
            return Result<GameConfig, ConfigFailure>.Fail(new ConfigFailure(kind, detail));
        }
    }
}
