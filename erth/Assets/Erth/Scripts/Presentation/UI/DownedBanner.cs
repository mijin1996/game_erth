using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>쓰러진 플레이어 안내: 글 한 줄 + 막대 하나 (남은 시간, 동료가 살리는 중이면 부활 진행).</summary>
    public sealed class DownedBanner : MonoBehaviour {
        private static readonly Vector2 Size = new Vector2(360f, 32f);
        private static readonly Vector2 BarSize = new Vector2(200f, 8f);

        public Text text;
        public Image bleed;
        public Image revive;

        public static DownedBanner Create(Transform parent, string name, Vector2 position) {
            var area = UiKit.Area(parent, name, new Vector2(0.5f, 0.5f), position, Size);
            var banner = area.gameObject.AddComponent<DownedBanner>();
            banner.text = UiKit.Label(area, "Text", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Size.x, 18f), 12, TextAnchor.UpperCenter, UiKit.Paper);
            banner.bleed = UiKit.Bar(area, "Bleed", new Vector2(0.5f, 0f), new Vector2(0f, 2f), BarSize, UiKit.Bad);
            banner.revive = UiKit.Bar(area, "Revive", new Vector2(0.5f, 0f), new Vector2(0f, 2f), BarSize, UiKit.Good);
            return banner;
        }

        public void Show(string who, float secondsLeft, float bleedRatio, float reviveRatio, bool hasPartner = true) {
            bool reviving = reviveRatio > 0f;
            string wait = hasPartner ? "동료가 오면 부활" : "곧 마을에서 일어나요";
            text.text = reviving ? $"{who} 일어나는 중…" : $"{who} 쓰러짐! {wait} ({Mathf.CeilToInt(secondsLeft)}초)";
            bleed.fillAmount = bleedRatio;
            revive.fillAmount = reviveRatio;
            bleed.transform.parent.gameObject.SetActive(!reviving);
            revive.transform.parent.gameObject.SetActive(reviving);
        }
    }
}
