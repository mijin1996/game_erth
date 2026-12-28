using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>건물 칸을 누르면 막대 위에 뜨는 작은 창. 조각은 씬에 놓이고 코드는 내용만 채운다.</summary>
    public sealed class BuildPopup : MonoBehaviour {
        public const string ObjectName = "Info Popup";
        public const float Width = 230f, Height = 92f;

        public RectTransform box;
        public Image icon;
        public Text title, desc, stage, cost, status;
        public Button action, close;

        public static BuildPopup Create(Transform parent) {
            var panel = UiKit.Box(parent, ObjectName, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Width, Height), UiKit.Panel);
            var popup = panel.gameObject.AddComponent<BuildPopup>();
            var t = panel.transform;
            popup.box = panel.rectTransform;
            var top = new Vector2(0f, 1f);
            popup.icon = UiKit.Picture(t, "Icon", top, new Vector2(6f, -5f), new Vector2(30f, 24f), null);
            popup.title = UiKit.Label(t, "Title", top, new Vector2(42f, -4f), new Vector2(150f, 14f), UiType.Name, TextAnchor.UpperLeft, UiKit.Gold);
            popup.desc = Wrapped(UiKit.Label(t, "Desc", top, new Vector2(42f, -19f), new Vector2(182f, 24f), UiType.Caption, TextAnchor.UpperLeft, UiKit.Paper));
            popup.stage = UiKit.Label(t, "Stage", top, new Vector2(6f, -45f), new Vector2(218f, 12f), UiType.Caption, TextAnchor.UpperLeft, UiKit.Paper);
            popup.cost = UiKit.Label(t, "Cost", top, new Vector2(6f, -58f), new Vector2(218f, 12f), UiType.Caption, TextAnchor.UpperLeft, UiKit.Paper);
            popup.status = UiKit.Label(t, "Status", top, new Vector2(6f, -73f), new Vector2(160f, 12f), UiType.Caption, TextAnchor.UpperLeft, UiKit.Good);
            popup.action = UiKit.MakeButton(t, "Action", new Vector2(1f, 0f), new Vector2(-6f, 5f), new Vector2(46f, 16f), "짓기", null);
            popup.close = UiKit.MakeButton(t, "Close", Vector2.one, new Vector2(-3f, -3f), new Vector2(14f, 14f), "X", null);
            foreach (var b in new[] { popup.action, popup.close }) {
                b.GetComponentInChildren<Text>().fontSize = UiType.Caption;
                ((RectTransform)b.transform).pivot = b == popup.action ? new Vector2(1f, 0f) : Vector2.one;
            }
            panel.gameObject.SetActive(false);
            return popup;
        }

        private static Text Wrapped(Text t) {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>내용만 채운다 (자리 · 크기는 건드리지 않는다).</summary>
        public void Fill(BuildInfo info, Sprite picture) {
            icon.sprite = picture;
            icon.enabled = picture != null;
            title.text = info.Name;
            desc.text = info.Desc;
            stage.text = info.Stage;
            cost.text = info.Cost;
            status.text = info.Status;
            status.color = info.CanAct ? UiKit.Good : info.Cost.Length == 0 ? UiKit.Paper : UiKit.Bad;
            action.gameObject.SetActive(info.Action.Length > 0);
            action.interactable = info.CanAct;
            if (info.Action.Length > 0) {
                UiKit.SetButtonText(action, info.Action);
            }
        }
    }
}
