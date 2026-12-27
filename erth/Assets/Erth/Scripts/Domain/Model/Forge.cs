using System;
using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>
    /// 대장간 상태 (불변): 야간 재료 4종 개수(계절 번호 순), 무기별 강화 단계(무기 목록 순서), 주문한 무기 번호(없으면 -1).
    /// 주문은 값을 낸 뒤 다음 날 아침에 완성된다.
    /// </summary>
    public sealed record ForgeState {
        public const int MaterialKinds = 4;
        public const int WeaponSlots = 6;
        public const int NoOrder = -1;
        private const int MaxLevel = 10;   // ForgeService.MaxLevel 과 같다 (모델이 서비스를 참조하지 않게 복사)

        public static readonly ForgeState None = new ForgeState(new int[MaterialKinds], new int[WeaponSlots], NoOrder);

        private readonly int[] materials;
        private readonly int[] levels;

        private ForgeState(int[] materials, int[] levels, int pending) {
            this.materials = materials;
            this.levels = levels;
            Pending = pending;
        }

        public int Pending { get; }
        public bool HasOrder => Pending != NoOrder;
        public IReadOnlyList<int> Materials => materials;
        public IReadOnlyList<int> Levels => levels;

        public int TotalMaterials {
            get {
                int sum = 0;
                foreach (var m in materials) {
                    sum += m;
                }
                return sum;
            }
        }

        public int MaterialCount(int kind) => kind >= 0 && kind < MaterialKinds ? materials[kind] : 0;

        public int LevelOf(int weapon) => weapon >= 0 && weapon < WeaponSlots ? levels[weapon] : 0;

        /// <summary>저장값을 범위 안으로 맞춰 복원한다 (음수 · 넘침 · 없는 주문은 버린다).</summary>
        public static ForgeState Restore(IReadOnlyList<int> materials, IReadOnlyList<int> levels, int pending) {
            var m = new int[MaterialKinds];
            var l = new int[WeaponSlots];
            for (int i = 0; i < MaterialKinds && materials != null && i < materials.Count; i++) {
                m[i] = Math.Max(0, materials[i]);
            }
            for (int i = 0; i < WeaponSlots && levels != null && i < levels.Count; i++) {
                l[i] = Math.Min(MaxLevel, Math.Max(0, levels[i]));
            }
            return new ForgeState(m, l, pending >= 0 && pending < WeaponSlots ? pending : NoOrder);
        }

        public ForgeState WithMaterial(int kind, int add) {
            if (kind < 0 || kind >= MaterialKinds) {
                return this;
            }
            var m = (int[])materials.Clone();
            m[kind] = Math.Max(0, m[kind] + add);
            return new ForgeState(m, levels, Pending);
        }

        public ForgeState WithLevel(int weapon, int level) {
            if (weapon < 0 || weapon >= WeaponSlots) {
                return this;
            }
            var l = (int[])levels.Clone();
            l[weapon] = Math.Min(MaxLevel, Math.Max(0, level));
            return new ForgeState(materials, l, Pending);
        }

        public ForgeState WithPending(int weapon) => new ForgeState(materials, levels, weapon >= 0 && weapon < WeaponSlots ? weapon : NoOrder);
    }
}
