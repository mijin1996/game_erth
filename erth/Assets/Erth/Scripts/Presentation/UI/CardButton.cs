using Erth.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 메뉴 카드 모양 — 평면 색 바탕 + 왼쪽 아이콘 자리 + 이름 한 줄.
    /// 고른 카드는 노란 채움 + 어두운 글 + 아래 띠로 바뀌며 살짝 커지고, 못 쓰는 카드는 어둡다. 아이콘 그림(ui_card_이름)이 없으면 색 조각이 대신한다.
    /// </summary>
    public sealed class CardButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler {
        public const float SelectedScale = 1.04f;
        public const int NameSize = 12;
        private const float IconSize = 16f;
        private const float IconInset = 8f;
        private static readonly Color Back = new Color(0.17f, 0.19f, 0.31f, 1f);

        private Color baseColor = Back;   // 고르지 않았을 때의 바탕 (Tint 로 바뀐다)
        private Color baseText = UiKit.Paper;   // 고르지 않았을 때의 글자색
        private bool isSelected;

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

        /// <summary>아이콘 · 이름 줄 없이 카드 바탕 · 선택 테두리 · 글자색만 입힌다 (두 줄 글자가 든 선택지 칸용).</summary>
        public static CardButton ApplyPlain(Button button) {
            var card = button.GetComponent<CardButton>();
            if (card != null) {
                return card;
            }
            card = button.gameObject.AddComponent<CardButton>();
            card.BuildFrame(button);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) {
                label.color = UiKit.Paper;
            }
            return card;
        }

        /// <summary>쓸 수 있으면 밝은 글자, 못 쓰면 어두운 글자 (바탕은 버튼의 disabledColor).</summary>
        public static void SetUsable(Button button, bool usable) {
            button.interactable = usable;
            var label = button.GetComponentInChildren<Text>();
            if (label != null && button.GetComponent<CardButton>() != null) {
                label.color = usable ? UiKit.Paper : UnusableText;
            }
        }

        /// <summary>바탕색과 글자색을 바꾼다 (계속하기 · 위험 카드처럼 색으로 구분할 카드).</summary>
        public static void Tint(Button button, Color back, Color text) {
            var image = button.GetComponent<Image>();
            var card = button.GetComponent<CardButton>();
            if (card != null) {
                card.baseColor = back;
            }
            if (image != null) {
                image.color = card != null && card.isSelected ? UiKit.SelectFill : back;
            }
            if (card != null) {
                card.baseText = text;
            }
            var label = button.GetComponentInChildren<Text>();
            if (label != null) {
                label.color = card != null && card.isSelected ? UiKit.SelectText : text;
            }
        }

        private static readonly Color UnusableText = new Color(0.5f, 0.55f, 0.65f, 1f);

        private void BuildFrame(Button button) {
            var back = button.GetComponent<Image>();
            if (back != null) {
                back.color = Back;
            }
            baseColor = Back;
            var shadow = button.GetComponent<Shadow>();
            if (shadow != null) {
                shadow.enabled = false;
            }
            RetireOldFrame();
        }

        // 예전에 씬에 구워진 노란 2px 테두리는 쓰지 않는다
        private void RetireOldFrame() {
            var old = transform.Find("Select Frame");
            if (old != null) {
                old.gameObject.SetActive(false);
            }
        }

        private void Build(Button button, string iconKey, Color chip) {
            BuildFrame(button);
            var rect = (RectTransform)button.transform;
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
                label.alignment = TextAnchor.MiddleCenter;   // 아이콘은 왼쪽, 글자는 카드 가운데
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = new Vector2(IconInset + IconSize + 4f, 0f);
                lr.offsetMax = new Vector2(-(IconInset + IconSize + 4f), 0f);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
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

        private void Awake() {
            RetireOldFrame();
        }

        private void OnDisable() {
            SetSelected(false);
        }

        private bool IsUnusable() {
            var button = GetComponent<Button>();
            return button != null && !button.interactable;
        }

        public void SetSelected(bool on) {
            isSelected = on;
            var image = GetComponent<Image>();
            if (image != null) {
                image.color = on ? UiKit.SelectFill : baseColor;
            }
            var label = GetComponentInChildren<Text>();
            if (label != null && !IsUnusable()) {
                label.color = on ? UiKit.SelectText : baseText;
                UiKit.SetOutline(label, !on);
            }
            UiKit.SetSelectBand(transform, on);
            transform.localScale = on ? Vector3.one * SelectedScale : Vector3.one;
        }
    }
}
