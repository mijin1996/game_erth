using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>상점 · 진열대에 팔 물건이 없을 때 가운데에 놓는 안내 카드 한 장 (큰 빈칸 대신).</summary>
    public static class EmptyCard {
        public const string Name = "Empty Card";
        private static readonly Vector2 Size = new Vector2(280f, 64f);
        private static readonly Color Back = new Color(0.17f, 0.19f, 0.31f, 1f);

        public static string TitleFor(bool isDori) {
            return "팔 것이 없어요";
        }

        public static string HintFor(bool isDori) {
            return isDori ? "밭에서 거두거나 요리해 오세요" : "물건을 모으면 여기에 진열할 수 있어요";
        }

        /// <summary>있으면 쓰고 없을 때만 만든다. visible 이 false 면 숨긴다 (처음부터 안 보이면 만들지 않는다).</summary>
        public static void Show(Transform root, bool visible, string title, string hint) {
            var found = root.Find(Name);
            if (found == null && !visible) {
                return;
            }
            if (found == null) {
                found = Create(root);
            }
            found.gameObject.SetActive(visible);
            if (visible) {
                var texts = found.GetComponentsInChildren<Text>(true);
                texts[0].text = title;
                texts[1].text = hint;
            }
        }

        private static Transform Create(Transform root) {
            var card = UiKit.Box(root, Name, new Vector2(0.5f, 0.5f), Vector2.zero, Size, Back);
            card.raycastTarget = false;
            var title = UiKit.Label(card.transform, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(Size.x - 16f, 22f), 14, TextAnchor.MiddleCenter, UiKit.Paper, "");
            title.raycastTarget = false;
            UiKit.SetOutline(title, false);
            var hint = UiKit.Label(card.transform, "Hint", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(Size.x - 16f, 18f), 10, TextAnchor.MiddleCenter, new Color(0.58f, 0.69f, 0.76f, 1f), "");
            hint.raycastTarget = false;
            UiKit.SetOutline(hint, false);
            return card.transform;
        }
    }
}
