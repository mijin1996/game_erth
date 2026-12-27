using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 숲 구역: 들어서면 괴물 · 샘, 목표 창, 바닥 표시 (명세 add-zones).</summary>
    public sealed partial class Game {
        private const int ZoneFoes = 4;
        private const float ZoneSpawnEvery = 3f;
        private const float ZoneEliteHp = 3f;
        private const float SpringReach = 3f;   // 샘 가운데에서 (칸)
        private const int FogStep = 2;          // 안개 한 덩이가 덮는 칸 수
        private const float FogJitter = 0.12f;  // 덩이 자리를 흩는 정도 (칸)
        private const float FogAlpha = 0.85f;   // 바닥이 살짝 비치게
        private const float TagGap = 0.5f;      // 이름표와 글자 사이 (칸)
        private const float SpawnClear = 4f;    // 사람 바로 옆에는 내지 않는다 (칸)

        private readonly List<Enemy> zoneFoes = new List<Enemy>();
        private readonly List<TextMesh> zoneLabels = new List<TextMesh>();
        private readonly List<SpriteRenderer> zoneTags = new List<SpriteRenderer>();
        private readonly List<GameObject> zoneFogs = new List<GameObject>();
        private ZoneState zones = ZoneState.None;
        private GameObject zoneMarks;
        private Enemy zoneElite;
        private ZoneSpec zoneEliteHome;
        private float zoneTimer;

        private bool ZonesOpen => Story.Stage >= StoryStage.Book;
        public ZoneState Zones => zones;

        private void RestoreZones(ZoneState state) {
            zones = state ?? ZoneState.None;
            zoneFoes.Clear();
            zoneTimer = 0f;
            RefreshZoneLabels();
        }

        private ZoneSpec ZoneAt(Vector2 pos) => ZoneService.At(Data.Zones.List, pos.x, Map.Height - pos.y);

        private bool IsZoneActive(ZoneSpec z) => z != null && !zones.Of(z.Id).IsDone && ZoneService.IsOpen(Data.Zones.List, zones, z.Id);

        /// <summary>끝낸 구역에는 숲 괴물도 다시 생기지 않는다.</summary>
        public bool IsZoneCleared(Vector2 pos) => ZoneAt(pos) is ZoneSpec z && zones.Of(z.Id).IsDone;

        /// <summary>끝내지 않은 열린 구역 안이면 목표 창에 그 구역을 보여 준다.</summary>
        public bool TryZoneQuest(out (string title, string objective) quest) {
            quest = default;
            var z = ZonesOpen ? ZoneAt(Players[0].Position) : null;
            if (!IsZoneActive(z)) {
                return false;
            }
            quest = ($"구역 · {z.Name}", ZoneService.Label(z, zones.Of(z.Id).Value));
            return true;
        }

        private void UpdateZones(float dt) {
            ShowZoneMarks(ZonesOpen);
            if (!ZonesOpen || Invasion.IsActive || IsPracticing || IsAway) {
                return;
            }
            zoneFoes.RemoveAll(e => e == null || e.Hp <= 0);
            zoneTimer -= dt;
            foreach (var z in Data.Zones.List) {
                if (!IsZoneActive(z) || !ActivePlayers().Any(p => ZoneAt(p.Position) == z)) {
                    continue;
                }
                int here = zoneFoes.Count(e => ZoneAt(e.Position) == z);
                if (z.Goal == ZoneGoal.Kill && here < ZoneFoes && zoneTimer <= 0f) {
                    zoneTimer = ZoneSpawnEvery;
                    SpawnInZone(z, "slime");
                } else if (z.Goal == ZoneGoal.Elite && !zoneFoes.Any(e => e.IsElite)) {
                    zoneElite = SpawnInZone(z, "red");
                    zoneEliteHome = z;
                    zoneElite?.MakeElite(ZoneEliteHp);
                } else if (z.Goal == ZoneGoal.Spring) {
                    HoldSpring(z, dt);
                }
            }
        }

        private void HoldSpring(ZoneSpec z, float dt) {
            var spring = Map.Tile(z.CenterX, z.CenterY);
            if (!ActivePlayers().Any(p => Vector2.Distance(p.Position, spring) <= SpringReach)) {
                return;
            }
            float before = zones.Of(z.Id).Value;
            var step = ZoneService.Hold(Data.Zones.List, zones, z, dt);
            if (ZoneService.IsWaveDue(z, before, step.State.Of(z.Id).Value)) {
                for (int i = 0; i < ZoneFoes; i++) {
                    SpawnInZone(z, "slime");
                }
            }
            ApplyZone(step, z);
        }

        private Enemy SpawnInZone(ZoneSpec z, string id) {
            for (int tries = 0; tries < 8; tries++) {
                var pos = Map.Tile(Random.Range(z.X0 + 1f, z.X1 - 1f), Random.Range(z.Y0 + 1f, z.Y1 - 1f));
                if (ActivePlayers().Any(p => Vector2.Distance(p.Position, pos) < SpawnClear)) {
                    continue;
                }
                var e = Enemy.Spawn(Data.FindEnemy(id), pos);
                Fx.Play("spawn", pos);
                zoneFoes.Add(e);
                return e;
            }
            return null;   // 다음 기회에
        }

        /// <summary>괴물이 쓰러진 자리가 구역이면 센다. 구역 엘리트는 밖으로 따라 나와 쓰러져도 센다.</summary>
        public void ZoneKill(Enemy foe) {
            var z = foe == zoneElite ? zoneEliteHome : ZoneAt(foe.Position);
            if (ZonesOpen && !Invasion.IsActive && z != null) {
                ApplyZone(ZoneService.Kill(Data.Zones.List, zones, z, foe.IsElite), z);
            }
        }

        private void ApplyZone(ZoneStep step, ZoneSpec z) {
            zones = step.State;
            if (!step.IsJustDone) {
                return;
            }
            Wallet.Add("gold", z.Gold);
            string extra = step.IsAllDone ? " · 숲 구역을 모두 밝혔어요!" + GiveClothes(Data.Zones.Reward) : "";
            Hud.Toast($"{z.Name} 완료! +{z.Gold}골드{extra}");
            Fx.Play("spawn", Map.Tile(z.CenterX, z.CenterY));
            Sfx.Play(Erth.Fx.SoundBank.Reward);
            RefreshZoneLabels();
            Save();
        }

        private void ResetSpringZones() {
            zones = ZoneService.ResetSpring(Data.Zones.List, zones);
        }

        // ---------- 바닥 표시 (지도 대신 숲에서 바로 보이게) ----------
        private void ShowZoneMarks(bool on) {
            if (on && zoneMarks == null) {
                BuildZoneMarks();
            }
            if (zoneMarks != null) {
                zoneMarks.SetActive(on);
            }
        }

        private void BuildZoneMarks() {
            zoneMarks = new GameObject("Zone Marks");
            zoneLabels.Clear();
            zoneTags.Clear();
            zoneFogs.Clear();
            var canvas = new PixelCanvas(8, 8);
            canvas.Rect(0, 0, 8, 2, Pal.Gold);
            canvas.Rect(0, 0, 2, 8, Pal.Gold);
            var corner = FileArt.ZoneStake() ?? canvas.ToSprite(new Vector2(0.5f, 0.5f));
            foreach (var z in Data.Zones.List) {
                Corner(corner, z.X0, z.Y0, false, false);
                Corner(corner, z.X1, z.Y0, true, false);
                Corner(corner, z.X0, z.Y1, false, true);
                Corner(corner, z.X1, z.Y1, true, true);
                if (z.Goal == ZoneGoal.Spring) {
                    AddMoon(z);
                    foreach (var side in new[] { -1f, 1f }) {
                        Corner(corner, z.CenterX + side, z.CenterY - 1f, side > 0f, false);
                        Corner(corner, z.CenterX + side, z.CenterY + 1f, side > 0f, true);
                    }
                }
                var go = new GameObject("Zone " + z.Id);
                go.transform.SetParent(zoneMarks.transform, false);
                go.transform.position = Map.Tile(z.CenterX, z.Y0 + 0.5f);
                var label = go.AddComponent<TextMesh>();
                label.font = Font;
                label.fontSize = 48;
                label.characterSize = 0.04f;
                label.anchor = TextAnchor.MiddleCenter;
                label.color = Pal.Gold;
                go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
                go.GetComponent<MeshRenderer>().sortingOrder = 29000;
                zoneLabels.Add(label);
                zoneTags.Add(AddTag(go.transform));
                zoneFogs.Add(AddFog(z));
            }
            RefreshZoneLabels();
        }

        private void Corner(Sprite sprite, float tx, float ty, bool flipX, bool flipY) {
            var sr = new GameObject("Corner").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(zoneMarks.transform, false);
            sr.transform.position = Map.Tile(tx, ty);
            sr.sprite = sprite;
            sr.flipX = flipX;
            sr.flipY = flipY;
            sr.sortingOrder = -25000;   // 바닥 바로 위
        }

        // 달빛 샘 가운데에 샘 그림 (파일이 없으면 그리지 않는다)
        private void AddMoon(ZoneSpec z) {
            var picture = FileArt.SpringMoon();
            if (picture == null) {
                return;
            }
            var sr = new GameObject("Moon Spring").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(zoneMarks.transform, false);
            sr.transform.position = Map.Tile(z.CenterX, z.CenterY);
            sr.sprite = picture;
            sr.sortingOrder = -24990;
        }

        // 이름표 그림은 글자 왼쪽에 붙는다 (글자 길이에 맞춰 RefreshZoneLabels 가 옮긴다)
        private SpriteRenderer AddTag(Transform label) {
            var picture = FileArt.ZoneNametag();
            if (picture == null) {
                return null;
            }
            var sr = new GameObject("Tag").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(label, false);
            sr.sprite = picture;
            sr.sortingOrder = 29000;
            return sr;
        }

        // 아직 열리지 않은 구역은 안개로 덮는다 (파일이 없으면 이름 대신 "잠긴 곳" 글자만)
        private GameObject AddFog(ZoneSpec z) {
            var picture = FileArt.ZoneFog();
            if (picture == null) {
                return null;
            }
            var fog = new GameObject("Fog " + z.Id);
            fog.transform.SetParent(zoneMarks.transform, false);
            // 같은 간격 격자는 스티커를 붙인 것처럼 보여서, 줄마다 반 칸 엇갈리고 자리 · 좌우를 조금씩 흩는다 (같은 구역은 늘 같은 모양)
            int row = 0;
            for (int y = z.Y0; y < z.Y1; y += FogStep, row++) {
                float stagger = row % 2 == 0 ? 0f : FogStep * 0.5f;
                for (int x = z.X0; x + stagger < z.X1; x += FogStep) {
                    int hash = (x * 73 + y * 151 + z.X0 * 31) & 0xFF;
                    var sr = new GameObject("Puff").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(fog.transform, false);
                    float jitterX = (hash % 7 - 3) * FogJitter;
                    float jitterY = (hash / 7 % 7 - 3) * FogJitter;
                    sr.transform.position = Map.Tile(x + 0.5f + stagger + jitterX, y + 0.5f + jitterY);
                    sr.sprite = picture;
                    sr.flipX = hash % 2 == 0;
                    sr.color = new Color(1f, 1f, 1f, FogAlpha);
                    sr.sortingOrder = -24980;
                }
            }
            return fog;
        }

        private void RefreshZoneLabels() {
            for (int i = 0; i < zoneLabels.Count && i < Data.Zones.List.Count; i++) {
                var z = Data.Zones.List[i];
                bool open = ZoneService.IsOpen(Data.Zones.List, zones, z.Id);
                zoneLabels[i].text = !open ? ZoneService.LockedName : zones.Of(z.Id).IsDone ? z.Name + " ✔" : z.Name;
                if (zoneFogs[i] != null) {
                    zoneFogs[i].SetActive(!open);
                }
                if (zoneTags[i] != null) {
                    var bounds = zoneLabels[i].GetComponent<MeshRenderer>().bounds;
                    zoneTags[i].transform.position = new Vector3(bounds.min.x - TagGap, zoneLabels[i].transform.position.y, 0f);
                }
            }
        }
    }
}
