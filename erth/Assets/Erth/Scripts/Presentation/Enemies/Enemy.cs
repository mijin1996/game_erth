using System.Collections.Generic;
using Erth.Art;
using Erth.Combat;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.World;
using UnityEngine;

namespace Erth.Enemies {
    /// <summary>잿방울·불잿방울·수호자. 상태: 배회 → 발견(!) → 추격 → 차지 → 발사.</summary>
    public sealed class Enemy : MonoBehaviour, IDamageable {
        public static readonly List<Enemy> All = new List<Enemy>();

        private enum State {
            Idle,
            Alert,
            Chase,
            Charge,
            Fight,
            Dash
        }

        public EnemySpec Def { get; private set; }
        public int Hp { get; private set; }
        public bool IsBoss => Def.IsBoss;
        public Vector2 Position => transform.position;
        public bool Charging => state == State.Charge;
        public int Palette => IsBoss ? 2 : Def.Pattern == BulletPattern.Ring8 ? 1 : 0;

        /// <summary>마법 속성 표식 (도메인 상태). 다른 속성이 닿으면 조합이 터진다.</summary>
        public ElementMark Mark { get; } = new ElementMark();

        private float slowUntil, slowAmount;
        private SpriteRenderer markRenderer;

        /// <summary>둔화: 이동·발사가 (1-amount)배로 느려진다.</summary>
        public void Slow(float seconds, float amount) {
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
            slowAmount = Mathf.Max(amount, Time.time < slowUntil ? slowAmount : 0f);
        }

        private float SpeedFactor => Time.time < slowUntil ? 1f - Mathf.Clamp01(slowAmount) : 1f;

        private float protectionSpeed = 1f;   // 초반 보호로 태어난 몬스터는 계속 느리다
        private bool isInvader;
        private float shootScale = 1f;

        /// <summary>침공 몬스터: 할 일이 없으면 마을로 향한다.</summary>
        public void MakeInvader() {
            isInvader = true;
        }

        public bool IsElite { get; private set; }

        /// <summary>엘리트: 체력 배수, 1.5배 크기, 탄 2배. 마을로 보내려면 MakeInvader 도 부른다.</summary>
        public void MakeElite(float hpMultiplier) {
            IsElite = true;
            Hp = Mathf.RoundToInt(Hp * hpMultiplier);
            shootScale = 0.5f;
            transform.localScale = Vector3.one * 1.5f;
        }

        /// <summary>하루 사건의 황금 잿방울: 체력 배수, 금빛.</summary>
        public void MakeGolden(int hpRate) {
            IsGolden = true;
            Hp *= Mathf.Max(1, hpRate);
        }

        public bool IsGolden { get; private set; }
        private TalentId? lastCredit;
        /// <summary>황금 잿방울의 빛깔. 골드 글자 · 반짝임도 같은 색을 쓴다.</summary>
        public static readonly Color GoldenGlow = new Color(1f, 0.85f, 0.25f);

        /// <summary>연습 침공: 마을로 오되 탄은 드물게.</summary>
        public void MakePractice(float shootRate) {
            MakeInvader();
            shootScale = Mathf.Max(1f, shootRate);
        }

        private State state = State.Idle;
        private float stateTimer, shootTimer, hitTimer, bob;
        private int phase;
        private Vector2 wander;
        private Vector2 dashDir;
        private Vector2 home;
        private SpriteRenderer sr;

        public static Enemy Spawn(EnemySpec def, Vector2 pos) {
            var go = new GameObject(def.Id);
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.Def = def;
            e.Hp = DifficultyService.MonsterHp(Game.I.DifficultyRule, def.Hp, def.IsBoss);
            if (!def.IsBoss) {
                e.Hp = EarlyProtectionService.MonsterHp(e.Hp, Game.I.IsEarlyProtected);
                e.protectionSpeed = EarlyProtectionService.SpeedScale(Game.I.IsEarlyProtected);
            }
            e.home = pos;
            e.shootTimer = 0.5f;
            e.bob = Random.value * 6f;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            e.sr = body.AddComponent<SpriteRenderer>();
            var markGo = new GameObject("Mark");
            markGo.transform.SetParent(go.transform, false);
            markGo.transform.localPosition = new Vector3(0f, MarkHeight(def.IsBoss), 0f);
            e.markRenderer = markGo.AddComponent<SpriteRenderer>();
            e.markRenderer.sortingOrder = 29000;
            go.AddComponent<YSort>();
            DepthLook.Shade(go, false);
            e.RefreshSprite();
            return e;
        }

        private void OnEnable() {
            All.Add(this);
        }

        private void OnDisable() {
            ClearDecoys();
            All.Remove(this);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime * SpeedFactor * protectionSpeed;
            hitTimer -= Time.deltaTime;
            bob += dt;
            var target = g.NearestActive(Position);
            float d = target == null ? 9999f : Vector2.Distance(target.Position, Position) / Map.Px;
            if (IsBoss) {
                UpdateBoss(g, target, d, dt);
            } else {
                UpdateRegular(g, target, d, dt);
            }
            RefreshSprite();
        }

        private void UpdateRegular(Game g, Player.PlayerController target, float d, float dt) {
            var before = Position;
            if (target == null && state != State.Idle) {
                state = State.Idle;
                stateTimer = 0f;
            }
            switch (state) {
                case State.Idle:
                    if ((stateTimer -= dt) <= 0f) {
                        stateTimer = Random.Range(1f, 2.5f);
                        wander = Random.insideUnitCircle.normalized * (12f * Map.Px);
                    }
                    if (isInvader) {
                        Vector2 march = (g.Map.Fire - Position).normalized;
                        transform.position = Position + march * Def.Speed * Map.Px * dt;
                    } else {
                        transform.position = Position + wander * dt;
                    }
                    if (d < Def.AggroRange) {
                        state = State.Alert;
                        stateTimer = 0.45f;
                        g.Fx.Play("alert", Position);
                    }
                    break;
                case State.Alert:
                    if ((stateTimer -= dt) <= 0f) {
                        state = State.Chase;
                        shootTimer = 0.4f;
                    }
                    break;
                case State.Chase:
                    if (d > 14f) {
                        Vector2 dir = (target.Position - Position).normalized;
                        transform.position = Position + dir * Def.Speed * Map.Px * dt;
                    }
                    if ((shootTimer -= dt) <= 0f && d < Def.ShootRange) {
                        state = State.Charge;
                        stateTimer = Def.ChargeSeconds;
                        g.Fx.Play("charge", Position, 0f, null, Palette, ChargeSound(Def.Pattern));
                        if (Def.Pattern == BulletPattern.Lightning) {
                            SeaStrikes.Bolt(Position + Vector2.up * (4f * Map.Px), target.Position - Position, Def.ChargeSeconds);
                        } else if (Def.Pattern == BulletPattern.Charge) {
                            dashDir = (target.Position - Position).normalized;
                            SeaStrikes.Lane(Position, dashDir, Def.ChargeSeconds, DashLength(Def));
                        }
                    }
                    if (d > Def.LoseRange) {
                        state = State.Idle;
                    }
                    break;
                case State.Charge:
                    if ((stateTimer -= dt) <= 0f) {
                        g.Fx.Play("muzzle", Position, 0f, null, Palette);
                        if (Def.Pattern == BulletPattern.Charge) {
                            state = State.Dash;
                            stateTimer = DashSeconds;
                            break;
                        }
                        BulletPatterns.Fire(this, target.Position, Time.time, 0, false);
                        state = State.Chase;
                        shootTimer = Def.ShootInterval * shootScale * (g.DayNight.IsNight ? g.Data.Rules.NightShootMultiplier : 1f);
                    }
                    break;
                case State.Dash:
                    transform.position = Position + dashDir * Def.BulletSpeed * Map.Px * dt;
                    if ((stateTimer -= dt) <= 0f) {
                        state = State.Chase;
                        shootTimer = Def.ShootInterval * shootScale;
                    }
                    break;
            }
            if (g.IsInCave) {
                transform.position = g.ClampMove(before, Position);   // 동굴 벽은 몬스터도 못 지난다
            } else if (g.IsAway) {
                transform.position = g.ClampFlying(Position);
            } else {
                KeepInForest(g);
            }
            if (target != null && d < 9f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        private void UpdateTurtle(Game g, Player.PlayerController target, float d, float dt) {
            if (target == null || !g.IsInBossArena(target.Position)) {
                state = State.Idle;
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = 1.5f;
                g.Fx.Play("boss", Position);
            }
            if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    bool rage = Hp < Def.Hp / 2;
                    g.Fx.Play("muzzle", Position, 0f, null, Palette, Erth.Fx.SoundBank.Cannon);   // 바다 보스의 대포
                    if (SeaCombatService.AttackOf(phase) == TurtleAttack.Wave) {
                        SeaStrikes.Wave(Position, Vector2.left, Def.BulletSpeed * Map.Px * (rage ? 1.3f : 1f));
                    } else {
                        BulletPatterns.Fire(this, target.Position, Time.time, phase, rage);
                    }
                    phase++;
                    state = State.Fight;
                    shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                }
            } else if ((shootTimer -= dt) <= 0f) {
                state = State.Charge;
                stateTimer = Def.ChargeSeconds;
                g.Fx.Play("charge", Position, 0f, null, Palette);
            }
            if (d < 24f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        // 번개 도깨비불 · 갑옷 멧돼지는 전용 예고음, 나머지는 이펙트 기본음(charge)
        private static string ChargeSound(BulletPattern pattern) {
            return pattern == BulletPattern.Lightning ? Erth.Fx.SoundBank.ThunderWarn
                : pattern == BulletPattern.Charge ? Erth.Fx.SoundBank.ChargeWarn
                : null;
        }

        private const string WraithId = "wraith";
        private const string TwinWispBossId = "twinwisp";
        private const float DashSeconds = 0.55f;

        // 돌진이 가는 거리(칸): 예고선 길이와 같아야 정직하다
        private static float DashLength(EnemySpec def) => def.BulletSpeed * DashSeconds / 16f;

        /// <summary>저울 도깨비: 동전 낙하(예고 원 뒤에 떨어짐)와 돌진(예고선 뒤에 한 줄로 달림)을 번갈아 한다.</summary>
        private void UpdateScaleBoss(Game g, Player.PlayerController target, float d, float dt) {
            if (target == null || !g.IsInBossArena(target.Position)) {
                state = State.Idle;
                transform.position = Vector2.MoveTowards(Position, home, 30f * Map.Px * dt);
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = 1.5f;
                g.Fx.Play("boss", Position);
            }
            bool rage = Hp < Def.Hp / 2;
            if (state == State.Dash) {
                transform.position = g.ClampToBossArena(Position + dashDir * Def.BulletSpeed * Map.Px * (rage ? 1.25f : 1f) * dt);
                if ((stateTimer -= dt) <= 0f) {
                    state = State.Fight;
                    shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                }
            } else if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    g.Fx.Play("muzzle", Position, 0f, null, Palette);
                    if (MarketCombatService.AttackOf(phase) == MarketAttack.Dash) {
                        state = State.Dash;
                        stateTimer = DashSeconds;
                    } else {
                        state = State.Fight;
                        shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                    }
                    phase++;
                }
            } else {
                transform.position = Vector2.MoveTowards(Position, home, 20f * Map.Px * dt);
                if ((shootTimer -= dt) <= 0f) {
                    state = State.Charge;
                    stateTimer = Def.ChargeSeconds;
                    g.Fx.Play("charge", Position, 0f, null, Palette);
                    if (MarketCombatService.AttackOf(phase) == MarketAttack.Dash) {
                        dashDir = (target.Position - Position).normalized;
                        SeaStrikes.Lane(Position, dashDir, Def.ChargeSeconds, DashLength(Def) * (rage ? 1.25f : 1f));
                    } else {
                        SeaStrikes.Coins(target.Position, Def.ChargeSeconds, rage ? 5 : 3);
                    }
                }
            }
            if (d < 24f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        // ---------- 눈먼 광대 ----------
        private const float ClownRx = 4f, ClownRy = 3f;
        private const float VolleyGap = 0.35f;
        private readonly List<GameObject> decoys = new List<GameObject>();
        private GameObject clownShadow;
        private int volleyLeft;
        private float volleyTimer;

        /// <summary>눈먼 광대: 주기마다 진짜와 분신 셋이 네 자리에 서고(진짜만 그림자), 자리를 바꾼 뒤 도는 탄막 고리를 쏜다.</summary>
        private void UpdateClownBoss(Game g, Player.PlayerController target, float d, float dt) {
            if (target == null || !g.IsInBossArena(target.Position)) {
                state = State.Idle;
                ClearDecoys();
                transform.position = Vector2.MoveTowards(Position, home, 30f * Map.Px * dt);
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = 1.2f;
                g.Fx.Play("boss", Position, 0f, null, 0, Erth.Fx.SoundBank.ClownLaugh);
                ShuffleFigures(g);
            }
            bool rage = Hp < Def.Hp / 2;
            if (volleyLeft > 0) {
                if ((volleyTimer -= dt) <= 0f) {
                    volleyLeft--;
                    volleyTimer = VolleyGap * (rage ? 0.75f : 1f);
                    g.Fx.Play("muzzle", Position, 0f, null, Palette);
                    BulletPatterns.Fire(this, target.Position, Time.time, FestivalCombatService.VolleyRings - volleyLeft - 1, rage);
                }
            } else if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    state = State.Fight;
                    volleyLeft = FestivalCombatService.VolleyRings;
                    volleyTimer = 0f;
                    shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                }
            } else if ((shootTimer -= dt) <= 0f) {
                phase++;
                state = State.Charge;
                stateTimer = Def.ChargeSeconds;
                ShuffleFigures(g);
                g.Fx.Play("charge", Position, 0f, null, Palette);
            }
            if (d < 24f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        // 진짜가 선 자리를 정하고 나머지 자리에 분신(그림자 없음)을 세운다
        private void ShuffleFigures(Game g) {
            ClearDecoys();
            var region = g.CurrentRegion;
            var a = region.BossArena;
            var center = g.RegionTile(region, (a.X0 + a.X1) / 2f, (a.Y0 + a.Y1) / 2f);
            var spots = FestivalCombatService.FigureSpots(ClownRx, ClownRy, FestivalCombatService.Figures);
            int real = FestivalCombatService.RealIndex(phase, spots.Count);
            for (int i = 0; i < spots.Count; i++) {
                var at = center + new Vector2(spots[i].X, spots[i].Y);
                if (i == real) {
                    transform.position = at;
                } else {
                    decoys.Add(MakeDecoy(at));
                }
            }
            if (clownShadow == null) {
                clownShadow = new GameObject("Shadow");
                clownShadow.transform.SetParent(transform, false);
                var s = clownShadow.AddComponent<SpriteRenderer>();
                s.sprite = HeroArt.Shadow();
                s.sortingOrder = -1;
            }
        }

        private GameObject MakeDecoy(Vector2 at) {
            var go = new GameObject("Decoy");
            go.transform.position = at;
            var r = new GameObject("Body");
            r.transform.SetParent(go.transform, false);
            var dsr = r.AddComponent<SpriteRenderer>();
            dsr.sprite = sr.sprite;
            dsr.color = sr.color;
            go.AddComponent<YSort>();
            return go;
        }

        private void ClearDecoys() {
            foreach (var go in decoys) {
                if (go != null) {
                    Destroy(go);
                }
            }
            decoys.Clear();
        }

        /// <summary>잿빛 왕: 앞 네 보스의 공격(부채탄 · 고리탄 · 동전 · 회전탄)을 차례로 한다. 자리는 Game 이 정한다(걸어오기).</summary>
        private void UpdateKingBoss(Game g, Player.PlayerController target, float d, float dt) {
            if (target == null || !g.IsInBossArena(target.Position)) {
                state = State.Idle;
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = 1.5f;
                g.Fx.Play("boss", Position);
            }
            bool rage = Hp < Def.Hp / 2;
            if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    g.Fx.Play("muzzle", Position, 0f, null, Palette);
                    if (FinalService.AttackOf(phase) != FinalAttack.Coins) {
                        BulletPatterns.Fire(this, target.Position, Time.time, phase, rage);
                    }
                    phase++;
                    state = State.Fight;
                    shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                }
            } else if ((shootTimer -= dt) <= 0f) {
                state = State.Charge;
                stateTimer = Def.ChargeSeconds;
                g.Fx.Play("charge", Position, 0f, null, Palette);
                if (FinalService.AttackOf(phase) == FinalAttack.Coins) {
                    SeaStrikes.Coins(target.Position, Def.ChargeSeconds, rage ? 5 : 3);
                }
            }
            if (d < 24f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        private void UpdateBoss(Game g, Player.PlayerController target, float d, float dt) {
            if (Def.IsFinalBoss) {
                UpdateKingBoss(g, target, d, dt);
                return;
            }
            if (Def.IsFestivalBoss) {
                UpdateClownBoss(g, target, d, dt);
                return;
            }
            if (Def.IsCaveBoss) {
                UpdateCaveBoss(g, target, d, dt);
                return;
            }
            if (Def.IsSeaBoss) {
                UpdateTurtle(g, target, d, dt);
                return;
            }
            if (Def.IsMarketBoss) {
                UpdateScaleBoss(g, target, d, dt);
                return;
            }
            bool someoneInArena = false;
            foreach (var p in g.ActivePlayers()) {
                if (p.Position.x > g.Data.World.BossX) {
                    someoneInArena = true;
                }
            }
            if (target == null || !someoneInArena) {
                state = State.Idle;
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = 1.5f;
                g.Fx.Play("boss", Position);
            }
            transform.position = home + new Vector2(Mathf.Sin(Time.time * 0.4f) * 20f, Mathf.Sin(Time.time * 0.7f) * 70f) * Map.Px;
            if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    bool rage = Hp < Def.Hp / 2;
                    phase++;
                    g.Fx.Play("muzzle", Position, 0f, null, Palette);
                    BulletPatterns.Fire(this, target.Position, Time.time, phase, rage);
                    state = State.Fight;
                    shootTimer = Def.ShootInterval * (rage ? 0.65f : 1f);
                }
            } else if ((shootTimer -= dt) <= 0f) {
                state = State.Charge;
                stateTimer = Def.ChargeSeconds;
                g.Fx.Play("charge", Position, 0f, null, Palette);
            }
            if (d < 22f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        /// <summary>동굴 중간 보스: 제자리에서 살짝 떠다니며 고리 ↔ 부채꼴(또는 부채꼴 ↔ 8방향)을 번갈아 쏜다. 화나면(체력 절반) 더 빠르고 많다.</summary>
        private void UpdateCaveBoss(Game g, Player.PlayerController target, float d, float dt) {
            if (target == null) {
                state = State.Idle;
                return;
            }
            if (state == State.Idle) {
                state = State.Fight;
                shootTimer = CaveBossFirstShot;
                g.Fx.Play("boss", Position);
            }
            transform.position = home + new Vector2(Mathf.Sin(Time.time * 0.6f + home.y) * CaveBossSway, Mathf.Sin(Time.time * 0.9f + home.x) * CaveBossSway * 0.6f) * Map.Px;
            bool rage = Hp < Def.Hp / 2;
            if (state == State.Charge) {
                if ((stateTimer -= dt) <= 0f) {
                    g.Fx.Play("muzzle", Position, 0f, null, Palette);
                    BulletPatterns.Fire(this, target.Position, Time.time, phase, rage);
                    phase++;
                    state = State.Fight;
                    shootTimer = Def.ShootInterval * (rage ? 0.7f : 1f);
                }
            } else if ((shootTimer -= dt) <= 0f) {
                state = State.Charge;
                stateTimer = Def.ChargeSeconds;
                g.Fx.Play("charge", Position, 0f, null, Palette);
            }
            if (d < 22f) {
                target.TakeDamage(Def.ContactDamage, Position);
            }
        }

        private const float CaveBossFirstShot = 1.5f;
        private const float CaveBossSway = 10f;

        private void KeepInForest(Game g) {
            Vector2 p = Position;
            float maxX = g.Village.GateOpen ? g.Map.Width - 1f : g.Data.World.GateX - 8f * Map.Px;
            p.x = Mathf.Clamp(p.x, 18f, maxX);
            p.y = Mathf.Clamp(p.y, 1.5f, g.Map.Height - 1.5f);
            transform.position = p;
        }

        public void TakeDamage(int amount, Vector2 from) {
            TakeDamage(amount, from, 7f);
        }

        /// <summary>
        /// knockbackPx: 맞고 밀려나는 거리(픽셀). 수호자는 밀리지 않는다.
        /// credit: 처치하면 어느 재능이 오르나 (플레이어가 아닌 공격은 null).
        /// </summary>
        public void TakeDamage(int amount, Vector2 from, float knockbackPx, TalentId? credit = null) {
            var g = Game.I;
            if (Hp <= 0) {
                return;
            }
            if (Def.IsFinalBoss && g.IsKingShielded) {
                g.Fx.Play("hit", Position);
                g.Fx.FloatText(Position + Vector2.up * 0.4f, "방어막", new Color(0.6f, 0.85f, 1f));
                return;
            }
            lastCredit = credit ?? lastCredit;
            Hp -= amount;
            hitTimer = 0.12f;
            g.Cam.HitStop(0.035f);
            Vector2 dir = (Position - from).normalized;
            g.Fx.Play("hit", Position, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            g.Fx.FloatText(Position + Vector2.up * 0.4f, amount.ToString(), GoldenGlow);
            if (!IsBoss) {
                transform.position = Position + dir * (knockbackPx * Map.Px);
                if (state == State.Idle) {
                    state = State.Alert;
                    stateTimer = 0.3f;
                }
            }
            if (Hp <= 0) {
                Die(g);
            }
        }

        private void Die(Game g) {
            g.OnEnemyDefeated(Def, IsBoss, IsGolden, lastCredit);
            if (IsBoss) {
                g.Fx.Play("bossdie", Position);
                if (Def.IsFestivalBoss) {
                    g.Sfx.Play(Erth.Fx.SoundBank.Firework);   // 축제 보스를 정화하면 폭죽
                }
                if (Def.IsRegionBoss) {
                    g.OnRegionBossDefeated(Def.Id);
                } else if (!Def.IsCaveBoss) {   // 동굴 보스는 방이 끝나는 것으로 마무리한다 (Game.Cave)
                    g.Director.OnGuardianPurified();
                }
            } else {
                g.CountKill();
                g.ZoneKill(this);
                if (IsElite) {
                    g.GainNightMaterial(g.CurrentSeason, SeasonMonsterService.EliteMaterials, Position);
                }
                if (IsGolden) {
                    g.OnGoldenDefeated(Position);
                }
                g.Fx.Play("kill", Position, 0f, null, Palette);
                g.Cam.HitStop(0.06f);
                for (int i = 0; i < Def.Gold; i++) {
                    Pickup.Spawn(Position, "gold", 1);
                }
            }
            Destroy(gameObject);
        }

        private void RefreshSprite() {
            bool flash = hitTimer > 0f;
            if (Def.IsSeaBoss) {
                sr.sprite = FileArt.Turtle() ?? WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
            } else if (Def.IsFinalBoss) {
                sr.sprite = FileArt.KingBoss() ?? WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
            } else if (Def.IsFestivalBoss) {
                sr.sprite = FileArt.ClownBoss() ?? WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
                SyncDecoys();
            } else if (Def.IsMarketBoss) {
                sr.sprite = FileArt.ScaleBoss() ?? WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
            } else if (Def.IsCaveBoss) {
                sr.sprite = (Def.Id == TwinWispBossId ? FileArt.TwinWispBoss() : FileArt.BigSlimeBoss()) ?? WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
            } else if (IsBoss) {
                sr.sprite = WorldArt.Boss(Mathf.FloorToInt(Time.time * 3f) % 2);
            } else if (Def.Id == WraithId && FileArt.Wraith() != null) {
                sr.sprite = FileArt.Wraith();
            } else if (Def.Pattern == BulletPattern.Spores && FileArt.Spore() != null) {
                sr.sprite = FileArt.Spore();
            } else if (Def.Pattern == BulletPattern.Charge && FileArt.Boar() != null) {
                sr.sprite = FileArt.Boar();
            } else if (Def.Pattern == BulletPattern.Lightning && FileArt.Wisp() != null) {
                sr.sprite = FileArt.Wisp();
            } else {
                int frame = Mathf.FloorToInt(bob * (state == State.Chase ? 10f : 5f)) % 2;
                sr.sprite = WorldArt.Slime(Def.Id, frame, state != State.Idle);
            }
            bool chargeBlink = state == State.Charge && Mathf.FloorToInt(Time.time * 20f) % 2 == 0;
            bool slowed = Time.time < slowUntil;
            sr.color = flash ? new Color(1f, 1f, 1f, 0.55f) : chargeBlink ? new Color(1f, 0.85f, 1f)
                : slowed ? new Color(0.72f, 0.88f, 1f) : IsGolden ? GoldenGlow : FallbackTint();
            RefreshMark();
        }

        // 분신은 진짜와 같은 그림 · 색 (그림자만 다르다)
        private void SyncDecoys() {
            foreach (var go in decoys) {
                if (go != null) {
                    var dsr = go.GetComponentInChildren<SpriteRenderer>();
                    dsr.sprite = sr.sprite;
                    dsr.color = sr.color;
                }
            }
        }

        // 시장 그림이 아직 없으면 기존 그림에 색만 입혀 구별한다 (멧돼지 갈색, 저울 도깨비 금색)
        private Color FallbackTint() {
            if (Def.IsFinalBoss) {
                return Game.I.IsKingShielded ? new Color(0.65f, 0.8f, 1f) : new Color(0.62f, 0.6f, 0.68f);
            }
            if (Def.IsFestivalBoss && FileArt.ClownBoss() == null) {
                return new Color(0.95f, 0.55f, 0.85f);
            }
            if (Def.Id == WraithId && FileArt.Wraith() == null) {
                return new Color(0.7f, 0.85f, 1f, 0.85f);
            }
            if (Def.IsMarketBoss && FileArt.ScaleBoss() == null) {
                return new Color(1f, 0.85f, 0.35f);
            }
            return Def.Pattern == BulletPattern.Charge && FileArt.Boar() == null ? new Color(0.72f, 0.5f, 0.3f) : Color.white;
        }

        public const float MarkHeightNormal = 0.95f;
        public const float MarkHeightBoss = 2.4f;

        /// <summary>머리 위 속성 구슬의 높이 — 흔들리지 않고 늘 같다.</summary>
        public static float MarkHeight(bool isBoss) => isBoss ? MarkHeightBoss : MarkHeightNormal;

        private void RefreshMark() {
            var g = Game.I;
            var spec = Mark.IsActive(Time.time) ? g.Data.Magic.FindElement(Mark.Element) : null;
            markRenderer.enabled = spec != null && !(Mark.ExpiresAt - Time.time < 1f && Mathf.FloorToInt(Time.time * 10f) % 2 == 0);
            if (spec != null) {
                markRenderer.sprite = SpellArt.MarkOrb(spec);
                markRenderer.transform.localPosition = new Vector3(0f, MarkHeight(IsBoss), 0f);   // 흔들리지 않는 고정 높이
            }
        }

        public static void ClearAll(bool keepBoss) {
            foreach (var e in All.ToArray()) {
                if (!keepBoss || !e.IsBoss) {
                    Destroy(e.gameObject);
                }
            }
        }
    }
}
