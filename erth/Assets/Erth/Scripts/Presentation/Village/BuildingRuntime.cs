using Erth.Art;
using Erth.Combat;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.World;
using UnityEngine;

namespace Erth.Village {
    /// <summary>지어진 건물 하나(뷰). 효과(Effect)는 데이터로 정해진다: produce · heal · turret (나머지는 수치로만 작동).</summary>
    public sealed class BuildingRuntime : MonoBehaviour {
        public PlacedBuilding Placed { get; private set; }

        private BuildingSpec def;
        private SpriteRenderer sr;
        private SpriteRenderer crop;
        private float timer;
        private float rise;
        private int shownLevel;

        public void Setup(PlacedBuilding placed, BuildingSpec buildingDef, bool animate) {
            Placed = placed;
            def = buildingDef;
            var g = Game.I;
            transform.position = g.Map.Tile(placed.X, placed.Y + def.Size);
            if (sr == null) {
                var body = new GameObject("Body");
                body.transform.SetParent(transform, false);
                sr = body.AddComponent<SpriteRenderer>();
                gameObject.AddComponent<YSort>().isStatic = true;
                if (def.Id != LifeService.FieldId) {
                    DepthLook.Shade(gameObject, true);   // 밭은 땅에 붙은 평면이라 그림자 · 윗면 띠 없음
                }
                if (def.Id == "lamp") {
                    var light = g.DayNight.AddPointLight(transform, new Color(1f, 0.85f, 0.4f), 3f, 1f, 0.05f);   // 등불만 아주 약하게 흔들린다
                    light.transform.localPosition = new Vector3(0.5f, 1f, 0f);
                }
                if (def.Effect == BuildingEffect.Magic) {
                    var glow = g.DayNight.AddPointLight(transform, new Color(0.72f, 0.45f, 1f), 2.2f, 0.9f);
                    glow.transform.localPosition = new Vector3(def.Size / 2f, def.Size + 0.3f, 0f);
                }
                if (def.Id == "house" || def.Id == "shop") {
                    var light = g.DayNight.AddPointLight(transform, new Color(1f, 0.8f, 0.45f), 1.6f, 0.6f);
                    light.transform.localPosition = new Vector3(def.Size / 2f, 0.8f, 0f);
                }
            }
            Refresh(animate);
        }

        public void Refresh(bool animate) {
            shownLevel = Placed.Level;
            sr.sprite = WorldArt.Building(def.Id, Placed.Level);
            rise = animate ? 0f : 1f;
            Apply();
        }

        private void Apply() {
            sr.transform.localScale = new Vector3(1f, Mathf.Clamp01(rise), 1f);
        }

        private Vector2 Front => (Vector2)transform.position + new Vector2(def.Size / 2f, -0.3f);

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            if (rise < 1f) {
                rise += dt * 2f;
                Apply();
            }
            if (shownLevel != Placed.Level) {
                Refresh(true);
            }
            sr.color = Placed.IsDamaged ? new Color(0.55f, 0.5f, 0.5f) : Color.white;
            if (!Placed.IsDamaged) {
                Ambient(g);
            }
            if (def.Id == LifeService.FieldId) {
                ShowCrop(g);
            }
            if (def.Interval <= 0f) {
                return;
            }
            // 파손되면 생산 · 회복 · 사격이 2배 느리다
            timer += Placed.IsDamaged ? dt * 0.5f : dt;
            switch (def.Effect) {
                case BuildingEffect.Heal:
                    if (timer > def.Interval / Placed.Level) {
                        timer = 0f;
                        foreach (var p in g.ActivePlayers()) {
                            if (g.Map.InVillage(p.Position)) {
                                p.Heal(Mathf.Max(1, Mathf.RoundToInt(def.Value)));
                            }
                        }
                    }
                    break;
                case BuildingEffect.Turret:
                    if (timer > def.Interval / Placed.Level) {
                        Shoot(g);
                    }
                    break;
            }
        }

        // 심은 것은 밭 위에 겹쳐 그린다. 물을 준 밭은 흙이 짙다
        private void ShowCrop(Game g) {
            if (crop == null) {
                var go = new GameObject("Crop");
                go.transform.SetParent(sr.transform, false);
                crop = go.AddComponent<SpriteRenderer>();
                crop.sortingOrder = 1;
            }
            var plot = LifeService.PlotAt(g.Life, Placed.X, Placed.Y);
            crop.enabled = plot != null;
            if (plot != null) {
                int stage = LifeService.IsRipe(plot) ? 2 : plot.Days > 0 ? 1 : 0;
                crop.sprite = WorldArt.Crop((int)plot.Crop, stage);
                if (plot.Watered) {
                    sr.color = new Color(0.75f, 0.7f, 0.7f);
                }
            }
        }

        private void Shoot(Game g) {
            Vector2 top = (Vector2)transform.position + new Vector2(1f, def.Size - 0.25f);
            float range = (def.Range + Placed.Level * 20f) * Map.Px;
            Enemy best = null;
            float bd = range;
            foreach (var e in Enemy.All) {
                float d = Vector2.Distance(e.Position, top);
                if (d < bd) {
                    bd = d;
                    best = e;
                }
            }
            if (best == null) {
                return;
            }
            timer = 0f;
            Vector2 dir = (best.Position - top).normalized;
            Projectile.Spawn(top, dir * 220f * Map.Px, Mathf.RoundToInt(def.Value) * Placed.Level, false);
            g.Fx.Play("tower", top);
        }

        private void Ambient(Game g) {
            Vector2 p = transform.position;
            switch (def.Id) {
                case "smith":
                    if (Random.value < 0.15f) {
                        g.Fx.Ember(p + new Vector2(1.65f, def.Size + 0.4f));
                    }
                    break;
                case "fountain":
                    if (Random.value < 0.5f) {
                        g.Fx.Water(p + new Vector2(1f, 1.6f));
                    }
                    break;
                case "spring":
                    if (Random.value < 0.08f) {
                        g.Fx.Sparkle(p + new Vector2(Random.Range(0.4f, 1.6f), Random.Range(0.4f, 1.2f)), new Color(0.48f, 0.83f, 0.42f));
                    }
                    break;
                case "library":
                    if (Random.value < 0.08f) {
                        var c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1f), 0.6f, 1f);
                        g.Fx.Sparkle(p + new Vector2(1f, def.Size + 0.4f), c);
                    }
                    break;
                case "house":
                    if (Placed.Level >= 2 && Random.value < 0.04f) {
                        g.Fx.Smoke(p + new Vector2(1.5f, def.Size + 0.5f));
                    }
                    break;
            }
        }
    }
}
