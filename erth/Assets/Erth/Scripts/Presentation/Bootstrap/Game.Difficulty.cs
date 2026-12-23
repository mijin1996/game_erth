using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    public partial class Game {
        /// <summary>새 게임에서 고르고 설정에서 바꾼다. 저장에 남는다.</summary>
        public DifficultyId Difficulty { get; private set; }

        public DifficultySpec DifficultyRule => DifficultyService.Find(Data.Difficulties, Difficulty);

        /// <summary>쓰러졌다가 마을에서 일어날 때 잃는 골드 비율.</summary>
        public float GoldLossFraction => DifficultyService.GoldLoss(DifficultyRule, Data.Rules.RespawnGoldLoss);

        public void ChangeDifficulty() {
            Difficulty = DifficultyService.Next(Data.Difficulties, Difficulty);
            Save();
        }
    }
}
