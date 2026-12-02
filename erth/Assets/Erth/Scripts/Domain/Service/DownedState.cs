using System;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum DownedEvent {
        None,
        Revived,
        BledOut
    }

    /// <summary>쓰러짐 → 동료 부활 또는 버티기 시간 종료(마을 귀환).</summary>
    public sealed class DownedState {
        private readonly RulesSpec rules;

        public bool IsDown { get; private set; }
        public float BleedLeft { get; private set; }
        public float ReviveProgress { get; private set; }

        public DownedState(RulesSpec rules) {
            this.rules = rules;
        }

        public float BleedRatio => rules.BleedSeconds <= 0f ? 0f : BleedLeft / rules.BleedSeconds;
        public float ReviveRatio => rules.ReviveSeconds <= 0f ? 0f : ReviveProgress / rules.ReviveSeconds;

        public void GoDown() {
            IsDown = true;
            BleedLeft = rules.BleedSeconds;
            ReviveProgress = 0f;
        }

        public void Clear() {
            IsDown = false;
            ReviveProgress = 0f;
        }

        public DownedEvent Tick(float dt, bool partnerNear) {
            if (!IsDown) {
                return DownedEvent.None;
            }
            if (partnerNear) {
                ReviveProgress += dt;
                if (ReviveProgress >= rules.ReviveSeconds - 1e-4f) {
                    Clear();
                    return DownedEvent.Revived;
                }
                return DownedEvent.None;
            }
            ReviveProgress = Math.Max(0f, ReviveProgress - dt);
            BleedLeft -= dt;
            if (BleedLeft <= 1e-4f) {
                Clear();
                return DownedEvent.BledOut;
            }
            return DownedEvent.None;
        }
    }
}
