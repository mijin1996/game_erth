using System.IO;
using Erth.Data.Dto;
using Erth.Domain.Common;
using Erth.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Tools {
    // 데이터 편집기가 erth-data.json 을 읽고 · 검사하고 · 다시 쓰는 규칙 (창 화면과 분리된 부분)
    public class GameDataDocumentTests {
        private static GameDataDto Ok(Result<GameDataDto, string> r) {
            Assert.IsInstanceOf<Result<GameDataDto, string>.Success>(r);
            return ((Result<GameDataDto, string>.Success)r).Data;
        }

        private static string Fail(Result<GameDataDto, string> r) {
            Assert.IsInstanceOf<Result<GameDataDto, string>.Failure>(r);
            return ((Result<GameDataDto, string>.Failure)r).Error;
        }

        [Test]
        public void RealDataFile_SaveAndReadAgain_KeepsEveryValue() {
            // Arrange: 지금 게임이 쓰는 데이터 파일
            string json = File.ReadAllText(GameDataDocument.DataPath);
            // Act: 편집기가 읽고 → 저장 글자로 만들고 → 다시 읽음
            var first = Ok(GameDataDocument.Parse(json));
            var again = Ok(GameDataDocument.Parse(GameDataDocument.ToJson(first)));
            // Assert: 값이 하나도 빠지거나 바뀌지 않음
            Assert.AreEqual(JsonUtility.ToJson(first), JsonUtility.ToJson(again));
        }

        [Test]
        public void BrokenJson_ReturnsReadableReason() {
            // Act
            string reason = Fail(GameDataDocument.Parse("{ 깨진 파일"));
            // Assert: 사람이 읽을 수 있는 이유
            StringAssert.Contains("JSON", reason);
        }

        [Test]
        public void EmptyWeapons_IsRejectedBeforeSaving() {
            // Arrange: 무기를 모두 지운 데이터
            var dto = Ok(GameDataDocument.Parse(File.ReadAllText(GameDataDocument.DataPath)));
            dto.weapons = new WeaponDto[0];
            // Act
            string reason = Fail(GameDataDocument.Parse(GameDataDocument.ToJson(dto)));
            // Assert: 어떤 항목이 문제인지 알려 줌
            StringAssert.Contains("weapons", reason);
        }
    }
}
