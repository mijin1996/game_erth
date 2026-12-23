using System;

namespace Erth.Domain.Model {
    /// <summary>
    /// 마을에 놓인 건물 (엔티티). 레벨은 스스로 지킨다: 1 이상, 최대 레벨 이하 (캡슐화 = 불변식 수호).
    /// </summary>
    public sealed class PlacedBuilding {
        public string Id { get; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Level { get; private set; }
        public int MaxLevel { get; }

        public PlacedBuilding(string id, int x, int y, int level, int maxLevel, bool isDamaged = false) {
            if (string.IsNullOrEmpty(id)) {
                throw new ArgumentException("건물 id가 비어 있어요.", nameof(id));
            }
            Id = id;
            X = x;
            Y = y;
            MaxLevel = Math.Max(1, maxLevel);
            Level = Math.Max(1, Math.Min(level, MaxLevel));
            IsDamaged = isDamaged;
        }

        public bool IsDamaged { get; private set; }

        public bool CanUpgrade => Level < MaxLevel;

        public void MoveTo(int x, int y) {
            X = x;
            Y = y;
        }

        public void Damage() {
            IsDamaged = true;
        }

        public void Repair() {
            IsDamaged = false;
        }

        public void Upgrade() {
            if (!CanUpgrade) {
                throw new InvalidOperationException($"{Id}은(는) 이미 최대 레벨이에요.");
            }
            Level++;
        }

        public PlacedBuildingState ToState() {
            return new PlacedBuildingState(Id, X, Y, Level, IsDamaged);
        }
    }
}
