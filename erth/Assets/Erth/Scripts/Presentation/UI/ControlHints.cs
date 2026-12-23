using Erth.Input;

namespace Erth.UI {
    /// <summary>안내 문장에 넣을 버튼 이름 — 마지막에 쓴 장치를 따른다.</summary>
    public static class ControlHints {
        public static string Pad(GuideAction action) {
            switch (action) {
                case GuideAction.Move: return "왼쪽 스틱";
                case GuideAction.Attack: return "X";
                case GuideAction.Jump: return "A";
                case GuideAction.Roll: return "B";
                case GuideAction.Magic: return "RT";
                case GuideAction.Element: return "LB";
                case GuideAction.Weapon: return "Y";
                case GuideAction.Build: return "Select";
                default: return "";
            }
        }

        /// <summary>문장 속 이름: 터치는 화면 버튼 글자, 패드 · 키보드는 버튼 · 키 이름.</summary>
        public static string Name(GuideAction action, bool isTouch, string key, string touch) {
            if (isTouch) {
                return touch;
            }
            return ActiveDevice.Kind == InputKind.Gamepad ? Pad(action) : key;
        }
    }
}
