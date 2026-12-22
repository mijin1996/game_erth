namespace Erth.Domain.Model {
    /// <summary>AI 동료(하루): 이야기에서 만났는지, 지금 쉬게 했는지.</summary>
    public sealed record CompanionState(bool Joined, bool Resting) {
        public static readonly CompanionState None = new CompanionState(false, false);

        public bool IsActive => Joined && !Resting;

        public CompanionState Join() {
            return new CompanionState(true, false);
        }

        public CompanionState Toggle() {
            return Joined ? this with { Resting = !Resting } : this;
        }
    }
}
