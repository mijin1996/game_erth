using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    /// <summary>물체 그림(건물 · 주민 · 몬스터 · 소품 · 아이템)은 테두리가 끝까지 이어지고, 키운 그림은 같은 자리에 선다.</summary>
    public sealed class OutlineArtTests {
        private const string Folder = "Assets/Erth/Resources/Art";
        private const float DarkLuminance = 0.22f;
        private const byte SolidAlpha = 128;
        private const float PivotSnap = 0.01f;

        private static readonly string[] ObjectPrefixes = {
            "b_", "npc_", "bori_", "grandma_", "enemy_", "slime_", "boss_", "weapon_", "talent_", "souv_", "pickup_", "hat_",
            "plaza_", "stall_", "tent_", "tree", "rock", "ruin", "boat_", "pier_", "lantern_", "item_", "cave", "zone_stake"
        };
        // 땅에 서지 않고 떠 있는 그림은 아래도 테두리를 닫는다
        private static readonly string[] Floating = { "hat_", "item_", "weapon_", "talent_", "souv_", "pickup_" };
        // 물체가 아닌 것(타일 · 이펙트 · UI)과 틈을 살린 울타리 · 반투명 틀은 뺀다
        private static readonly string[] Skip = { "b_spring_moon", "b_fence", "cave_spike", "ending_art" };

        private static IEnumerable<string> ObjectFiles() {
            foreach (var path in Directory.GetFiles(Folder, "*.png")) {
                string name = Path.GetFileName(path);
                bool isObject = false;
                foreach (var prefix in ObjectPrefixes) {
                    isObject |= name.StartsWith(prefix);
                }
                foreach (var skip in Skip) {
                    isObject &= !name.StartsWith(skip);
                }
                if (isObject) {
                    yield return path.Replace('\\', '/');
                }
            }
        }

        private static Texture2D Load(string path) {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            return tex;
        }

        private static float Luminance(Color32 c) {
            return 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        }

        private static float Linear(byte v) {
            float f = v / 255f;
            return f <= 0.03928f ? f / 12.92f : Mathf.Pow((f + 0.055f) / 1.055f, 2.4f);
        }

        [Test]
        public void 물체_그림은_왼쪽_오른쪽_위_가장자리가_테두리로_끝까지_이어진다() {
            var broken = new List<string>();
            foreach (var path in ObjectFiles()) {
                var tex = Load(path);
                var px = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                var open = new List<string>();
                for (int y = 0; y < h; y++) {
                    Check(px[y * w], "왼쪽", open);
                    Check(px[y * w + w - 1], "오른쪽", open);
                }
                bool floating = false;
                foreach (var prefix in Floating) {
                    floating |= Path.GetFileName(path).StartsWith(prefix);
                }
                for (int x = 0; x < w; x++) {
                    Check(px[(h - 1) * w + x], "위", open);
                    if (floating) {
                        Check(px[x], "아래", open);
                    }
                }

                if (open.Count > 0) {
                    broken.Add(Path.GetFileName(path) + "(" + string.Join(",", open) + ")");
                }
                Object.DestroyImmediate(tex);
            }
            Assert.IsEmpty(broken, "테두리가 가장자리에서 끊김: " + string.Join(" ", broken));
        }

        private static void Check(Color32 c, string side, List<string> open) {
            if (c.a >= SolidAlpha && Luminance(c) >= DarkLuminance) {
                open.Add(side);
            }
        }

        [Test]
        public void 크기가_바뀐_그림도_피벗이_반_칸_단위라_발_위치가_틀어지지_않는다() {
            var off = new List<string>();
            foreach (var path in ObjectFiles()) {
                if (Path.GetFileName(path).StartsWith("weapon_")) {
                    continue;   // 손잡이 기준으로 따로 정한 피벗
                }
                var meta = File.ReadAllText(path + ".meta");
                var tex = Load(path);
                var m = System.Text.RegularExpressions.Regex.Match(meta, @"spritePivot: \{x: ([\d.eE+-]+), y: ([\d.eE+-]+)\}");
                float x = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) * tex.width;
                float y = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) * tex.height;
                if (Mathf.Abs(x * 2f - Mathf.Round(x * 2f)) > PivotSnap * 2f || Mathf.Abs(y * 2f - Mathf.Round(y * 2f)) > PivotSnap * 2f) {
                    off.Add($"{Path.GetFileName(path)}({x:0.##},{y:0.##})");
                }
                Object.DestroyImmediate(tex);
            }

            Assert.IsEmpty(off, "피벗이 반 칸 단위가 아님: " + string.Join(" ", off));
        }
    }
}
