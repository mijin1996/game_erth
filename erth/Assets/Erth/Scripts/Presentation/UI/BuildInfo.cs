using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.UI {
    /// <summary>건물 칸을 눌렀을 때 작은 창에 채울 내용 (화면 없이 계산만).</summary>
    public sealed class BuildInfo {
        public string Name = "";
        public string Desc = "";
        public string Stage = "";      // 지은 건물이면 지금 단계 → 다음 단계 효과
        public string Cost = "";       // 필요한 재료 (모자란 것만 빨간 글자 + 보유량)
        public string Status = "";     // 지을 수 있어요 · 재료가 부족해요 · 최대 단계예요
        public string Action = "";     // 창 안 작은 버튼 글자 (비면 버튼 없음)
        public bool CanAct;

        public static BuildInfo Of(BuildingSpec spec, int level, int count, Func<string, int> have) {
            var info = new BuildInfo { Name = spec.Name, Desc = spec.Desc };
            bool isBuilt = spec.IsDeco ? count > 0 : level > 0;
            if (!spec.IsDeco && level >= spec.MaxLevel) {
                info.Stage = $"지금 Lv{level} · 최대 단계예요";
                info.Status = "최대 단계예요";
                return info;
            }
            if (spec.IsDeco) {
                info.Stage = isBuilt ? $"지금 {count}개 놓았어요" : "";
            } else if (isBuilt) {
                info.Stage = $"지금 Lv{level} → 다음 Lv{level + 1} · {spec.Desc}";
            }
            var cost = spec.CostAt(spec.IsDeco ? 0 : level);
            var parts = new List<string>();
            bool enough = true;
            foreach (var c in cost) {
                int owned = have(c.Res);
                string text = $"{ResName(c.Res)} {c.Amount}";
                if (owned < c.Amount) {
                    enough = false;
                    text = $"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.Bad)}>{text} (보유 {owned})</color>";
                }
                parts.Add(text);
            }
            info.Cost = string.Join(" · ", parts);
            info.CanAct = enough;
            bool upgrade = !spec.IsDeco && isBuilt;
            info.Status = enough ? (upgrade ? "강화할 수 있어요" : "지을 수 있어요") : "재료가 부족해요";
            info.Action = upgrade ? "강화" : "짓기";
            return info;
        }

        public static string ResName(string res) {
            return res == "wood" ? "나무" : res == "stone" ? "돌" : res == "gold" ? "골드" : res;
        }
    }
}
