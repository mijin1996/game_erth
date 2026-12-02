using System;

namespace Erth.Domain.Model {
    public enum LookPart {
        Skin,
        Hair,
        HairColor,
        Eyes,
        Top,
        TopColor,
        Bottom,
        Hat,
        Accessory
    }

    /// <summary>
    /// 캐릭터 외형 선택값 (불변 record → 값 기반 동등성).
    /// 색 개수는 데이터(LookSpec), 모양 개수는 그림이 있는 만큼(상수).
    /// </summary>
    public sealed record Look(int Skin, int Hair, int HairColor, int Eyes, int Top, int TopColor, int Bottom, int Hat, int Accessory) {
        public const int HairStyles = 4;
        public const int EyeStyles = 3;
        public const int TopStyles = 3;
        public const int BottomStyles = 3;
        public const int HatStyles = 5;
        public const int AccessoryStyles = 4;
        public const int PartCount = 9;

        public static Look Default { get; } = new Look(0, 0, 0, 0, 0, 0, 0, 0, 0);

        public static Look Haru { get; } = new Look(1, 3, 1, 2, 1, 1, 1, 0, 1);

        public static int CountOf(LookPart part, LookSpec spec) {
            return part switch {
                LookPart.Skin => spec.Skins.Count,
                LookPart.Hair => HairStyles,
                LookPart.HairColor => spec.HairColors.Count,
                LookPart.Eyes => EyeStyles,
                LookPart.Top => TopStyles,
                LookPart.TopColor => spec.TopColors.Count,
                LookPart.Bottom => BottomStyles,
                LookPart.Hat => HatStyles,
                LookPart.Accessory => AccessoryStyles,
                _ => 1
            };
        }

        public int Get(LookPart part) {
            return ToArray()[(int)part];
        }

        /// <summary>한 부위만 바꾼 새 외형 (원본은 그대로).</summary>
        public Look With(LookPart part, int value) {
            var a = ToArray();
            a[(int)part] = value;
            return FromArray(a);
        }

        /// <summary>한 부위를 앞/뒤로 넘긴 새 외형 (끝에서 처음으로 돈다).</summary>
        public Look Step(LookPart part, int delta, LookSpec spec) {
            int n = Math.Max(1, CountOf(part, spec));
            return With(part, ((Get(part) + delta) % n + n) % n);
        }

        public int[] ToArray() {
            return new[] { Skin, Hair, HairColor, Eyes, Top, TopColor, Bottom, Hat, Accessory };
        }

        public static Look FromArray(int[] a) {
            int At(int i) => a != null && i < a.Length ? a[i] : 0;
            return new Look(At(0), At(1), At(2), At(3), At(4), At(5), At(6), At(7), At(8));
        }

        public Look Clamped(LookSpec spec) {
            var a = ToArray();
            for (int i = 0; i < PartCount; i++) {
                a[i] = Math.Max(0, Math.Min(a[i], Math.Max(1, CountOf((LookPart)i, spec)) - 1));
            }
            return FromArray(a);
        }
    }
}
