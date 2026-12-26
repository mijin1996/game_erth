using System;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 기록 창의 탭 줄 (화면 아래 가운데). 이야기 · 마법 · 수집 · 재능 네 칸. 씬에 놓인 "Record Tabs" 가 있으면 그것을 쓰고, 없을 때만 만든다.
    /// 내용은 각 탭의 기존 창이 그리고, 이 줄은 그 창들 위에 떠서 탭 이동만 맡는다.
    /// </summary>
    public sealed class RecordTabs {
        public const string StripName = "Record Tabs";

        public RectTransform Strip { get; private set; }
        public Button[] Tabs { get; private set; }

        public static RecordTabs Build(Transform canvasT, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            var tabs = new RecordTabs();
            var found = canvasT.Find(StripName) as RectTransform;
            tabs.Strip = found != null ? found : CreateStrip(canvasT);
            tabs.Tabs = new Button[RecordLayout.TabCount];
            for (int i = 0; i < tabs.Tabs.Length; i++) {
                var piece = tabs.Strip.Find("Tab " + RecordLayout.TabNames[i]);
                tabs.Tabs[i] = piece != null ? piece.GetComponent<Button>() : CreateTab(tabs.Strip, i, makeButton);
                tabs.Tabs[i].navigation = new Navigation { mode = Navigation.Mode.None };   // 좌우 키는 탭 이동에 쓴다
            }
            tabs.Strip.gameObject.SetActive(false);
            return tabs;
        }

        private static RectTransform CreateStrip(Transform canvasT) {
            var strip = UiKit.Area(canvasT, StripName, new Vector2(0.5f, 0f), new Vector2(0f, RecordLayout.StripBottom),
                new Vector2(RecordLayout.StripWidth, RecordLayout.TabHeight));
            strip.pivot = new Vector2(0.5f, 0f);
            return strip;
        }

        private static Button CreateTab(RectTransform strip, int index, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            var size = new Vector2(RecordLayout.TabWidth, RecordLayout.TabHeight);
            var pos = new Vector2(RecordLayout.TabCenterX(index) - RecordLayout.StripWidth * 0.5f, 0f);
            var button = makeButton(strip, "Tab " + RecordLayout.TabNames[index], pos, size, RecordLayout.TabNames[index]);
            var r = (RectTransform)button.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos + new Vector2(0f, RecordLayout.TabHeight * 0.5f);
            r.sizeDelta = size;
            button.GetComponentInChildren<Text>().fontSize = 11;
            return button;
        }

        /// <summary>줄을 보이고 고른 탭을 표시한다. 다른 창 위에 오게 맨 앞으로.</summary>
        public void Show(RecordTab current) {
            Strip.gameObject.SetActive(true);
            Strip.SetAsLastSibling();
            var parent = Strip.parent as RectTransform;
            float scale = parent != null ? RecordLayout.FitScale(parent.rect.width) : 1f;
            Strip.localScale = new Vector3(scale, scale, 1f);
            for (int i = 0; i < Tabs.Length; i++) {
                UiKit.Highlight(Tabs[i], i == (int)current);
            }
        }

        public void Hide() {
            Strip.gameObject.SetActive(false);
        }

        public bool IsShown => Strip != null && Strip.gameObject.activeSelf;
    }
}
