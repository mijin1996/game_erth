using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>엔딩 완성 창의 그림 자리. 씬에 "Ending Art" 가 있으면 그 자리 · 크기를 그대로 쓰고, 없을 때만 만든다. 그림 파일이 없으면 자리 없이 지금 모양 그대로.</summary>
    public sealed partial class Overlays {
        public const string EndingArtName = "Ending Art";
        public const float EndingArtScale = 2f;   // 도트 한 칸 = 화면 2칸 (정수배)
        public const float EndingArtTop = 3f;     // 제목(위에서 60) 위 빈 자리에 들어간다

        private Image endingArt;

        /// <summary>엔딩이고 그림 파일이 있으면 그림을 보이고, 아니면 숨긴다.</summary>
        private void ShowEndingArt(bool isEnding) {
            var sprite = isEnding ? FileArt.Ending() : null;
            if (sprite == null) {
                if (endingArt != null) {
                    endingArt.gameObject.SetActive(false);
                }
                return;
            }
            if (endingArt == null) {
                var found = clear.transform.Find(EndingArtName);
                endingArt = found != null ? found.GetComponent<Image>()
                    : UiKit.Picture(clear.transform, EndingArtName, new Vector2(0.5f, 1f), new Vector2(0f, -EndingArtTop), sprite.rect.size * EndingArtScale, null);
            }
            endingArt.sprite = sprite;
            endingArt.gameObject.SetActive(true);
        }
    }
}
