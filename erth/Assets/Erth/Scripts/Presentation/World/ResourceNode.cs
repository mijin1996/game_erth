using System.Collections.Generic;
using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>나무(나무 재료)와 바위(돌). 세 번 치면 부서지고 잠시 뒤 다시 자란다.</summary>
    public sealed class ResourceNode : MonoBehaviour {
        public static readonly List<ResourceNode> All = new List<ResourceNode>();

        private const int MaxHits = 3;
        private const float RespawnSeconds = 15f;

        public bool IsTree { get; private set; }
        public bool Active { get; private set; } = true;
        public Vector2 HitPoint => (Vector2)transform.position + Vector2.up * 0.25f;

        private int hp = MaxHits;
        private float respawn;
        private float shake;
        private SpriteRenderer sr;

        public static ResourceNode Create(Transform parent, Vector2 pos, bool tree) {
            var go = new GameObject(tree ? "Tree" : "Rock");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var n = go.AddComponent<ResourceNode>();
            n.IsTree = tree;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            n.sr = body.AddComponent<SpriteRenderer>();
            n.sr.sprite = tree ? WorldArt.Tree() : WorldArt.Rock();
            go.AddComponent<YSort>().isStatic = true;
            DepthLook.Shade(go, true);
            return n;
        }

        private void OnEnable() {
            All.Add(this);
        }

        private void OnDisable() {
            All.Remove(this);
        }

        public void Hit(int damage) {
            var g = Game.I;
            if (!Active) {
                return;
            }
            hp -= damage;
            shake = 0.15f;
            g.Fx.Play(IsTree ? "chopTree" : "chopRock", HitPoint);
            if (hp > 0) {
                return;
            }
            Active = false;
            respawn = RespawnSeconds;
            sr.sprite = WorldArt.Stump();
            g.Fx.Play(IsTree ? "breakTree" : "breakRock", HitPoint);
            string res = IsTree ? "wood" : "stone";
            int count = 3 + g.Village.GatherBonus(res);
            for (int i = 0; i < count; i++) {
                Pickup.Spawn(transform.position, res, 1);
            }
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            if (shake > 0f) {
                shake -= dt;
                sr.transform.localPosition = new Vector3(Mathf.FloorToInt(Time.time * 40f) % 2 == 0 ? Map.Px : -Map.Px, 0f, 0f);
            } else {
                float sway = IsTree ? Mathf.Round(Mathf.Sin(Time.time * 1.5f + transform.position.x) * 0.6f) * Map.Px : 0f;
                sr.transform.localPosition = new Vector3(sway, 0f, 0f);
            }
            if (!Active && (respawn -= dt) <= 0f) {
                Active = true;
                hp = MaxHits;
                sr.sprite = IsTree ? WorldArt.Tree() : WorldArt.Rock();
                g.Fx.Sparkle(HitPoint, new Color(0.48f, 0.83f, 0.42f));
            }
        }
    }
}
