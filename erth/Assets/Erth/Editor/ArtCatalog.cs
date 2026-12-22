using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// 게임이 쓰는 모든 고정 스프라이트를 코드로 한 번씩 그려 (키 → 스프라이트)로 모은다.
    /// 키는 SpriteStore가 알려 주므로 여기서 이름을 따로 짓지 않는다.
    /// 주인공은 부품 그림으로 따로 굽고(AssetBaker), 파티클은 굽지 않는다.
    /// </summary>
    public static class ArtCatalog {
        public static IReadOnlyDictionary<string, Sprite> GenerateAll(GameConfig config) {
            var art = new Dictionary<string, Sprite>();
            void Collect(string key, Sprite sprite) {
                art[key] = sprite;
            }
            bool preferFiles = SpriteStore.PreferFiles;
            SpriteStore.PreferFiles = false;
            SpriteStore.Clear();
            SpriteStore.Generated += Collect;
            try {
                DrawEverything(config);
            } finally {
                SpriteStore.Generated -= Collect;
                SpriteStore.PreferFiles = preferFiles;
                SpriteStore.Clear();
            }
            return art;
        }

        private static void DrawEverything(GameConfig c) {
            WorldArt.Ground(c.World, false);
            WorldArt.Ground(c.World, true);
            WorldArt.Tree();
            WorldArt.Rock();
            WorldArt.Stump();
            WorldArt.Ruin();
            WorldArt.Cave();
            WorldArt.RiftScar();
            WorldArt.Arrow();
            WorldArt.Pixel();
            WorldArt.Marker();
            Frames(4, f => WorldArt.Rift(f));
            Frames(3, f => WorldArt.Campfire(f));
            Frames(2, f => WorldArt.Boss(f));
            Frames(2, f => WorldArt.Grandma(f));
            Frames(2, f => {
                WorldArt.Bori(f, false);
                WorldArt.Bori(f, true);
            });
            Frames(3, f => WorldArt.Bullet(f));
            foreach (var enemy in c.Enemies) {
                if (enemy.IsBoss) {
                    continue;
                }
                Frames(2, f => {
                    WorldArt.Slime(enemy.Id, f, false);
                    WorldArt.Slime(enemy.Id, f, true);
                });
            }
            foreach (var res in WalletService.Kinds) {
                WorldArt.Pickup(res);
            }
            foreach (var b in c.Buildings) {
                for (int level = 1; level <= b.MaxLevel; level++) {
                    WorldArt.Building(b.Id, level);
                }
            }
            foreach (var e in c.Magic.Elements) {
                SpellArt.Projectile(e);
                SpellArt.MarkOrb(e);
            }
            HeroArt.Shadow();
            foreach (var w in c.Weapons) {
                HeroArt.WeaponIdle(w.Id);
            }
        }

        private static void Frames(int count, Action<int> draw) {
            for (int f = 0; f < count; f++) {
                draw(f);
            }
        }
    }
}
