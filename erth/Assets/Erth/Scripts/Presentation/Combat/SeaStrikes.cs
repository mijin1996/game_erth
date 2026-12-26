using Erth.Art;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.Combat {
    /// <summary>바다 공격 연출 둘: 예고선 뒤 직선 번개, 땅 위를 훑는 파도 (점프로 넘는다).</summary>
    public sealed class SeaStrikes : MonoBehaviour {
        private const float BoltHalfWidth = 0.45f;
        private const float BoltLength = 9f;
        private const float StrikeShow = 0.18f;
        private const float WaveHalfBand = 0.5f;
        private const float WaveLife = 6f;
        private const float WaveHeight = 12f;
        private const float WaveClear = 5f * Map.Px;
        private const float PictureWidthScale = 2f;   // 번개 그림 폭: 도트 두 배 (길이만 늘인다)
        private static Sprite square;

        private enum Kind { Bolt, Wave, Lane, Coin }

        private Kind kind;
        private SpriteRenderer sr;
        private Vector2 origin, dir;
        private float warn, age, speed;
        private bool hasStruck;
        private readonly bool[] hit = new bool[2];
        private const float CoinRadius = 1.3f;
        private float length = BoltLength;
        private bool usesPicture;

        private static Sprite Square() {
            if (square == null) {
                var canvas = new PixelCanvas(16, 16);
                canvas.Rect(0, 0, 16, 16, Color.white);
                square = canvas.ToSprite(new Vector2(0f, 0.5f));
            }
            return square;
        }

        /// <summary>예고선이 warn 초 보이다가 번개가 친다.</summary>
        public static void Bolt(Vector2 origin, Vector2 dir, float warn) {
            var s = Create("Bolt", Kind.Bolt, origin);
            s.dir = dir.normalized;
            s.warn = warn;
            s.sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(s.dir.y, s.dir.x) * Mathf.Rad2Deg);
            var picture = FileArt.LightningWarn();
            if (picture != null) {
                s.ShowPicture(picture);
            } else {
                s.Fit(0.12f, new Color(1f, 0.9f, 0.3f, 0.5f));
            }
        }

        /// <summary>세로로 그려진 번개 그림을 번개 길이만큼 늘여 방향에 맞춰 놓는다 (파일이 있을 때만).</summary>
        private void ShowPicture(Sprite picture) {
            usesPicture = true;
            sr.sprite = picture;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);   // 그림의 위쪽이 번개 방향
            sr.transform.localPosition = (Vector3)(dir * (BoltLength * 0.5f));   // 가운데 기준점이라 반 길이만큼 앞으로
            sr.transform.localScale = StretchScale(picture.bounds.size, BoltLength, PictureWidthScale);
            sr.color = new Color(1f, 1f, 1f, 0.65f);
        }

        /// <summary>세로 그림의 폭은 widthScale 배, 높이는 length 칸이 되게 하는 크기 배율.</summary>
        public static Vector3 StretchScale(Vector2 spriteSize, float length, float widthScale) {
            return new Vector3(widthScale, length / spriteSize.y, 1f);
        }

        /// <summary>돌진 예고선: warn 초 동안 길이만큼 깜빡이다 사라진다 (맞히지 않는다).</summary>
        public static void Lane(Vector2 origin, Vector2 dir, float warn, float lengthTiles) {
            var s = Create("Lane", Kind.Lane, origin);
            s.dir = dir.normalized;
            s.warn = warn;
            s.length = lengthTiles;
            s.sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(s.dir.y, s.dir.x) * Mathf.Rad2Deg);
            s.sr.transform.localScale = new Vector3(lengthTiles, 0.9f, 1f);
            s.sr.color = new Color(1f, 0.45f, 0.3f, 0.4f);
        }

        /// <summary>동전 낙하: 플레이어 자리와 둘레에 원이 깜빡이다 warn 초 뒤 떨어진다.</summary>
        public static void Coins(Vector2 center, float warn, int count) {
            var spots = Erth.Domain.Service.MarketCombatService.DropSpots(center.x, center.y, count, 2.2f);
            foreach (var (x, y) in spots) {
                var s = Create("Coin", Kind.Coin, new Vector2(x, y));
                s.warn = warn;
                s.sr.transform.localPosition = new Vector3(-CoinRadius, 0f, 0f);
                s.sr.transform.localScale = new Vector3(CoinRadius * 2f, CoinRadius * 1.2f, 1f);
                s.sr.color = new Color(1f, 0.85f, 0.25f, 0.4f);
            }
        }

        /// <summary>origin 에서 dir(좌우)으로 밀려가는 파도. 밀려가는 동안 땅에 있으면 맞는다.</summary>
        public static void Wave(Vector2 origin, Vector2 dir, float speedUnits) {
            Game.I?.Sfx.Play(Erth.Fx.SoundBank.TideWave);
            var s = Create("SeaWave", Kind.Wave, origin);
            s.dir = new Vector2(Mathf.Sign(dir.x), 0f);
            s.speed = speedUnits;
            s.sr.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            s.sr.transform.localScale = new Vector3(WaveHeight, WaveHalfBand * 2f, 1f);
            s.sr.transform.localPosition = new Vector3(0f, -1f, 0f);
            s.sr.color = new Color(0.55f, 0.85f, 1f, 0.55f);
            var picture = FileArt.Wave();
            if (picture != null) {
                s.StackWavePicture(picture, dir.x);
            }
        }

        /// <summary>가로 파도 그림을 띠 높이만큼 세로로 이어 붙인다. 그림이 있으면 색 막대는 숨긴다.</summary>
        private void StackWavePicture(Sprite picture, float sideX) {
            sr.enabled = false;
            float row = picture.bounds.size.y;
            int rows = WaveRowCount(WaveHeight, row);
            for (int i = 0; i < rows; i++) {
                var part = new GameObject("WaveRow").AddComponent<SpriteRenderer>();
                part.transform.SetParent(transform, false);
                part.transform.localPosition = new Vector3(0f, -1f + (i + 0.5f) * row, 0f);
                part.sprite = picture;
                part.flipX = sideX > 0f;   // 그림은 왼쪽으로 밀려가는 모양
                part.sortingOrder = sr.sortingOrder;
            }
        }

        /// <summary>그림 한 장 높이로 띠 높이를 덮으려면 몇 장이 드나 (그림 높이가 0이면 한 장).</summary>
        public static int WaveRowCount(float bandHeight, float spriteHeight) {
            return spriteHeight <= 0f ? 1 : Mathf.CeilToInt(bandHeight / spriteHeight);
        }

        private static SeaStrikes Create(string name, Kind kind, Vector2 origin) {
            var go = new GameObject(name);
            go.transform.position = origin;
            var s = go.AddComponent<SeaStrikes>();
            s.kind = kind;
            s.origin = origin;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            s.sr = body.AddComponent<SpriteRenderer>();
            s.sr.sprite = Square();
            s.sr.sortingOrder = 19000;
            return s;
        }

        private void Fit(float thickness, Color color) {
            sr.transform.localScale = new Vector3(BoltLength, thickness, 1f);
            sr.color = color;
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            age += Time.deltaTime;
            if (kind == Kind.Bolt) {
                UpdateBolt(g);
            } else if (kind == Kind.Lane) {
                UpdateLane();
            } else if (kind == Kind.Coin) {
                UpdateCoin(g);
            } else {
                UpdateWave(g);
            }
        }

        private void UpdateBolt(Game g) {
            if (!hasStruck) {
                // 예고선이 깜빡인다
                var c = sr.color;
                c.a = Mathf.FloorToInt(age * 16f) % 2 == 0 ? 0.65f : 0.3f;
                sr.color = c;
                if (age < warn) {
                    return;
                }
                hasStruck = true;
                age = 0f;
                var strike = FileArt.Lightning();
                if (usesPicture && strike != null) {
                    ShowPicture(strike);
                    sr.color = Color.white;
                } else {
                    Fit(BoltHalfWidth * 2f, new Color(1f, 0.97f, 0.55f, 0.95f));
                }
                g.Fx.Play("explode", origin + dir * 2f, 0f, null, 0, "thunder");   // 번개가 떨어지는 순간
                g.Cam.Shake(0.06f);
                for (int i = 0; i < g.Players.Length; i++) {
                    var p = g.Players[i];
                    if (p == null || p.Hidden || p.IsDown || hit[i]) {
                        continue;
                    }
                    Vector2 at = p.Position + Vector2.up * (3f * Map.Px);
                    if (SeaCombatService.IsInBolt(origin.x, origin.y, dir.x, dir.y, BoltLength, BoltHalfWidth, at.x, at.y)) {
                        hit[i] = true;
                        p.TakeDamage(1, origin);
                    }
                }
                return;
            }
            if (age >= StrikeShow) {
                Destroy(gameObject);
            }
        }

        private void UpdateLane() {
            var c = sr.color;
            c.a = Mathf.FloorToInt(age * 14f) % 2 == 0 ? 0.55f : 0.25f;
            sr.color = c;
            if (age >= warn) {
                Destroy(gameObject);
            }
        }

        private void UpdateCoin(Game g) {
            if (!hasStruck) {
                var c = sr.color;
                c.a = Mathf.FloorToInt(age * 14f) % 2 == 0 ? 0.55f : 0.25f;
                sr.color = c;
                if (age < warn) {
                    return;
                }
                hasStruck = true;
                age = 0f;
                sr.color = new Color(1f, 0.9f, 0.3f, 0.95f);
                g.Fx.Play("explode", origin);
                for (int i = 0; i < g.Players.Length; i++) {
                    var p = g.Players[i];
                    if (p != null && !p.Hidden && !p.IsDown && !hit[i]
                        && Erth.Domain.Service.MarketCombatService.IsInDrop(origin.x, origin.y, CoinRadius, p.Position.x, p.Position.y)) {
                        hit[i] = true;
                        p.TakeDamage(1, origin);
                    }
                }
                return;
            }
            if (age >= StrikeShow) {
                Destroy(gameObject);
            }
        }

        private void UpdateWave(Game g) {
            transform.position += (Vector3)(dir * speed * Time.deltaTime);
            for (int i = 0; i < g.Players.Length; i++) {
                var p = g.Players[i];
                if (p == null || p.Hidden || p.IsDown || hit[i]) {
                    continue;
                }
                float dy = p.Position.y - origin.y;
                if (dy < -1f || dy > WaveHeight) {
                    continue;
                }
                if (SeaCombatService.WaveHits(transform.position.x, WaveHalfBand, p.Position.x, p.Z, WaveClear)) {
                    hit[i] = true;
                    p.TakeDamage(1, transform.position);
                }
            }
            if (age > WaveLife) {
                Destroy(gameObject);
            }
        }
    }
}
