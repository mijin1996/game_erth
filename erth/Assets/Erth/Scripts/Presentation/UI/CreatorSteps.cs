using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.UI {
    /// <summary>캐릭터 만들기 한 단계: 제목 · 안내 한 줄 · 고를 부위들 (이름 단계는 부위 없음).</summary>
    public sealed class CreatorStep {
        public readonly string Title;
        public readonly string Hint;
        public readonly IReadOnlyList<(LookPart part, string label)> Parts;
        public bool IsName => Parts.Count == 0;

        public CreatorStep(string title, string hint, params (LookPart, string)[] parts) {
            Title = title;
            Hint = hint;
            Parts = parts;
        }
    }

    /// <summary>9가지 외형을 6단계로 묶은 순서 (한 화면에 너무 많지 않게). 모든 부위가 한 번씩만 나온다.</summary>
    public static class CreatorSteps {
        public static readonly IReadOnlyList<CreatorStep> All = new[] {
            new CreatorStep("피부", "마음에 드는 피부색을 골라요", (LookPart.Skin, "피부색")),
            new CreatorStep("머리", "머리 모양과 색", (LookPart.Hair, "모양"), (LookPart.HairColor, "색")),
            new CreatorStep("눈", "눈매를 골라요", (LookPart.Eyes, "눈")),
            new CreatorStep("옷", "상의 · 색 · 하의", (LookPart.Top, "상의"), (LookPart.TopColor, "색"), (LookPart.Bottom, "하의")),
            new CreatorStep("꾸미기", "모자와 소품", (LookPart.Hat, "모자"), (LookPart.Accessory, "소품")),
            new CreatorStep("이름", "불릴 이름과 마을 이름 (8자까지, 비우면 '나' · '○○의 마을')"),
        };

        /// <summary>색으로 고르는 부위 (동그란 색 견본), 나머지는 이름 칩.</summary>
        public static bool IsColor(LookPart part) {
            return part == LookPart.Skin || part == LookPart.HairColor || part == LookPart.TopColor;
        }

        /// <summary>부위의 색 목록 (색 부위가 아니면 null).</summary>
        public static IReadOnlyList<string> Colors(LookPart part, LookSpec spec) {
            switch (part) {
                case LookPart.Skin: return spec.Skins;
                case LookPart.HairColor: return spec.HairColors;
                case LookPart.TopColor: return spec.TopColors;
                default: return null;
            }
        }

        /// <summary>칩에 쓸 이름 (데이터에 없으면 번호).</summary>
        public static string NameOf(LookPart part, int index, LookSpec spec) {
            IReadOnlyList<string> names = part switch {
                LookPart.Hair => spec.HairStyles,
                LookPart.Eyes => spec.Eyes,
                LookPart.Top => spec.Tops,
                LookPart.Bottom => spec.Bottoms,
                LookPart.Hat => spec.Hats,
                LookPart.Accessory => spec.Accessories,
                _ => null
            };
            return names != null && index < names.Count && !string.IsNullOrEmpty(names[index]) ? names[index] : (index + 1).ToString();
        }
    }
}
