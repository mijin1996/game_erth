using System.Collections.Generic;
using Erth.Art;
using UnityEngine;

namespace Erth.Fx {
    /// <summary>
    /// 도트 파티클 이펙트. 웹 미리보기 playFx와 같은 이름으로 부른다.
    /// 아트가 생기면 이 클래스만 파티클 프리팹 재생으로 바꾸면 된다.
    /// </summary>
    public sealed class FxSystem : MonoBehaviour {
        private sealed class Particle {
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Gravity, Drag, Life, T, Size, Grow;
            public Color[] Colors;
            public bool Alive;
        }

        private sealed class Floater {
            public TextMesh Text;
            public float Life, T, Vy;
            public Color Color;
        }

        private static readonly Color[] CFire = Cols("#fff7d6", "#ffd23f", "#ff8a2a", "#e8432f", "#7a2230");
        private static readonly Color[] CPink = Cols("#ffffff", "#ffc2e5", "#ff4fa3", "#b0277a");
        private static readonly Color[] CBlue = Cols("#ffffff", "#bfe8ff", "#5aa9e6", "#2c5fa8");
        private static readonly Color[] CGold = Cols("#ffffff", "#fff2a8", "#ffd23f", "#d99a00");
        private static readonly Color[] CGreen = Cols("#ffffff", "#c8ffb8", "#7bd36a", "#2f7d3a");
        private static readonly Color[] CPurple = Cols("#ffffff", "#e8c8ff", "#b46bff", "#6a2bb0");
        private static readonly Color[] CDust = Cols("#f3e6cf", "#d8c3a0", "#b39b78");
        private static readonly Color[] CWood = Cols("#c98a4b", "#8a5a2b", "#6b4423");
        private static readonly Color[] CStone = Cols("#c9ccd2", "#8d9199", "#6f737a");
        private static readonly Color[] CWater = Cols("#ffffff", "#bff0ff", "#5ec8e5");
        private static readonly Color[] CFirefly = Cols("#f4ff9a", "#d8ff6a", "#f4ff9a", "#7bd36a");
        private static readonly Color[] CSmoke = Cols("#e6e6e6", "#bdbdbd", "#999999");
        private static readonly Color[] CHurt = Cols("#ffffff", "#ff5a6a", "#b0273a");

        private const int MaxParticles = 700;
        private const float Px = Map.Px;

        private readonly List<Particle> pool = new List<Particle>();
        private readonly List<Floater> floaters = new List<Floater>();

        private static Color[] Cols(params string[] hex) {
            var c = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++) {
                c[i] = Pal.Hex(hex[i]);
            }
            return c;
        }

        private static Color[] Palette(int palette) {
            return palette == 2 ? CPurple : palette == 1 ? CFire : CPink;
        }

        // ---------- 기본 도구 ----------
        private Particle Get() {
            foreach (var p in pool) {
                if (!p.Alive) {
                    return p;
                }
            }
            if (pool.Count >= MaxParticles) {
                return null;
            }
            var go = new GameObject("p");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Pixel();
            sr.sortingOrder = 26000;
            var np = new Particle { Tr = go.transform, Sr = sr };
            pool.Add(np);
            return np;
        }

        private void Emit(Vector2 pos, Vector2 vel, float life, Color[] colors, float size = 1f, float gravity = 0f, float drag = 0.9f, float grow = 0f) {
            var p = Get();
            if (p == null) {
                return;
            }
            p.Alive = true;
            p.Tr.gameObject.SetActive(true);
            p.Tr.position = pos;
            p.Vel = vel;
            p.Life = life;
            p.T = 0f;
            p.Size = size;
            p.Grow = grow;
            p.Gravity = gravity;
            p.Drag = drag;
            p.Colors = colors;
            p.Tr.localScale = Vector3.one * size;
            p.Sr.color = colors[0];
        }

        private void Burst(Vector2 pos, int n, float speedPx, Color[] colors, float gravityPx = 0f, float lifeMin = 0.25f, float lifeMax = 0.6f) {
            for (int i = 0; i < n; i++) {
                float a = Random.value * Mathf.PI * 2f;
                float v = Random.Range(speedPx * 0.3f, speedPx) * Px;
                Emit(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Random.Range(lifeMin, lifeMax), colors,
                    Random.value < 0.3f ? 2f : 1f, gravityPx * Px);
            }
        }

        private void Ring(Vector2 pos, float radiusPx, float life, Color[] colors, float size = 1f) {
            int n = Mathf.Max(12, Mathf.RoundToInt(radiusPx * 1.5f));
            for (int i = 0; i < n; i++) {
                float a = i * Mathf.PI * 2f / n;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Emit(pos + dir * Px, dir * (radiusPx * Px / life), life, colors, size, 0f, 1f);
            }
        }

        private void Converge(Vector2 pos, float radiusPx, int n, float life, Color[] colors) {
            for (int i = 0; i < n; i++) {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(radiusPx * 0.7f, radiusPx) * Px;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Emit(pos + dir * r, -dir * (r / life), life, colors, 1f, 0f, 1f);
            }
        }

        /// <summary>설정의 `흔들림·번쩍임` (밖에서 바꿔 넣을 수 있다).</summary>
        public System.Func<bool> IsFlashAllowed = () => Game.I == null || Game.I.Settings.ScreenShake;

        public void Flash(Vector2 pos, float radiusPx, float life, Color[] colors) {
            if (!IsFlashAllowed()) {
                return;
            }
            Emit(pos, Vector2.zero, life, colors, radiusPx * 1.2f, 0f, 1f, radiusPx * 0.8f);
        }

        private void Stars(Vector2 pos, int n, Color[] colors, float spreadPx, float upPx) {
            for (int i = 0; i < n; i++) {
                var p = pos + new Vector2(Random.Range(-spreadPx, spreadPx), Random.Range(-spreadPx * 0.5f, spreadPx * 0.5f)) * Px;
                Emit(p, new Vector2(0f, Random.Range(upPx * 0.4f, upPx)) * Px, Random.Range(0.5f, 1f), colors, 1f, 0f, 0.98f);
            }
        }

        public void FloatText(Vector2 pos, string text, Color color, float life = 0.8f) {
            var go = new GameObject("t");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Game.I.Font;
            go.GetComponent<MeshRenderer>().sharedMaterial = Game.I.Font.material;
            go.GetComponent<MeshRenderer>().sortingOrder = 31000;
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.04f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            floaters.Add(new Floater { Text = tm, Life = life, Vy = 1.6f, Color = color });
        }

        // ---------- 이름으로 부르는 이펙트 (웹과 같은 목록) ----------
        /// <param name="sound">이펙트 이름과 다른 소리를 내고 싶을 때 (비우면 이펙트 이름의 소리).</param>
        public void Play(string id, Vector2 pos, float angleDeg = 0f, string text = null, int palette = 0, string sound = null) {
            var g = Game.I;
            var cam = g.Cam;
            g.Sfx.Play(sound ?? id);
            switch (id) {
                case "spawn":
                    Ring(pos, 16f, 0.5f, CPurple, 2f);
                    Converge(pos, 14f, 14, 0.45f, CPurple);
                    break;
                case "alert":
                    FloatText(pos + Vector2.up * 1f, "!", new Color(1f, 0.31f, 0.31f), 0.6f);
                    Ring(pos + Vector2.up * 0.25f, 14f, 0.3f, CHurt);
                    break;
                case "charge":
                    Converge(pos, palette == 2 ? 34f : 18f, palette == 2 ? 26 : 14, 0.42f, Palette(palette));
                    Ring(pos, palette == 2 ? 22f : 12f, 0.45f, Palette(palette));
                    break;
                case "muzzle":
                    Flash(pos, palette == 2 ? 14f : 8f, 0.12f, Palette(palette));
                    Burst(pos, palette == 2 ? 18 : 9, 90f, Palette(palette));
                    break;
                case "explode":
                    Flash(pos, 14f, 0.15f, CFire);
                    Ring(pos, 20f, 0.35f, CFire, 2f);
                    Burst(pos, 26, 130f, CFire, -60f);
                    Burst(pos, 8, 50f, CSmoke, 20f, 0.6f, 0.9f);
                    cam.Shake(0.25f);
                    break;
                case "poof":
                    Burst(pos, 5, 30f, CPink, 0f, 0.15f, 0.25f);
                    break;
                case "slash":
                    Slash(pos, angleDeg, palette == 1 ? CPurple : CBlue);
                    break;
                case "smash":
                    Ring(pos, 28f, 0.35f, CDust, 3f);
                    Ring(pos, 18f, 0.25f, CGold, 2f);
                    Burst(pos, 22, 110f, CDust, -160f, 0.4f, 0.7f);
                    Burst(pos, 10, 60f, CFire, 0f, 0.2f, 0.3f);
                    cam.Shake(0.22f);
                    break;
                case "arrow":
                    Burst(pos, 4, 40f, CBlue, 0f, 0.1f, 0.15f);
                    break;
                case "hit":
                    Flash(pos, 6f, 0.08f, CGold);
                    for (int i = 0; i < 8; i++) {
                        float a = (angleDeg + Random.Range(-45f, 45f)) * Mathf.Deg2Rad;
                        Emit(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(60f, 160f) * Px, 0.18f, CGold, 1f, 0f, 0.85f);
                    }
                    break;
                case "kill":
                    Flash(pos, 12f, 0.14f, CGreen);
                    Ring(pos, 18f, 0.35f, CGreen, 2f);
                    Burst(pos, 24, 120f, palette == 1 ? CFire : CGreen, -120f, 0.4f, 0.7f);
                    break;
                case "chopTree":
                case "chopRock":
                    Burst(pos, 6, 70f, id == "chopTree" ? CGreen : CStone, -140f);
                    break;
                case "breakTree":
                case "breakRock":
                    Burst(pos, 16, 110f, id == "breakTree" ? CWood : CStone, -200f, 0.4f, 0.7f);
                    Ring(pos, 12f, 0.3f, CDust);
                    break;
                case "coin":
                case "pick":
                    Ring(pos, 7f, 0.22f, CGold);
                    Burst(pos, 5, 40f, CGold, 0f, 0.2f, 0.3f);
                    break;
                case "graze":
                    Ring(pos, 12f, 0.3f, CGold);
                    Burst(pos, 6, 50f, CGold, 0f, 0.2f, 0.3f);
                    FloatText(pos + Vector2.up * 0.9f, text ?? "GRAZE", new Color(1f, 0.88f, 0.3f), 0.6f);
                    break;
                case "build":
                    Burst(pos, 30, 90f, CDust, -40f, 0.5f, 0.8f);
                    Ring(pos, 26f, 0.5f, CGold, 2f);
                    Stars(pos, 12, CGold, 16f, 50f);
                    break;
                case "equip":
                    Ring(pos + Vector2.up * 0.25f, 14f, 0.35f, CPurple, 2f);
                    Flash(pos + Vector2.up * 0.25f, 9f, 0.12f, CPurple);
                    Stars(pos, 10, CGold, 10f, 30f);
                    FloatText(pos + Vector2.up * 1.4f, text ?? "", new Color(0.91f, 0.78f, 1f));
                    break;
                case "jump":
                    Burst(pos, 6, 40f, CDust, 0f, 0.2f, 0.3f);
                    break;
                case "land":
                case "roll":
                    Dust(pos, true);
                    Dust(pos, true);
                    break;
                case "hurt":
                    Flash(pos, 10f, 0.1f, CHurt);
                    Burst(pos, 10, 90f, CHurt, -100f);
                    cam.Shake(0.2f);
                    break;
                case "down":
                    Ring(pos, 22f, 0.6f, CHurt, 2f);
                    break;
                case "revive":
                    Stars(pos, 24, CGreen, 8f, 90f);
                    Ring(pos, 22f, 0.5f, CGreen, 2f);
                    break;
                case "respawn":
                    Stars(pos, 18, CGold, 8f, 80f);
                    Ring(pos, 24f, 0.6f, CGold, 2f);
                    break;
                case "page":
                    Ring(pos, 40f, 0.8f, CGold, 2f);
                    Ring(pos, 26f, 0.6f, CGreen, 2f);
                    Stars(pos, 30, CGold, 30f, 70f);
                    FloatText(pos + Vector2.up * 1.8f, text ?? "이야기!", Pal.Hex("#ffd23f"), 1.2f);
                    break;
                case "boss":
                    Ring(pos, 60f, 0.8f, CPurple, 3f);
                    Ring(pos, 40f, 0.6f, CPurple, 2f);
                    cam.Shake(0.6f);
                    break;
                case "bossdie":
                    for (int k = 0; k < 6; k++) {
                        var p = pos + Random.insideUnitCircle * (20f * Px);
                        Burst(p, 30, 160f, CFire, -60f, 0.4f, 0.8f);
                        Ring(p, 26f, 0.4f, CFire, 2f);
                    }
                    Ring(pos, 70f, 1.2f, CGreen, 3f);
                    FloatText(pos + Vector2.up * 2.4f, "PURIFIED", new Color(0.78f, 1f, 0.72f), 2f);
                    cam.Shake(0.6f);
                    break;
                case "tower":
                    Flash(pos, 5f, 0.08f, CGold);
                    break;
                case "gate":
                    for (int ty = 1; ty < g.Map.Height - 1; ty += 2) {
                        Burst(new Vector2(pos.x, ty + 0.5f), 6, 80f, CStone, -120f, 0.5f, 0.8f);
                    }
                    cam.Shake(0.5f);
                    break;
            }
        }

        private void Slash(Vector2 pos, float angleDeg, Color[] colors) {
            float baseA = angleDeg * Mathf.Deg2Rad;
            for (int j = 0; j <= 14; j++) {
                float u = j / 14f;
                float a = baseA - 1.2f + u * 2.4f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float th = Mathf.Sin(u * Mathf.PI) * 3f + 1f;
                for (int r = 0; r < th; r++) {
                    Emit(pos + dir * ((13f - r) * Px), dir * (10f * Px), 0.14f + u * 0.06f, colors, 1f, 0f, 1f);
                }
            }
            for (int i = 0; i < 6; i++) {
                float a = baseA + Random.Range(-0.9f, 0.9f);
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Emit(pos + dir * (12f * Px), dir * (60f * Px), 0.2f, colors);
            }
        }

        // ---------- 마법 이펙트 (색은 데이터의 속성 colors) ----------
        private readonly Dictionary<string, Color[]> paletteCache = new Dictionary<string, Color[]>();

        public Color[] PaletteOf(IReadOnlyList<string> hex) {
            string key = string.Join(",", hex);
            if (!paletteCache.TryGetValue(key, out var c)) {
                c = new Color[hex.Count];
                for (int i = 0; i < c.Length; i++) {
                    c[i] = Pal.Hex(hex[i]);
                }
                paletteCache[key] = c;
            }
            return c;
        }

        public void MagicCast(Vector2 pos, Color[] pal, string sound) {
            Flash(pos, 7f, 0.12f, pal);
            Ring(pos, 10f, 0.25f, pal);
            Burst(pos, 10, 70f, pal, 0f, 0.2f, 0.35f);
            Game.I.Sfx.Play(sound);
        }

        public void MagicTrail(Vector2 pos, Color[] pal, Vector2 back) {
            Emit(pos + Random.insideUnitCircle * (2f * Px), back * 0.15f + Random.insideUnitCircle * (10f * Px), 0.3f, pal, Random.value < 0.4f ? 2f : 1f, 0f, 0.92f);
        }

        public void MagicBlast(Vector2 pos, Color[] pal, float radiusPx) {
            Flash(pos, radiusPx, 0.18f, pal);
            Ring(pos, radiusPx + 4f, 0.35f, pal, 2f);
            Burst(pos, 28, 140f, pal, -40f, 0.3f, 0.6f);
            Burst(pos, 8, 40f, CSmoke, 20f, 0.6f, 0.9f);
            Game.I.Cam.Shake(0.22f);
            Game.I.Cam.HitStop(0.04f);
            Game.I.Sfx.Play("fireboom");
        }

        /// <summary>하늘에서 내리꽂는 벼락 (지그재그 픽셀 줄기).</summary>
        public void MagicStrike(Vector2 pos, Color[] pal) {
            Lightning(pos + new Vector2(Random.Range(-10f, 10f), 110f) * Px, pos, pal);
            Lightning(pos + new Vector2(Random.Range(-24f, 24f), 100f) * Px, pos, pal);
            Flash(pos, 16f, 0.16f, pal);
            Ring(pos, 22f, 0.35f, pal, 2f);
            Burst(pos, 16, 180f, pal, 0f, 0.15f, 0.25f);
            Game.I.Cam.Shake(0.25f);
            Game.I.Cam.HitStop(0.05f);
            Game.I.Sfx.Play("thunder");
        }

        public void MagicZap(Vector2 from, Vector2 to) {
            Lightning(from, to, CZap);
            Flash(to, 7f, 0.12f, CZap);
            Game.I.Sfx.Play("spark");
        }

        private static readonly Color[] CZap = Cols("#ffffff", "#fffbc2", "#7ccfff", "#7ccfff");

        private void Lightning(Vector2 from, Vector2 to, Color[] pal) {
            const int segments = 8;
            Vector2 prev = from;
            for (int j = 1; j <= segments; j++) {
                float u = j / (float)segments;
                Vector2 next = Vector2.Lerp(from, to, u) + (j == segments ? Vector2.zero : Random.insideUnitCircle * (7f * Px));
                int dots = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(prev, next) / Px));
                for (int k = 0; k < dots; k++) {
                    Emit(Vector2.Lerp(prev, next, k / (float)dots), Vector2.zero, 0.2f, pal, k % 3 == 0 ? 2f : 1f, 0f, 1f);
                }
                prev = next;
            }
        }

        public void MagicCombo(Vector2 pos, Color[] pal, float radiusPx, string name, bool lightning) {
            Flash(pos, radiusPx * 0.8f, 0.25f, pal);
            Ring(pos, radiusPx, 0.5f, pal, 3f);
            Ring(pos, radiusPx * 0.6f, 0.4f, pal, 2f);
            Ring(pos, radiusPx * 1.3f, 0.7f, new[] { Color.white, pal[1] });
            Burst(pos, 40, 190f, pal, -30f, 0.5f, 0.9f);
            Stars(pos, 14, pal, radiusPx, 80f);
            if (lightning) {
                for (int k = 0; k < 4; k++) {
                    Lightning(pos + Vector2.up * (6f * Px), pos + Random.insideUnitCircle * (radiusPx * 0.7f * Px), CZap);
                }
            }
            FloatText(pos + Vector2.up * 1.6f, name + "!", pal[1], 1.1f);
            Game.I.Cam.Shake(0.5f);
            Game.I.Cam.HitStop(0.12f);
            Game.I.Sfx.Play("combo");
        }

        public void MagicLearn(Vector2 pos, Color[] pal, string spell) {
            Ring(pos, 46f, 0.9f, pal, 3f);
            Ring(pos, 28f, 0.7f, pal, 2f);
            for (int i = 0; i < 36; i++) {
                float a = i / 36f * Mathf.PI * 2f;
                var p = pos + new Vector2(Mathf.Cos(a) * 30f, Mathf.Sin(a) * 14f) * Px;
                Emit(p, new Vector2(-Mathf.Cos(a) * 40f, -Mathf.Sin(a) * 20f + 30f) * Px, 1f, pal, 1f, 0f, 0.98f);
            }
            FloatText(pos + Vector2.up * 2.2f, "NEW MAGIC", Color.white, 1.6f);
            FloatText(pos + Vector2.up * 1.6f, spell, pal[1], 1.6f);
            Game.I.Cam.Shake(0.3f);
            Game.I.Sfx.Play("learn");
        }

        public void MagicElementSwap(Vector2 pos, Color[] pal, string spell) {
            Ring(pos + Vector2.up * 0.25f, 14f, 0.35f, pal, 2f);
            Stars(pos, 10, pal, 10f, 30f);
            FloatText(pos + Vector2.up * 1.4f, spell, pal[1], 0.8f);
            Game.I.Sfx.Play("equip");
        }

        public void NoMana(Vector2 pos) {
            FloatText(pos + Vector2.up * 1.1f, "NO MANA", new Color(0.75f, 0.9f, 1f), 0.6f);
            Game.I.Sfx.Play("nomana");
        }

        /// <summary>화염 회오리: 위로 감아 오르는 불꽃.</summary>
        public void Swirl(Vector2 pos, Color[] pal) {
            for (int k = 0; k < 3; k++) {
                float a = Time.time * 9f + k * 2.1f;
                float h = Random.Range(0f, 34f);
                var p = pos + new Vector2(Mathf.Cos(a) * (6f + h * 0.5f), h + Mathf.Sin(a) * 3f) * Px;
                Emit(p, new Vector2(Mathf.Cos(a + 1.6f) * 40f, 30f) * Px, 0.35f, pal, Random.value < 0.5f ? 2f : 1f, 0f, 0.95f);
            }
        }

        /// <summary>눈보라: 원 안에 내리는 눈.</summary>
        public void Snow(Vector2 pos, float radiusPx, Color[] pal) {
            for (int k = 0; k < 4; k++) {
                var p = pos + new Vector2(Random.Range(-radiusPx, radiusPx), Random.Range(-radiusPx * 0.6f, radiusPx * 0.6f) + 20f) * Px;
                Emit(p, new Vector2(Random.Range(-30f, -10f), Random.Range(-60f, -30f)) * Px, 0.6f, pal, 1f, 0f, 1f);
            }
        }

        // ---------- 작은 상시 이펙트 ----------
        public void Dust(Vector2 pos, bool big) {
            Emit(pos + new Vector2(Random.Range(-3f, 3f), 0f) * Px, new Vector2(Random.Range(-15f, 15f), 8f) * Px, big ? 0.45f : 0.3f, CDust, big ? 2f : 1f);
        }

        public void Trail(Vector2 pos, int palette) {
            Emit(pos + Random.insideUnitCircle * Px, Vector2.zero, 0.22f, Palette(palette), 1f, 0f, 1f);
        }

        public void Sparkle(Vector2 pos, Color c) {
            Emit(pos + Random.insideUnitCircle * (6f * Px), new Vector2(0f, 30f * Px), 0.5f, new[] { Color.white, c }, 1f, 0f, 0.98f);
        }

        public void Ember(Vector2 pos) {
            Emit(pos + new Vector2(Random.Range(-3f, 3f) * Px, 0f), new Vector2(Random.Range(-6f, 6f), Random.Range(20f, 40f)) * Px, Random.Range(0.4f, 0.8f), CFire, 1f, 0f, 0.97f);
        }

        public void RiftMote(Vector2 pos) {
            Emit(pos + Random.insideUnitCircle * (4f * Px), new Vector2(Random.Range(-12f, 12f), Random.Range(8f, 30f)) * Px, Random.Range(0.4f, 0.9f), CPurple);
        }

        public void Water(Vector2 pos) {
            Emit(pos, new Vector2(Random.Range(-25f, 25f), Random.Range(30f, 60f)) * Px, 0.6f, CWater, 1f, -160f * Px);
        }

        public void Dirt(Vector2 pos) {
            Burst(pos, 14, 60f, CWood, -200f, 0.3f, 0.5f);
        }

        /// <summary>위에서 뿌려지는 물방울.</summary>
        public void Sprinkle(Vector2 pos) {
            for (int i = 0; i < 18; i++) {
                var p = pos + new Vector2(Random.Range(-6f, 6f), Random.Range(8f, 18f)) * Px;
                Emit(p, new Vector2(0f, -Random.Range(10f, 30f) * Px), Random.Range(0.25f, 0.45f), CWater, 1f, -160f * Px);
            }
        }

        public void Splash(Vector2 pos) {
            Burst(pos, 14, 70f, CWater, -180f, 0.3f, 0.5f);
            Ring(pos, 9f, 0.35f, CWater);
        }

        private const float PopSeconds = 0.7f;

        /// <summary>얻은 것이 머리 위에 떠올랐다가 몸으로 들어온다.</summary>
        public void PopItem(Sprite sprite, Vector2 pos, string text) {
            var go = new GameObject("item");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 30500;
            StartCoroutine(Pop(go.transform, pos));
            FloatText(pos + Vector2.up * 1.7f, text, Color.white, 0.9f);
        }

        private System.Collections.IEnumerator Pop(Transform item, Vector2 pos) {
            for (float t = 0f; t < PopSeconds && item != null; t += Time.deltaTime) {
                float k = t / PopSeconds;
                float up = k < 0.7f ? Mathf.Sin(Mathf.Min(1f, k / 0.35f) * Mathf.PI * 0.5f) * 1.3f : Mathf.Lerp(1.3f, 0.3f, (k - 0.7f) / 0.3f);
                item.position = pos + Vector2.up * up;
                item.localScale = Vector3.one * (k < 0.7f ? 1f : Mathf.Lerp(1f, 0.2f, (k - 0.7f) / 0.3f));
                yield return null;
            }
            if (item != null) {
                Destroy(item.gameObject);
            }
        }

        public void Smoke(Vector2 pos) {
            Emit(pos, new Vector2(4f, 14f) * Px, 1.4f, CSmoke, 2f, 0f, 0.99f);
        }

        public void Firefly(Vector2 pos) {
            Emit(pos, Random.insideUnitCircle * (8f * Px), Random.Range(1.5f, 3f), CFirefly, 1f, 0f, 1f);
        }

        public void Ghost(Vector2 pos, Sprite sprite, bool flip) {
            var go = new GameObject("ghost");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flip;
            sr.color = new Color(1f, 1f, 1f, 0.45f);
            sr.sortingOrder = 1000;
            Destroy(go, 0.18f);
        }

        private void Update() {
            var g = Game.I;
            if (g != null && g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            foreach (var p in pool) {
                if (!p.Alive) {
                    continue;
                }
                p.T += dt;
                float k = p.T / p.Life;
                if (k >= 1f) {
                    p.Alive = false;
                    p.Tr.gameObject.SetActive(false);
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= Mathf.Pow(p.Drag, dt * 60f);
                p.Tr.position = (Vector2)p.Tr.position + p.Vel * dt;
                if (p.Grow > 0f) {
                    p.Tr.localScale = Vector3.one * (p.Size + p.Grow * k);
                }
                var c = p.Colors[Mathf.Min(p.Colors.Length - 1, Mathf.FloorToInt(k * p.Colors.Length))];
                if (p.Grow > 0f) {
                    c.a = 1f - k;
                }
                p.Sr.color = c;
            }
            for (int i = floaters.Count - 1; i >= 0; i--) {
                var f = floaters[i];
                f.T += dt;
                if (f.Text == null || f.T >= f.Life) {
                    if (f.Text != null) {
                        Destroy(f.Text.gameObject);
                    }
                    floaters.RemoveAt(i);
                    continue;
                }
                f.Text.transform.position += Vector3.up * (f.Vy * dt);
                f.Vy *= 0.94f;
                var c = f.Color;
                c.a = 1f - Mathf.Pow(f.T / f.Life, 3f);
                f.Text.color = c;
            }
        }
    }
}
