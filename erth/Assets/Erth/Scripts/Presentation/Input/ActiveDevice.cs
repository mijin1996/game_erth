namespace Erth.Input {
    public enum InputKind {
        Keyboard,
        Gamepad,
        Touch
    }

    /// <summary>마지막에 쓴 장치 (조작 안내 글자가 따라간다). 마우스는 키보드에 넣는다.</summary>
    public static class ActiveDevice {
        public static InputKind Kind { get; private set; } = InputKind.Keyboard;

        public static void Use(InputKind kind) {
            Kind = kind;
        }
    }
}
