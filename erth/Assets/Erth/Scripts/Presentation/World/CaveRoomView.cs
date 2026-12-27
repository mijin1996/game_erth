using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    /// <summary>틈새 동굴 방 하나의 바닥 · 벽 · 가시 · 문 · 나가는 문 · 채집 자리. 방에 들어올 때 만들고 나갈 때 지운다 (규칙은 Game.Cave 가 정한다).</summary>
    public sealed class CaveRoomView : MonoBehaviour {
        private const int GroundOrder = -30000;
        private const int MarkOrder = -29000;
        private const float ExitTilesFromEntry = 2.6f;
        private static readonly Color Floor = new Color32(0x4a, 0x45, 0x60, 0xff);
        private static readonly Color Wall = new Color32(0x2c, 0x29, 0x40, 0xff);
        private static readonly Color DoorClosedTint = new Color(0.45f, 0.42f, 0.55f, 1f);
        private static readonly Color ExitTint = new Color(0.8f, 0.9f, 1f, 1f);

        private readonly List<SpriteRenderer> spikes = new List<SpriteRenderer>();
        private readonly List<GameObject> spots = new List<GameObject>();
        private SpriteRenderer door;
        private int spikeState = -1;

        public Vector2 DoorPosition { get; private set; }
        public Vector2 ExitPosition { get; private set; }

        public static CaveRoomView Build(Transform parent, Game g, CaveRoomSpec room, RegionSpec region) {
            var go = new GameObject(SceneNames.CaveRoom);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<CaveRoomView>();
            view.Make(g, room, region);
            return view;
        }

        private void Make(Game g, CaveRoomSpec room, RegionSpec region) {
            var floor = FileArt.TileGround("cave") ?? Flat(Floor);
            var wall = FileArt.TileCaveWall() ?? Flat(Wall);
            for (int ty = 0; ty < region.Height; ty++) {
                for (int tx = 0; tx < region.Width; tx++) {
                    bool isFloor = InAny(region.Land, tx, ty);
                    Tile(g.RegionTile(region, tx + 0.5f, ty + 0.5f), isFloor ? floor : wall, GroundOrder);
                }
            }
            foreach (var area in room.Traps) {
                for (int ty = area.Y0; ty < area.Y1; ty++) {
                    for (int tx = area.X0; tx < area.X1; tx++) {
                        var sr = Tile(g.RegionTile(region, tx + 0.5f, ty + 0.5f), FileArt.CaveSpike(0) ?? floor, MarkOrder);
                        spikes.Add(sr);
                    }
                }
            }
            DoorPosition = g.RegionTile(region, room.Door.X, room.Door.Y);
            ExitPosition = g.RegionTile(region, room.Entry.X - ExitTilesFromEntry, room.Entry.Y);
            door = Prop(DoorPosition, FileArt.CaveDoor(), DoorClosedTint, "Door");
            Prop(ExitPosition, FileArt.CaveDoor(), ExitTint, "Exit");
            foreach (var s in room.Spots) {
                spots.Add(SpotObject(g, region, room, s, spots.Count));
            }
            SetDoorOpen(false);
            SetTrap(0);
        }

        // 채집 자리 그림: 상자 방은 상자, 샘 방은 첫 자리가 샘, 나머지는 야간 재료 지점
        private static GameObject SpotObject(Game g, RegionSpec region, CaveRoomSpec room, GridPoint at, int index) {
            Sprite sprite = room.Rule == CaveRules.Chest ? FileArt.CaveChest()
                : room.Rule == CaveRules.Spring && index == 0 ? FileArt.CaveSpring()
                : FileArt.NightSpot(g.CurrentSeason);
            var go = new GameObject("Spot_" + index);
            go.transform.position = g.RegionTile(region, at.X, at.Y);
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            go.AddComponent<YSort>();
            DepthLook.Shade(go, false);
            return go;
        }

        private SpriteRenderer Prop(Vector2 pos, Sprite sprite, Color tint, string name) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos + Vector2.up * (sprite != null ? -sprite.bounds.min.y : 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            go.AddComponent<YSort>().isStatic = true;
            return sr;
        }

        private SpriteRenderer Tile(Vector2 pos, Sprite sprite, int order) {
            var go = new GameObject("T");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>가시 모양: 0 꺼짐 · 1 곧 켜짐 · 2 켜짐.</summary>
        public void SetTrap(int state) {
            if (state == spikeState) {
                return;
            }
            spikeState = state;
            var sprite = FileArt.CaveSpike(state);
            foreach (var sr in spikes) {
                if (sprite != null) {
                    sr.sprite = sprite;
                }
                sr.color = sprite != null ? Color.white : state == 2 ? new Color(0.85f, 0.84f, 0.92f) : state == 1 ? new Color(0.85f, 0.44f, 0.48f) : Color.white;
            }
        }

        public void SetDoorOpen(bool isOpen) {
            door.color = isOpen ? Color.white : DoorClosedTint;
        }

        public void RemoveSpot(int index) {
            if (index >= 0 && index < spots.Count && spots[index] != null) {
                Destroy(spots[index]);
            }
        }

        private void OnDestroy() {
            foreach (var s in spots) {
                if (s != null) {
                    Destroy(s);
                }
            }
        }

        private static bool InAny(IReadOnlyList<GridArea> areas, int tx, int ty) {
            foreach (var a in areas) {
                if (tx >= a.X0 && tx < a.X1 && ty >= a.Y0 && ty < a.Y1) {
                    return true;
                }
            }
            return false;
        }

        private static Sprite Flat(Color color) {
            var canvas = new PixelCanvas(16, 16);
            canvas.Rect(0, 0, 16, 16, color);
            return canvas.ToSprite(new Vector2(0.5f, 0.5f));
        }
    }
}
