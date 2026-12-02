using System;
using Erth.Data.DataSource;
using Erth.Data.Dto;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// 데이터 편집기의 읽기 · 검사 · 저장 글자 만들기 (창 화면과 분리해 테스트할 수 있게).
    /// 검사는 게임과 같은 GameConfigRepository 를 써서, 편집기에서 통과하면 게임에서도 읽힌다.
    /// </summary>
    public static class GameDataDocument {
        public const string DataPath = SetupPaths.Root + "/Resources/erth-data.json";

        /// <summary>JSON 글자 → DTO. 게임이 못 읽는 데이터면 이유를 돌려준다.</summary>
        public static Result<GameDataDto, string> Parse(string json) {
            var check = new GameConfigRepository(new TextConfigDataSource(json)).Load();
            if (check is Result<GameConfig, ConfigFailure>.Failure failure) {
                return Result<GameDataDto, string>.Fail(failure.Error.ToString());
            }
            try {
                return Result<GameDataDto, string>.Ok(JsonUtility.FromJson<GameDataDto>(json));
            } catch (ArgumentException e) {
                // 검사를 통과했으면 여기 오지 않지만, 편집기가 멈추지 않게 이유로 돌려줌
                return Result<GameDataDto, string>.Fail("JSON 형식이 올바르지 않아요 (" + e.Message + ")");
            }
        }

        /// <summary>DTO → 사람이 읽기 좋은 JSON 글자 (줄바꿈 · 들여쓰기).</summary>
        public static string ToJson(GameDataDto dto) {
            return JsonUtility.ToJson(dto, true);
        }
    }
}
