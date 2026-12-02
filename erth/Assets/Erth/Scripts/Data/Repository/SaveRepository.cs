using System;
using System.IO;
using Erth.Data.DataSource;
using Erth.Data.Dto;
using Erth.Data.Mapper;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using UnityEngine;

namespace Erth.Data.Repository {
    /// <summary>저장 상태를 JSON으로 바꿔 DataSource에 맡긴다. 어디에 저장되는지는 DataSource만 안다.</summary>
    public sealed class SaveRepository : ISaveRepository {
        private readonly ISaveDataSource source;

        public SaveRepository(ISaveDataSource source) {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public bool Exists => source.Exists;

        public Result<SaveState, SaveError> Load() {
            string text = source.Read();
            if (text == null) {
                return Result<SaveState, SaveError>.Fail(SaveError.NotFound);
            }
            SaveDto dto;
            try {
                dto = JsonUtility.FromJson<SaveDto>(text);
            } catch (ArgumentException) {
                return Result<SaveState, SaveError>.Fail(SaveError.Corrupt);
            }
            if (!dto.IsSupported()) {
                return Result<SaveState, SaveError>.Fail(SaveError.Corrupt);
            }
            return Result<SaveState, SaveError>.Ok(dto.ToModel());
        }

        public Result<Unit, SaveError> Save(SaveState state) {
            try {
                source.Write(JsonUtility.ToJson(state.ToDto(), true));
                return Result<Unit, SaveError>.Ok(Unit.Value);
            } catch (IOException e) {
                Debug.LogWarning("[erth] 저장 실패: " + e.Message);
                return Result<Unit, SaveError>.Fail(SaveError.WriteFailed);
            }
        }
    }
}
