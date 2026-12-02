using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Erth.Input {
    /// <summary>한 프레임의 플레이어 명령 (값 객체). 어떤 장치에서 왔는지는 모른다.</summary>
    public struct PlayerCommands {
        public Vector2 Move;
        /// <summary>조준 방향 (마우스·오른쪽 스틱). 0이면 바라보는 방향을 쓴다.</summary>
        public Vector2 Aim;
        public bool Attack;
        public bool AttackHeld;
        public bool Roll;
        public bool Jump;
        public bool Swap;
        public bool Build;
        public bool Cast;
        public bool Element;
    }

    /// <summary>플레이어 한 명의 입력 창구. 사람·AI·네트워크가 같은 모양으로 들어온다 (다형성).</summary>
    public interface IPlayerInput {
        PlayerCommands Current { get; }

        void Poll();
    }

    /// <summary>입력 장치 하나 (전략). 여러 개를 합쳐 한 사람의 입력이 된다.</summary>
    public interface IInputSource {
        void Read(ref PlayerCommands c);
    }

    /// <summary>여러 장치를 하나로 합친다 (키보드 + 마우스 + 패드 + 터치).</summary>
    public sealed class CompositeInput : IPlayerInput {
        private readonly List<IInputSource> sources = new List<IInputSource>();

        public PlayerCommands Current { get; private set; }

        public CompositeInput(params IInputSource[] list) {
            foreach (var s in list) {
                if (s != null) {
                    sources.Add(s);
                }
            }
        }

        public void Poll() {
            var c = new PlayerCommands();
            foreach (var s in sources) {
                s.Read(ref c);
            }
            c.Move = Vector2.ClampMagnitude(c.Move, 1f);
            Current = c;
        }
    }

    /// <summary>키 배치 한 벌. PC 표준: Z 점프 · X 공격 · C 구르기 · V 마법 (J/K/L/U는 보조 키).</summary>
    public sealed class KeyScheme {
        public Key Up, Down, Left, Right;
        public Key[] Attack, Roll, Jump, Swap, Build, Cast, Element;

        public static readonly KeyScheme Player1 = new KeyScheme {
            Up = Key.W, Down = Key.S, Left = Key.A, Right = Key.D,
            Attack = new[] { Key.X, Key.J }, Roll = new[] { Key.C, Key.K, Key.Space }, Jump = new[] { Key.Z, Key.L },
            Swap = new[] { Key.Q }, Build = new[] { Key.B }, Cast = new[] { Key.V, Key.U }, Element = new[] { Key.E, Key.I }
        };

        public static readonly KeyScheme Player2 = new KeyScheme {
            Up = Key.UpArrow, Down = Key.DownArrow, Left = Key.LeftArrow, Right = Key.RightArrow,
            Attack = new[] { Key.Enter, Key.Numpad1 }, Roll = new[] { Key.RightShift, Key.Numpad2 }, Jump = new[] { Key.Slash, Key.Numpad3 },
            Swap = new[] { Key.Period, Key.Numpad0 }, Build = Array.Empty<Key>(), Cast = new[] { Key.Quote, Key.Numpad4 },
            Element = new[] { Key.Semicolon, Key.Numpad5 }
        };
    }

    public sealed class KeyboardSource : IInputSource {
        private readonly KeyScheme keys;
        private readonly bool arrowsToo;

        /// <param name="arrowsToo">혼자 할 때는 방향키로도 움직인다 (2P가 없을 때만).</param>
        public KeyboardSource(KeyScheme keys, bool arrowsToo) {
            this.keys = keys;
            this.arrowsToo = arrowsToo;
        }

        public void Read(ref PlayerCommands c) {
            var kb = Keyboard.current;
            if (kb == null) {
                return;
            }
            c.Move.x += Held(kb, keys.Right) - Held(kb, keys.Left);
            c.Move.y += Held(kb, keys.Up) - Held(kb, keys.Down);
            if (arrowsToo) {
                c.Move.x += Held(kb, Key.RightArrow) - Held(kb, Key.LeftArrow);
                c.Move.y += Held(kb, Key.UpArrow) - Held(kb, Key.DownArrow);
            }
            c.Attack |= Pressed(kb, keys.Attack);
            c.AttackHeld |= AnyHeld(kb, keys.Attack);
            c.Roll |= Pressed(kb, keys.Roll);
            c.Jump |= Pressed(kb, keys.Jump);
            c.Swap |= Pressed(kb, keys.Swap);
            c.Build |= Pressed(kb, keys.Build);
            c.Cast |= Pressed(kb, keys.Cast);
            c.Element |= Pressed(kb, keys.Element);
        }

        private static float Held(Keyboard kb, Key k) {
            return k != Key.None && kb[k].isPressed ? 1f : 0f;
        }

        private static bool AnyHeld(Keyboard kb, Key[] list) {
            foreach (var k in list) {
                if (kb[k].isPressed) {
                    return true;
                }
            }
            return false;
        }

        private static bool Pressed(Keyboard kb, Key[] list) {
            foreach (var k in list) {
                if (kb[k].wasPressedThisFrame) {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>게임패드: A 점프 · X 공격 · B 구르기 · Y 무기 · RT/RB 마법 · LB 속성 · Select 건설 · 오른쪽 스틱 조준.</summary>
    public sealed class GamepadSource : IInputSource {
        private readonly int index;

        public GamepadSource(int index) {
            this.index = index;
        }

        public void Read(ref PlayerCommands c) {
            if (index < 0 || index >= Gamepad.all.Count) {
                return;
            }
            var pad = Gamepad.all[index];
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f) {
                c.Move += stick;
            }
            Vector2 aim = pad.rightStick.ReadValue();
            if (aim.sqrMagnitude > 0.25f) {
                c.Aim = aim.normalized;
            }
            c.Attack |= pad.buttonWest.wasPressedThisFrame;
            c.AttackHeld |= pad.buttonWest.isPressed;
            c.Jump |= pad.buttonSouth.wasPressedThisFrame;
            c.Roll |= pad.buttonEast.wasPressedThisFrame;
            c.Swap |= pad.buttonNorth.wasPressedThisFrame;
            c.Cast |= pad.rightTrigger.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;
            c.Element |= pad.leftShoulder.wasPressedThisFrame;
            c.Build |= pad.selectButton.wasPressedThisFrame;
        }
    }

    /// <summary>마우스: 왼쪽 클릭 공격 · 오른쪽 클릭 마법, 커서 쪽으로 조준 (PC 1P).</summary>
    public sealed class MouseAimSource : IInputSource {
        private readonly Func<Vector2> origin;
        private Vector2 lastScreen;
        private float lastMoved = -99f;

        public MouseAimSource(Func<Vector2> origin) {
            this.origin = origin;
        }

        public void Read(ref PlayerCommands c) {
            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse == null || cam == null) {
                return;
            }
            Vector2 screen = mouse.position.ReadValue();
            if ((screen - lastScreen).sqrMagnitude > 4f) {
                lastMoved = Time.unscaledTime;
                lastScreen = screen;
            }
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool left = !overUi && mouse.leftButton.wasPressedThisFrame;
            bool right = !overUi && mouse.rightButton.wasPressedThisFrame;
            if (left || right || mouse.leftButton.isPressed || Time.unscaledTime - lastMoved < 1.5f) {
                Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
                Vector2 dir = world - origin();
                if (dir.sqrMagnitude > 0.01f && c.Aim == Vector2.zero) {
                    c.Aim = dir.normalized;
                }
            }
            c.Attack |= left;
            c.AttackHeld |= !overUi && mouse.leftButton.isPressed;
            c.Cast |= right;
        }
    }

    /// <summary>화면 터치 조작 (모바일). TouchControls UI가 값을 넣어 준다.</summary>
    public sealed class TouchSource : IInputSource {
        public Vector2 Stick;
        private readonly HashSet<string> held = new HashSet<string>();
        private readonly HashSet<string> tapped = new HashSet<string>();

        public void Press(string button) {
            held.Add(button);
            tapped.Add(button);
        }

        public void Release(string button) {
            held.Remove(button);
        }

        public void Read(ref PlayerCommands c) {
            c.Move += Stick;
            c.Attack |= tapped.Contains("attack");
            c.AttackHeld |= held.Contains("attack");
            c.Roll |= tapped.Contains("roll");
            c.Jump |= tapped.Contains("jump");
            c.Swap |= tapped.Contains("swap");
            c.Build |= tapped.Contains("build");
            c.Cast |= tapped.Contains("cast");
            c.Element |= tapped.Contains("element");
            tapped.Clear();
        }
    }

    /// <summary>온라인 협동을 붙일 자리. 네트워크에서 받은 명령을 Push로 넣으면 된다.</summary>
    public sealed class RemoteInput : IPlayerInput {
        private PlayerCommands pending;

        public PlayerCommands Current { get; private set; }

        public void Push(PlayerCommands c) {
            pending.Move = c.Move;
            pending.Aim = c.Aim;
            pending.AttackHeld = c.AttackHeld;
            pending.Attack |= c.Attack;
            pending.Roll |= c.Roll;
            pending.Jump |= c.Jump;
            pending.Swap |= c.Swap;
            pending.Build |= c.Build;
            pending.Cast |= c.Cast;
            pending.Element |= c.Element;
        }

        public void Poll() {
            Current = pending;
            pending = new PlayerCommands { Move = pending.Move, Aim = pending.Aim, AttackHeld = pending.AttackHeld };
        }
    }

    /// <summary>"다음/확인" 공용 판정 (대화 넘기기 등).</summary>
    public static class ConfirmInput {
        public static bool Pressed() {
            var k = Keyboard.current;
            if (k != null && (k.xKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame
                || k.spaceKey.wasPressedThisFrame || k.zKey.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame
                || k.numpadEnterKey.wasPressedThisFrame)) {
                return true;
            }
            foreach (var pad in Gamepad.all) {
                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame) {
                    return true;
                }
            }
            return false;
        }
    }
}
