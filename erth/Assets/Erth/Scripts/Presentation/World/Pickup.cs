using System.Collections.Generic;
using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>튀어나와 통통 튀다가 가까운 플레이어에게 빨려 들어가는 코인·재료.</summary>
    public sealed class Pickup : MonoBehaviour {
        private static readonly List<Pickup> Live = new List<Pickup>();

        private string res;
        private int amount;
        private Vector2 velocity;
        private float z, vz, age;
        private SpriteRenderer sr;

        public static void Spawn(Vector2 pos, string res, int amount) {
            var go = new GameObject("Pickup_" + res);
            go.transform.position = pos;
            var p = go.AddComponent<Pickup>();
            p.res = res;
            p.amount = amount;
            float a = Random.value * Mathf.PI * 2f;
            p.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(20f, 50f) * Map.Px;
            p.z = 2f * Map.Px;
            p.vz = Random.Range(60f, 100f) * Map.Px;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            p.sr = body.AddComponent<SpriteRenderer>();
            p.sr.sprite = WorldArt.Pickup(res);
            go.AddComponent<YSort>();
        }

        private void OnEnable() {
            Live.Add(this);
        }

        private void OnDisable() {
            Live.Remove(this);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            age += dt;
            if (z > 0f || vz > 0f) {
                vz -= 300f * Map.Px * dt;
                z += vz * dt;
                if (z < 0f) {
                    z = 0f;
                    vz = -vz * 0.4f;
                    if (vz < 15f * Map.Px) {
                        vz = 0f;
                    }
                }
            }
            Vector2 pos = (Vector2)transform.position + velocity * dt;
            velocity *= Mathf.Pow(0.92f, dt * 60f);
            if (age > 0.45f) {
                var p = g.NearestActive(pos);
                if (p != null) {
                    Vector2 to = p.Position - pos;
                    float d = to.magnitude;
                    if (d < 56f * Map.Px) {
                        velocity += to.normalized * (900f * Map.Px * dt);
                    }
                    if (d < 7f * Map.Px) {
                        g.Wallet.Add(res, amount);
                        if (res == "wood") {
                            g.CountRequest(Erth.Domain.Model.RequestKind.Wood, amount);
                        } else if (res == "stone") {
                            g.CountRequest(Erth.Domain.Model.RequestKind.Stone, amount);
                        }
                        g.Fx.Play(res == "gold" ? "coin" : "pick", pos);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            transform.position = pos;
            float bobble = z > 0f ? 0f : Mathf.Round(Mathf.Sin(Time.time * 6f + pos.x * 10f)) * Map.Px;
            sr.transform.localPosition = new Vector3(0f, z + bobble, 0f);
            if (age > 30f) {
                Destroy(gameObject);
            }
        }

        public static void ClearAll() {
            foreach (var p in Live.ToArray()) {
                Destroy(p.gameObject);
            }
        }
    }
}
