using System;

namespace Erth.Domain.Model {
    /// <summary>
    /// 옷장에서 산(가진) 외모 목록 (불변). 부위마다 번호를 비트로 기억한다 (번호 0 = 기본 모습은 항상 가짐).
    /// 저장은 부위 순서대로 long 배열.
    /// </summary>
    public sealed record OwnedLooks {
        public const int MaxIndex = 63;
        private static readonly int PartCount = Enum.GetValues(typeof(LookPart)).Length;
        private readonly long[] masks;

        public static OwnedLooks Default { get; } = new OwnedLooks(NewMasks());

        private OwnedLooks(long[] masks) {
            this.masks = masks;
        }

        private static long[] NewMasks() {
            var m = new long[PartCount];
            for (int i = 0; i < m.Length; i++) {
                m[i] = 1L;
            }
            return m;
        }

        public bool Has(LookPart part, int index) {
            return index >= 0 && index <= MaxIndex && (masks[(int)part] & (1L << index)) != 0;
        }

        public OwnedLooks With(LookPart part, int index) {
            if (index < 0 || index > MaxIndex) {
                return this;
            }
            var m = (long[])masks.Clone();
            m[(int)part] |= 1L << index;
            return new OwnedLooks(m);
        }

        /// <summary>입고 있는 모습의 모든 부위를 가진 것으로 더한다 (옛 저장 · 이야기 보상 대비).</summary>
        public OwnedLooks WithLook(Look look) {
            var result = this;
            foreach (LookPart part in Enum.GetValues(typeof(LookPart))) {
                result = result.With(part, look.Get(part));
            }
            return result;
        }

        public long[] ToArray() {
            return (long[])masks.Clone();
        }

        /// <summary>저장에서 읽는다. 비었거나 길이가 안 맞으면 기본만 가진 것으로 본다. 기본 모습은 항상 가진다.</summary>
        public static OwnedLooks FromArray(long[] a) {
            if (a == null || a.Length != PartCount) {
                return Default;
            }
            var m = (long[])a.Clone();
            for (int i = 0; i < m.Length; i++) {
                m[i] |= 1L;
            }
            return new OwnedLooks(m);
        }
    }
}
