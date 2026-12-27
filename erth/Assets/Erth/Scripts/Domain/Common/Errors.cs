namespace Erth.Domain.Common {
    /// <summary>Repository가 내는 데이터 실패: 설정 파일.</summary>
    public enum ConfigError {
        NotFound,
        InvalidJson,
        MissingSection
    }

    public sealed record ConfigFailure(ConfigError Kind, string Detail) {
        public override string ToString() {
            return Kind switch {
                ConfigError.NotFound => $"데이터 파일을 찾지 못했어요 ({Detail})",
                ConfigError.InvalidJson => $"JSON 형식이 올바르지 않아요 ({Detail})",
                ConfigError.MissingSection => $"'{Detail}' 항목이 없거나 비어 있어요",
                _ => Detail
            };
        }
    }

    /// <summary>Repository가 내는 데이터 실패: 저장 파일.</summary>
    public enum SaveError {
        NotFound,
        Corrupt,
        WriteFailed
    }

    /// <summary>Service가 내는 비즈니스 규칙 실패: 지갑.</summary>
    public enum WalletError {
        NotEnough
    }

    /// <summary>Service가 내는 비즈니스 규칙 실패: 건설.</summary>
    public enum BuildError {
        OutOfVillage,
        Overlap,
        AlreadyBuilt,
        NotEnough,
        MaxLevel,
        Unknown
    }

    /// <summary>Service가 내는 비즈니스 규칙 실패: 하루 사건 보상.</summary>
    public enum DailyEventError {
        NotToday,
        AlreadyClaimed
    }

    /// <summary>Service가 내는 비즈니스 규칙 실패: 목표 갈래.</summary>
    public enum BranchError {
        Locked,
        Unknown
    }

    /// <summary>Service가 내는 비즈니스 규칙 실패: 마법.</summary>
    public enum MagicError {
        NotLearned,
        NotEnoughMana,
        Cooldown
    }

    public enum NeighborError { AlreadyGifted, NoReward }
}
