using Erth.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 메뉴 카드 모양 — 평면 색 바탕 + 왼쪽 아이콘 자리 + 이름 한 줄.
    /// 고른 카드는 금색 테두리와 살짝 커지고, 못 쓰는 카드는 어둡다. 아이콘 그림(ui_card_이름)이 없으면 색 조각이 대신한다.
    /// </summary>
    public sealed class CardButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler {
        public const float SelectedScale = 1.04f;
        public const int NameSize = 12;
        private const float IconSize = 16f;
        private const float IconInset = 8f;
        private const float EdgeWidth = 2f;
        private static readonly Color Back = new Color(0.17f, 0.19f, 0.31f, 1f);
        private static readonly Color FrameColor = new Color(1f, 0.82f, 0.25f, 1f);

        private RectTransform frame;

        /// <summary>버튼을 카드 모양으로 바꾼다. 여러 번 불러도 한 번만 만든다.</summary>
        public static CardButton Apply(Button button, string iconKey, Color chip) {
            var card = button.GetComponent<CardButton>();
            if (card != null) {
                return card;
            }
            card = button.gameObject.AddComponent<CardButton>();
            card.Build(button, iconKey, chip);
            return card;
        }

        private void Build(Button button, string iconKey, Color chip) {
            var back = button.GetComponent<Image>();   // 씬에 놓인 버튼은 targetGraphic 이 비어 있을 수 있다
            if (back != null) {
                back.color = Back;
            }
            var shadow = button.GetComponent<Shadow>();
            if (shadow != null) {
                shadow.enabled = false;
            }
            var rect = (RectTransform)button.transform;
            frame = UiKit.Stretch(rect, "Select Frame");
            // 부모 그림 위에 그려지므로 가장자리만 네 줄로 (안쪽은 비워 둔다)
            AddEdge(frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -EdgeWidth), Vector2.zero);
            AddEdge(frame, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, EdgeWidth));
            AddEdge(frame, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(EdgeWidth, 0f));
            AddEdge(frame, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-EdgeWidth, 0f), Vector2.zero);
            frame.SetAsFirstSibling();
            frame.gameObject.SetActive(false);

            var sprite = SpriteStore.Find("ui_card_" + iconKey);
            var icon = UiKit.Picture(rect, "Card Icon", new Vector2(0f, 0.5f), new Vector2(IconInset + IconSize * 0.5f, 0f), new Vector2(IconSize, IconSize), sprite);
            if (sprite == null) {
                icon.color = chip;   // 그림이 오기 전까지 색 조각
                icon.sprite = WorldArt.Pixel();
                icon.rectTransform.sizeDelta = new Vector2(8f, 8f);
            }
            var label = button.GetComponentInChildren<Text>();
            if (label != null) {
                label.fontSize = NameSize;
                label.color = UiKit.Paper;
                label.alignment = TextAnchor.MiddleLeft;
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = new Vector2(IconInset + IconSize + 10f, 0f);
                lr.offsetMax = new Vector2(-4f, 0f);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        private static void AddEdge(RectTransform parent, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax) {
            var edge = UiKit.Fill(parent, "Edge", FrameColor);
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = min;
            edge.rectTransform.anchorMax = max;
            edge.rectTransform.offsetMin = offMin;
            edge.rectTransform.offsetMax = offMax;
        }

        public void OnSelect(BaseEventData e) {
            SetSelected(true);
        }

        public void OnDeselect(BaseEventData e) {
            SetSelected(false);
        }

        public void OnPointerEnter(PointerEventData e) {
            var button = GetComponent<Button>();
            if (button != null && button.interactable) {
                UiKit.Select(button);
            }
        }

        private void OnDisable() {
            SetSelected(false);
        }

        public void SetSelected(bool on) {
            if (frame != null) {
                frame.gameObject.SetActive(on);
            }
            transform.localScale = on ? Vector3.one * SelectedScale : Vector3.one;
        }
    }
}
