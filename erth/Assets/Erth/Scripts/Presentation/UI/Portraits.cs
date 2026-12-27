using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.UI {
    /// <summary>대화창에 보여 줄 말하는 사람 그림. 이름은 데이터(erth-data.json)의 speaker 값.</summary>
    public static class Portraits {
        private static readonly Dictionary<Look, Sprite> heroes = new Dictionary<Look, Sprite>();

        /// <summary>내레이션이거나 모르는 이름이면 null.</summary>
        public static Sprite For(string speaker, Look player, LookSpec spec) {
            switch (speaker) {
                case "{me}": return Hero(player, spec);
                case "하루":
                case "낯선 아이": return Hero(Look.Haru, spec);   // 하루를 소개하기 전 이름
                case "할머니": return Fit("grandma", WorldArt.Grandma(0));
                case "보리": return Fit("bori", WorldArt.Bori(0, false));
                case "모모": return Fit("fire", WorldArt.Campfire(0));
                case "수호자": return Fit("boss", WorldArt.Boss(0));
                case "수": return Fit("sue", FileArt.Portrait("sue") ?? FileArt.Sue(0) ?? WorldArt.Grandma(0));
                case "소라": return Fit("sora", FileArt.Portrait("sora") ?? FileArt.Neighbor("sora", 0) ?? WorldArt.Grandma(0));
                case "도리": return Fit("dori", FileArt.Neighbor("dori", 0) ?? WorldArt.Grandma(0));
                case "모리": return Fit("mori", FileArt.Neighbor("mori", 0) ?? WorldArt.Grandma(0));
                case "루루": return Fit("ruru", FileArt.Neighbor("ruru", 0) ?? WorldArt.Grandma(0));
                case "콘": return Fit("con", FileArt.Portrait("con") ?? FileArt.Neighbor("con", 0) ?? WorldArt.Grandma(0));
                case "삐삐": return Fit("pipi", FileArt.Neighbor("pipi", 0) ?? WorldArt.Grandma(0));
                case "두두": return Fit("dudu", FileArt.Neighbor("dudu", 0) ?? WorldArt.Grandma(0));
                case "별": return Fit("byeol", FileArt.Neighbor("byeol", 0) ?? WorldArt.Grandma(0));
                case "잿빛 왕": return Fit("king", FileArt.KingBoss() ?? WorldArt.Boss(0));
                case "눈먼 광대": return Fit("clown", FileArt.ClownBoss() ?? WorldArt.Boss(0));
                case "저울 도깨비": return Fit("scale", FileArt.ScaleBoss() ?? WorldArt.Boss(0));
                case "파도 거북": return Fit("turtle", FileArt.Turtle() ?? WorldArt.Boss(0));
                default: return null;
            }
        }

        private static Sprite Hero(Look look, LookSpec spec) {
            if (!heroes.TryGetValue(look, out var face) || face == null) {
                heroes[look] = face = Fit(null, HeroArt.Build(look, spec).Front.Idle[0]);
            }
            return face;
        }

        private static readonly Dictionary<string, Sprite> fitted = new Dictionary<string, Sprite>();

        // 그림마다 도화지 크기와 여백이 달라 칸 안에서 크기 · 발 높이가 제각각이므로,
        // 보이는 부분만 잘라 정사각형 도화지 아래쪽 가운데에 놓는다 (모두 발이 칸 바닥에 닿고 가장 긴 쪽이 칸을 채움)
        public static Sprite Fit(string key, Sprite src) {
            if (key != null && fitted.TryGetValue(key, out var cached) && cached != null) {
                return cached;
            }
            var made = MakeFit(src);
            if (key != null) {
                fitted[key] = made;
            }
            return made;
        }

        // 파일로 들어온 그림은 읽기가 꺼져 있어, 화면 그리기 장치로 한 번 베껴 읽는다 (장치가 없으면 null)
        private static Color32[] PixelsOf(Texture2D tex) {
            if (tex.isReadable) {
                return tex.GetPixels32();
            }
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) {
                return null;
            }
            var target = RenderTexture.GetTemporary(tex.width, tex.height, 0);
            var previous = RenderTexture.active;
            var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            try {
                Graphics.Blit(tex, target);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0f, 0f, tex.width, tex.height), 0, 0);
                return copy.GetPixels32();
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(copy);
            }
        }

        private static Sprite MakeFit(Sprite src) {
            var tex = src.texture;
            var px = PixelsOf(tex);
            if (px == null) {
                return src;
            }
            var r = src.rect;
            int x0 = (int)r.x, y0 = (int)r.y, w = (int)r.width, h = (int)r.height;
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    if (px[(y0 + y) * tex.width + x0 + x].a > 0) {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
            }
            if (maxX < 0) {
                return src;
            }
            int cw = maxX - minX + 1, ch = maxY - minY + 1, side = Mathf.Max(cw, ch);
            var outTex = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color32[side * side];
            int ox = (side - cw) / 2;
            for (int y = 0; y < ch; y++) {
                for (int x = 0; x < cw; x++) {
                    clear[y * side + ox + x] = px[(y0 + minY + y) * tex.width + x0 + minX + x];
                }
            }
            outTex.SetPixels32(clear);
            outTex.Apply();
            return Sprite.Create(outTex, new Rect(0f, 0f, side, side), new Vector2(0.5f, 0f), src.pixelsPerUnit);
        }
    }
}
