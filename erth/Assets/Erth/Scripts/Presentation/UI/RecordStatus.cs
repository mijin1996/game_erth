using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>기록 창에 올리는 동굴 · 야간 재료 · 강화 글. 규칙은 Domain 이 정하고 여기서는 글만 만든다.</summary>
    public static class RecordStatus {
        public const string CaveTitle = "틈새 동굴";
        public const string CaveLockedLine = "이야기책 1권을 끝내면 열려요";
        public const string ForgeNone = "아직 강화한 무기가 없어요 — 대장간에서 골드 · 돌 · 야간 재료로 올려요";
        private static readonly string[] Seasons = { "봄", "여름", "가을", "겨울" };

        public readonly struct CaveStatus {
            public readonly string Title, Line;
            public readonly bool IsLocked;

            public CaveStatus(string title, string line, bool isLocked) {
                Title = title;
                Line = line;
                IsLocked = isLocked;
            }
        }

        public static CaveStatus Cave(bool isOpen, CaveRecord log, int runRooms) {
            if (!isOpen) {
                return new CaveStatus(CaveTitle, CaveLockedLine, true);
            }
            return new CaveStatus(CaveTitle, $"최고 {log.BestRooms}/{runRooms}방 · 클리어 {log.Clears}회", false);
        }

        /// <summary>대장간 앞 키 안내 — (누를 일, 드는 값). 주문 중이거나 더 올릴 수 없으면 그 사정만.</summary>
        public static (string, string) ForgePrompt(string name, int level, bool hasOrder, int haveRare) {
            if (hasOrder) {
                return ("강화 중", "내일 아침 완성");
            }
            int next = level + 1;
            if (next > ForgeService.MaxLevel) {
                return ($"{name} 최대 +{ForgeService.MaxLevel}", "");
            }
            var cost = ForgeService.CostFor(next);
            string rare = cost.Rare > 0 ? $" · 야간 재료 {cost.Rare}(가진 {haveRare})" : "";
            return ($"{name} +{next} 강화", $"골드 {cost.Gold} · 돌 {cost.Stone}{rare}");
        }

        /// <summary>화면 무기 칸의 이름 — 강화한 무기는 "검 +3".</summary>
        public static string WeaponLabel(string name, int level) => level > 0 ? $"{name} +{level}" : name;

        /// <summary>야간 재료 네 종류의 개수 한 줄.</summary>
        public static string Materials(ForgeState forge) {
            var parts = new List<string>();
            for (int i = 0; i < ForgeState.MaterialKinds; i++) {
                parts.Add($"{SeasonMonsterService.MaterialName(i)} {forge.MaterialCount(i)}");
            }
            return string.Join(" · ", parts);
        }

        /// <summary>강화한 무기만 "검 +3 · 활 +10", 주문한 무기가 있으면 내일 완성 안내를 덧붙인다.</summary>
        public static string Forge(ForgeState forge, IReadOnlyList<string> weaponNames) {
            var parts = new List<string>();
            for (int i = 0; i < ForgeState.WeaponSlots && i < weaponNames.Count; i++) {
                if (forge.LevelOf(i) > 0) {
                    parts.Add($"{weaponNames[i]} +{forge.LevelOf(i)}");
                }
            }
            string line = parts.Count == 0 ? ForgeNone : string.Join(" · ", parts);
            if (forge.HasOrder && forge.Pending < weaponNames.Count) {
                line += $"\n강화 중: {weaponNames[forge.Pending]} +{forge.LevelOf(forge.Pending) + 1} (내일 아침 완성)";
            }
            return line;
        }
    }
}
