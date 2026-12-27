using Erth.UI;
using Erth.Art;
using Erth.Combat;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.Input;
using Erth.Magic;
using Erth.World;
using UnityEngine;

namespace Erth.Player {
    /// <summary>플레이어 한 명(뷰+조작): 이동·구르기·점프·공격·마법·무기 교체·쓰러짐/부활·도트 애니메이션.</summary>
    public sealed class PlayerController : MonoBehaviour, IDamageable {
        private const float AttackShow = 0.16f;

        public int Index { get; private set; }
        public string DisplayName { get; private set; }
        public IPlayerInput Controls { get; private set; }
        public bool Hidden { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public DownedState Downed { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.right;
        public string WeaponId { get; private set; } = "sword";
        public float Z { get; private set; }
        public Look Look { get; private set; }
        /// <summary>마법 상태 (도메인 엔티티: 마나·고른 속성·대기).</summary>
        public Caster Caster { get; } = new Caster();
        /// <summary>공격·마법을 쏘는 방향: 조준(마우스·오른쪽 스틱)이 있으면 그쪽, 없으면 바라보는 방향.</summary>
        public Vector2 AimDir { get; private set; } = Vector2.right;

        public Vector2 Position => transform.position;
        public bool IsDown => Downed != null && Downed.IsDown;
        public bool IsAi => Controls is AiCompanionInput;
        public bool RecentlyHit => invuln > 0f;
        public bool Invulnerable => invuln > 0f || rollLeft > 0f || Z > 5f * Map.Px || IsDown || Hidden;

        private float sinceRoll = 999f;   // 구르기가 끝난 지 몇 초 (쌍단검)
        private float vz, cooldown, rollCd, rollLeft, invuln, flash, runTime, animTime, stepTimer, attackTimer, castTimer;
        private float damageCarry;   // 1 이 안 된 받은 피해 (이야기 난이도)
        private float blinkTimer = 3f;
        private Vector2 rollDir;
        private HeroPose pose;
        private HeroFrames frames;
        private SpriteRenderer body, shadow, weapon, orb;
        private Transform visual;
        private TextMesh nameTag;

        private Game G => Game.I;
        private GameConfig D => Game.I.Data;

        public void Setup(int index, Look look, string displayName, Vector2 position) {
            Index = index;
            DisplayName = displayName;
            if (visual == null) {
                BuildVisual();
            }
            SetLook(look);
            Downed = new DownedState(D.Rules);
            MaxHp = D.Player.MaxHp;
            Hp = MaxHp;
            WeaponId = D.Weapons[0].Id;
            weapon.sprite = HeroArt.WeaponIdle(WeaponId);
            transform.position = position;
            invuln = rollLeft = Z = vz = 0f;
            nameTag.text = displayName;
        }

        public void SetLook(Look look) {
            Look = look.Clamped(D.Look);
            frames = HeroArt.Build(Look, D.Look);
        }

        public void SetName(string displayName) {
            DisplayName = displayName;
            nameTag.text = displayName;
        }

        /// <summary>사람이 조작: 키보드 한 벌 + 게임패드 + (1P면) 마우스 조준 + (모바일이면) 터치.</summary>
        public void UseHuman(KeyScheme keys, int pad, bool mouse, TouchSource touch) {
            Controls = new CompositeInput(
                new KeyboardSource(keys),
                new GamepadSource(pad),
                mouse ? new MouseAimSource(() => Position + Vector2.up * (4f * Map.Px)) : null,
                touch);
        }

        public void UseAi(PlayerController leader) {
            Controls = new AiCompanionInput(this, leader);
        }

        public void UseRemote(RemoteInput remote) {
            Controls = remote;
        }

        public void SetHidden(bool hidden) {
            Hidden = hidden;
            visual.gameObject.SetActive(!hidden);
        }

        /// <summary>keepHp=false면 가득 채우고, true면 늘어난 만큼만 더한다 (쓰러진 상태면 0 유지).</summary>
        public void SetMaxHp(int max, bool keepHp = false) {
            int gain = max - MaxHp;
            MaxHp = max;
            if (!keepHp) {
                Hp = MaxHp;
            } else if (!IsDown) {
                Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0, gain));
            }
        }

        public void Heal(int amount) {
            if (IsDown || Hp >= MaxHp) {
                return;
            }
            Hp = Mathf.Min(MaxHp, Hp + amount);
            G.Fx.FloatText(Position + Vector2.up * 0.6f, "+" + amount, new Color(0.5f, 1f, 0.5f));
        }

        public void HealFull() {
            if (!IsDown) {
                Hp = MaxHp;
            }
        }

        public void FaceTowards(Vector2 dir) {
            if (dir.sqrMagnitude > 0.0001f) {
                Facing = dir.normalized;
            }
        }

        public void PlaceAt(Vector2 pos) {
            transform.position = pos;
        }

        // ---------- 루프 ----------
        private void Update() {
            if (G == null || !G.Running || G.Paused || Hidden) {
                gate.Block(Time.frameCount);
                UpdateVisual(0f);
                return;
            }
            float dt = Time.deltaTime;
            cooldown -= dt;
            rollCd -= dt;
            invuln -= dt;
            flash -= dt;
            attackTimer -= dt;
            animTime += dt;
            if (IsDown) {
                UpdateDowned(dt);
                UpdateVisual(dt);
                return;
            }
            castTimer -= dt;
            Caster.Tick(dt, (D.Magic.ManaRegen + (Index == 0 ? G.TalentManaRegen : 0f)) * G.ManaBonus);
            Controls.Poll();
            var c = gate.Filter(Controls.Current, Time.frameCount);
            if (Time.frameCount - G.Dialogue.ClosedFrame <= 1 || Time.frameCount - G.Wardrobe.ClosedFrame <= 1 || Time.frameCount - G.LifeScreen.ClosedFrame <= 1) {
                c = new PlayerCommands { Move = c.Move };
            }
            AimDir = c.Aim.sqrMagnitude > 0.01f ? c.Aim.normalized : Facing;
            HandleActions(c);
            if (G.Build.IsActiveFor(this)) {
                // 건설 중에는 캐릭터가 아니라 건물 자리가 움직인다
                G.Build.Steer(c.Move, dt);
                c = new PlayerCommands();
            }
            if (workTimer > 0f) {
                workTimer -= dt;
                c = new PlayerCommands();
            }
            Move(c, dt);
            UpdateVisual(dt);
            // 일하는 동안 몸을 눌렀다 편다
            float bend = workTimer > 0f ? Mathf.Sin(workTimer / WorkSeconds * Mathf.PI) * 0.2f : 0f;
            body.transform.localScale = new Vector3(1f + bend * 0.5f, 1f - bend, 1f);
            if (workTimer > 0f) {
                weapon.enabled = false;   // 다음 프레임에 UpdateWeaponVisual 이 다시 켠다
            }
        }

        private readonly InputGate gate = new InputGate();
        private const float SwordShake = 0.1f;
        private const float BossHitPad = 10f;   // 큰 몸집은 창 판정에 여유 (망치 판정과 같은 값)
        private static readonly Color StaffBoltTint = new Color(0.78f, 0.62f, 1f);
        private const float WorkSeconds = 0.35f;
        private float workTimer;

        /// <summary>심기 · 물 주기 · 거두기: 잠깐 몸을 숙였다 편다.</summary>
        public void Work() {
            workTimer = WorkSeconds;
        }

        // 말 걸기 · 옷장 · 밭에 쓴 공격 키는 뗄 때까지 칼을 휘두르지 않는다
        private bool attackUsed;

        private void HandleActions(PlayerCommands c) {
            if (!c.AttackHeld) {
                attackUsed = false;
            }
            if (Index == 0 && c.Build) {
                if (!G.TryLight(this)) {   // 어두운 지역에서는 건설 키가 등불 켜기
                    G.Build.Toggle(this);
                }
            }
            if (G.Build.IsActiveFor(this)) {
                if (c.Swap) {
                    G.Build.NextItem();
                }
                if (c.Element) {
                    G.Build.ToggleMove();
                }
                // 마우스 클릭은 누른 칸을 BuildMode 가 직접 처리한다
                bool clicked = UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
                if (c.Attack && !clicked) {
                    G.Build.Confirm(this);
                }
                return;
            }
            var click = c.Attack ? PointerTarget.Clicked() : null;
            if (c.Attack && !IsAi && (G.Director.TryTalk(this, click) || G.TryRegionInteract(this, click))) {
                attackUsed = true;
                return;
            }
            if (c.Attack && !IsAi && (G.Wardrobe.TryOpen(this, click) || G.TryForge(this, click))) {
                attackUsed = true;
                return;
            }
            if (c.Attack && !IsAi && G.TrySleepAtHome(this, click)) {
                attackUsed = true;
                return;
            }
            if (c.Attack && !IsAi && G.TryFestival(this)) {
                attackUsed = true;
                return;
            }
            if (c.Attack && !IsAi && G.TryFarm(this)) {
                attackUsed = true;
                return;
            }
            if (c.Attack && !IsAi && G.TryFish(this)) {
                attackUsed = true;
                return;
            }
            if (c.Element && !IsAi && (G.TryGift(this) || G.TryLifeAction(this))) {
                c.Element = false;
            }
            if (c.Swap) {
                SwapWeapon();
            }
            if (c.Element) {
                SwapElement();
            }
            if (c.Cast) {
                CastSpell();
            }
            if (c.Jump && Z <= 0f && rollLeft <= 0f) {
                vz = D.Player.JumpVelocity * Map.Px;
                Z = 0.01f;
                G.Fx.Play("jump", Position);
            }
            if (c.Roll && rollCd <= 0f && Z <= 0f) {
                rollLeft = D.Player.RollSeconds;
                rollCd = D.Player.RollCooldown;
                rollDir = Facing;
                G.Fx.Play("roll", Position);
            }
            if (c.AttackHeld && !attackUsed && cooldown <= 0f) {
                Attack();
            }
        }

        private void Move(PlayerCommands c, float dt) {
            Vector2 move = c.Move;
            bool moving = move.sqrMagnitude > 0.04f;
            if (moving) {
                Facing = move.normalized;
            }
            runTime = moving ? runTime + dt : 0f;
            bool run = runTime > D.Player.RunAfterSeconds;
            Vector2 pos = Position;
            sinceRoll += dt;
            if (rollLeft > 0f) {
                rollLeft -= dt;
                sinceRoll = 0f;
                pos += rollDir * D.Player.RollSpeed * Map.Px * dt;
                if (Random.value < 0.5f) {
                    G.Fx.Ghost(Position, body.sprite, body.flipX);
                }
            } else {
                float speed = (run ? D.Player.RunSpeed : D.Player.WalkSpeed) * Map.Px * G.SpeedBonus;
                pos += move * speed * dt;
            }
            if (Z > 0f) {
                vz -= D.Player.Gravity * Map.Px * dt;
                Z += vz * dt;
                if (Z <= 0f) {
                    Z = 0f;
                    vz = 0f;
                    G.Fx.Play("land", pos);
                }
            }
            transform.position = G.Living.PushOut(G.ClampMove(transform.position, pos));
            var prev = pose;
            pose = rollLeft > 0f ? HeroPose.Roll
                : Z > 0f ? HeroPose.Jump
                : attackTimer > 0f || castTimer > 0f ? HeroPose.Attack
                : moving ? (run ? HeroPose.Run : HeroPose.Walk)
                : G.Won ? HeroPose.Win : HeroPose.Idle;
            if (prev != pose && pose != HeroPose.Attack) {
                animTime = 0f;
            }
            if ((pose == HeroPose.Walk || pose == HeroPose.Run) && (stepTimer += dt) > (run ? 0.2f : 0.28f)) {
                stepTimer = 0f;
                G.Sfx.Play("step");
                G.Fx.Dust(Position, run);
            }
        }

        // ---------- 전투 ----------
        private void SwapWeapon() {
            var list = CombatService.UnlockedWeapons(D, G.Village.LevelOf, G.Story.Stage == StoryStage.Done, G.CompletedVolumeIds);
            if (list.Count < 2) {
                G.Hud.Toast("대장간(망치) · 궁수탑(활) · 마법 서재(지팡이)를 지으면, 숲의 이야기를 끝내면(창) 무기가 늘어나요");
                return;
            }
            int i = list.IndexOf(WeaponId);
            WeaponId = list[(i + 1) % list.Count];
            weapon.sprite = HeroArt.WeaponIdle(WeaponId);
            G.Fx.Play("equip", Position, 0f, D.FindWeapon(WeaponId).Label);
        }

        // ---------- 마법 ----------
        private void SwapElement() {
            var learned = G.LearnedMagic;
            if (learned.Count == 0) {
                if (!IsAi) {
                    G.Hud.Toast("아직 마법을 몰라요 — 이야기를 진행하면 모모가 가르쳐 줘요", ToastKind.Warn);
                }
                return;
            }
            if (learned.Count == 1) {
                if (!IsAi) {
                    G.Hud.Toast("이야기를 진행하면 새 속성을 배워요", ToastKind.Warn);
                }
                return;
            }
            Caster.SelectNext(learned);
            var el = D.Magic.FindElement(Caster.Element);
            G.Fx.MagicElementSwap(Position, G.Fx.PaletteOf(el.Colors), el.Spell);
        }

        /// <summary>도메인이 시전을 허락하면(Result.Success) 마법을 만든다.</summary>
        public void CastSpell() {
            switch (G.Magic.Cast(Caster, G.LearnedMagic)) {
                case Result<ElementSpec, MagicError>.Success ok:
                    FaceTowards(AimDir);
                    castTimer = 0.25f;
                    animTime = 0f;
                    SpellCaster.Cast(ok.Data, Index, Position, AimDir,
                        CombatService.SpellDamage(D.FindWeapon(WeaponId), ok.Data.Damage, G.MagicBonus));
                    break;
                case Result<ElementSpec, MagicError>.Failure { Error: MagicError.NotEnoughMana }:
                    G.Fx.NoMana(Position);
                    break;
                case Result<ElementSpec, MagicError>.Failure { Error: MagicError.NotLearned }:
                    if (!IsAi) {
                        G.Hud.Toast("아직 마법을 몰라요 — 이야기를 진행하면 모모가 가르쳐 줘요", ToastKind.Warn);
                    }
                    break;
            }
        }

        private void Attack() {
            FaceTowards(AimDir);
            var w = D.FindWeapon(WeaponId) ?? D.Weapons[0];
            cooldown = w.Cooldown;
            attackTimer = AttackShow;
            animTime = 0f;
            int dmg = CombatService.Damage(D, w, G.Village.PowerOf("smith"), G.EnhanceLevelOf(w.Id)) + G.AttackBonus + (Index == 0 ? G.TalentAttackBonus(w.IsRanged) : 0)
                + CombatService.RollBonus(w, sinceRoll);
            Vector2 chest = Position + Vector2.up * (3f * Map.Px);
            Vector2 dir = AimDir;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (w.IsRanged) {
                ShootProjectile(w, chest + dir * (6f * Map.Px), dir, dmg);
                G.Fx.Play("arrow", chest, ang);
                return;
            }
            if (w.IsLine) {
                ThrustLine(w, chest, dir, ang, dmg);
                return;
            }
            bool heavy = w.Range > 20f;
            Vector2 hit = Position + Vector2.up * (2f * Map.Px) + dir * ((heavy ? 14f : 12f) * Map.Px);
            float r = w.Range * Map.Px;
            G.Fx.Play(heavy ? "smash" : "slash", heavy ? hit : chest, ang, null, Index);
            foreach (var e in Enemy.All.ToArray()) {
                if (Vector2.Distance(e.Position, hit) < r + (e.IsBoss ? 10f * Map.Px : 0f)) {
                    e.TakeDamage(dmg, Position, 7f, Index == 0 ? TalentId.Sword : null);
                    if (!heavy) {
                        G.Cam.Shake(SwordShake);   // 망치는 "smash" 연출이 흔든다
                    }
                }
            }
            foreach (var n in ResourceNode.All.ToArray()) {
                if (n.Active && Vector2.Distance(n.HitPoint, hit) < r) {
                    n.Hit(heavy ? 3 : 1);
                }
            }
        }

        /// <summary>활은 화살, 지팡이는 맞힐 때마다 마나가 돌아오는 마법 탄.</summary>
        private void ShootProjectile(WeaponSpec w, Vector2 from, Vector2 dir, int dmg) {
            bool restoresMana = w.ManaOnHit > 0f;
            Projectile.Spawn(from, dir * w.ProjectileSpeed * Map.Px, dmg, true, restoresMana ? StaffBoltTint : (Color?)null,
                restoresMana ? () => Caster.Mana.Gain(CombatService.ManaOnHit(w, 1)) : (System.Action)null);
        }

        /// <summary>창: 앞쪽 선 위의 괴물 · 자원을 한꺼번에 맞힌다 (판정 규칙은 CombatService).</summary>
        private void ThrustLine(WeaponSpec w, Vector2 chest, Vector2 dir, float ang, int dmg) {
            G.Fx.Play("slash", chest + dir * (w.Range * 0.5f * Map.Px), ang, null, Index);
            Vector2 side = new Vector2(-dir.y, dir.x);
            foreach (var e in Enemy.All.ToArray()) {
                Vector2 d = e.Position - chest;
                float pad = e.IsBoss ? BossHitPad : 0f;
                if (CombatService.InLineReach(w, Vector2.Dot(d, dir) / Map.Px, Vector2.Dot(d, side) / Map.Px, pad)) {
                    e.TakeDamage(dmg, Position);
                    G.Cam.Shake(SwordShake);
                }
            }
            foreach (var n in ResourceNode.All.ToArray()) {
                Vector2 d = n.HitPoint - chest;
                if (n.Active && CombatService.InLineReach(w, Vector2.Dot(d, dir) / Map.Px, Vector2.Dot(d, side) / Map.Px, 0f)) {
                    n.Hit(1);
                }
            }
        }

        public void TakeDamage(int amount, Vector2 from) {
            if (Invulnerable) {
                return;
            }
            var hit = DifficultyService.Damage(G.DifficultyRule, amount, damageCarry, EarlyProtectionService.DamageScale(G.IsEarlyProtected));
            damageCarry = hit.carry;
            Hp -= hit.damage;
            invuln = D.Player.InvulnAfterHit;
            flash = 0.15f;
            G.Fx.Play("hurt", Position + Vector2.up * 0.25f);
            G.Cam.HitStop(0.06f);
            Vector2 away = (Position - from).normalized;
            transform.position = G.ClampMove(Position, Position + away * (6f * Map.Px));
            if (Hp <= 0) {
                Hp = 0;
                Downed.GoDown();
                rollLeft = 0f;
                Z = 0f;
                G.Fx.Play("down", Position);
                G.Cam.HitStop(0.18f);
                G.Hud.Toast("쓰러졌어요! 동료가 옆에 오면 부활해요");
            }
        }

        private void UpdateDowned(float dt) {
            pose = HeroPose.Down;
            var partner = G.Partner(this);
            bool near = partner != null && !partner.Hidden && !partner.IsDown
                && Vector2.Distance(partner.Position, Position) < 20f * Map.Px;
            var ev = Downed.Tick(dt, near);
            if (near && Random.value < 0.3f) {
                G.Fx.Sparkle(Position, new Color(0.48f, 0.83f, 0.42f));
            }
            if (ev == DownedEvent.Revived) {
                Hp = ReviveService.Hp(MaxHp);
                invuln = ReviveService.InvulnSeconds;
                G.Fx.Play("revive", Position);
            } else if (ev == DownedEvent.BledOut) {
                RespawnAtVillage(!G.IsPracticing);   // 연습 침공에서는 잃는 것이 없다
            }
        }

        /// <summary>자고 일어남: 체력 · 마나 가득.</summary>
        public void RestoreFull() {
            damageCarry = 0f;
            Downed.Clear();
            Hp = MaxHp;
            Caster.Mana.Restore(Caster.Mana.Max);
        }

        public void RespawnAtVillage(bool penalty) {
            int lost = penalty ? G.Wallet.LoseFraction("gold", G.GoldLossFraction) : 0;
            Downed.Clear();
            damageCarry = 0f;
            Hp = penalty ? ReviveService.Hp(MaxHp) : MaxHp;
            invuln = ReviveService.InvulnSeconds;
            rollLeft = 0f;
            Z = 0f;
            transform.position = G.Map.Fire + new Vector2((Index == 0 ? -14f : 14f) * Map.Px, -20f * Map.Px);
            G.Fx.Play("respawn", Position);
            if (penalty && !IsAi) {
                G.Hud.Toast($"마을에서 다시 일어났어요 (골드 -{lost})");
            }
        }

        // ---------- 그리기 ----------
        private void BuildVisual() {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            shadow = NewRenderer("Shadow", transform, HeroArt.Shadow(), 0);
            body = NewRenderer("Body", visual, null, 2);
            weapon = NewRenderer("Weapon", visual, null, 3);
            orb = NewRenderer("MagicOrb", visual, null, 4);
            shadow.transform.SetParent(visual, false);
            var tagGo = new GameObject("Name");
            tagGo.transform.SetParent(visual, false);
            tagGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            nameTag = tagGo.AddComponent<TextMesh>();
            nameTag.font = Game.I.Font;
            tagGo.GetComponent<MeshRenderer>().sharedMaterial = Game.I.Font.material;
            tagGo.GetComponent<MeshRenderer>().sortingOrder = 32000;
            nameTag.fontSize = 48;
            nameTag.characterSize = 0.035f;
            nameTag.anchor = TextAnchor.MiddleCenter;
            nameTag.color = Index == 0 ? new Color(0.75f, 0.91f, 1f) : new Color(0.91f, 0.78f, 1f);
            gameObject.AddComponent<YSort>();
        }

        private static SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, int order) {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        private void UpdateVisual(float dt) {
            if (frames == null || Hidden) {
                return;
            }
            bool front = HeroArt.ShowsFront(pose, Facing);
            bool back = HeroArt.ShowsBack(pose, Facing);
            var view = front ? frames.Front : back ? frames.Back : frames;
            var list = view.For(pose);
            float fps = pose == HeroPose.Run ? 13f : pose == HeroPose.Roll ? 24f : pose == HeroPose.Walk ? 9f : pose == HeroPose.Win ? 6f : 2.2f;
            var sprite = list[Mathf.FloorToInt(animTime * fps) % list.Length];
            if ((blinkTimer -= dt) < 0f) {
                if (pose == HeroPose.Idle) {
                    sprite = view.Blink;
                }
                if (blinkTimer < -0.12f) {
                    blinkTimer = Random.Range(2f, 4f);
                }
            }
            body.sprite = sprite;
            bool left = !front && !back && Facing.x < -0.2f;
            body.flipX = left;
            body.transform.localPosition = new Vector3(0f, Z, 0f);
            shadow.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            float shadowScale = Mathf.Max(0.4f, 1f - Z * 0.25f);
            shadow.transform.localScale = new Vector3(shadowScale, 1f, 1f);
            body.color = flash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
            bool blinkOut = invuln > 0f && rollLeft <= 0f && flash <= 0f && !IsDown && Mathf.FloorToInt(Time.time * 20f) % 2 == 1;
            body.enabled = !blinkOut;
            UpdateWeaponVisual(left, front);
            UpdateOrb(left);
        }

        /// <summary>고른 속성 구슬: 평소엔 몸 주위를 돌고, 시전할 때는 손에 커진다.</summary>
        private void UpdateOrb(bool left) {
            var el = G.LearnedMagic.Count > 0 ? D.Magic.FindElement(Caster.Element) : null;
            orb.enabled = el != null && !IsDown && body.enabled;
            if (!orb.enabled) {
                return;
            }
            orb.sprite = SpellArt.MarkOrb(el);
            if (castTimer > 0f) {
                orb.transform.localPosition = new Vector3((left ? -7f : 7f) * Map.Px, Z + 10f * Map.Px, 0f);
                orb.transform.localScale = Vector3.one * 1.4f;
                orb.sortingOrder = 4;
                return;
            }
            float a = Time.time * 3f + Index * Mathf.PI;
            orb.transform.localPosition = new Vector3(Mathf.Cos(a) * 9f * Map.Px, Z + (8f + Mathf.Sin(a) * 3f) * Map.Px, 0f);
            orb.transform.localScale = Vector3.one * 0.6f;
            orb.sortingOrder = Mathf.Sin(a) < 0f ? 1 : 4;
        }

        private void UpdateWeaponVisual(bool left, bool front) {
            bool show = pose != HeroPose.Roll && pose != HeroPose.Down;
            weapon.enabled = show && body.enabled;
            if (!show) {
                return;
            }
            float side = left ? -1f : 1f;
            if (pose == HeroPose.Attack) {
                float k = 1f - Mathf.Clamp01(attackTimer / AttackShow);
                float baseAng = Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg - 90f;
                float swing = D.FindWeapon(WeaponId).IsRanged || D.FindWeapon(WeaponId).IsLine ? 0f : (k - 0.5f) * 126f * side;
                weapon.transform.localPosition = new Vector3(Facing.x * 4f * Map.Px, Z + 5f * Map.Px + Facing.y * 3f * Map.Px, 0f);
                weapon.transform.localRotation = Quaternion.Euler(0f, 0f, baseAng + swing);
            } else {
                // 칼자루가 손에 닿게: 앞모습은 손이 몸 옆, 옆모습은 몸 안쪽 앞
                var grip = front ? new Vector2(5f, 3f) : new Vector2(4f, 5f);
                weapon.transform.localPosition = new Vector3(side * grip.x * Map.Px, Z + grip.y * Map.Px, 0f);
                weapon.transform.localRotation = Quaternion.identity;
            }
            weapon.flipX = left;
        }
    }
}
