using System.Collections.Generic;
using Erth.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 건설 상점 창 — 건설 키 · 화면 건설 버튼이 연다. 탭 · 카드 · 짓기를 누름과 키로 이어 주고, `짓기`를 누르면 창을 닫고 배치 모드(BuildMode)를 시작한다.
    /// 창이 열려 있는 동안 게임은 멈춘다 (기록 창과 같다). 내용은 BuildShopContent, 모양은 BuildShopView.
    /// </summary>
    public sealed partial class Overlays {
        private BuildShopView shop;
        private readonly BuildShopState shopState = new BuildShopState();
        private readonly object shopPauseKey = new object();
        private PlayerController shopOwner;
        private bool shopWired;

        public bool IsBuildShopOpen { get; private set; }

        /// <summary>창이 씬에 없으면 만든다 (있으면 그대로). 편집기 메뉴에서도 부른다.</summary>
        public void EnsureBuildShop(Transform canvasT) {
            if (shop == null || shop.Root == null) {
                shop = BuildShopView.Build(canvasT);
                shopWired = false;
            }
            WireBuildShop();
        }

        private void WireBuildShop() {
            if (shopWired) {
                return;
            }
            shopWired = true;
            for (int i = 0; i < shop.Tabs.Length; i++) {
                var tab = (ShopTab)i;
                shop.Tabs[i].onClick.AddListener(() => SelectShopTab(tab));
            }
            for (int i = 0; i < shop.Cards.Length; i++) {
                int slot = i;
                shop.Cards[i].onClick.AddListener(() => PickShopCard(shopState.Page * BuildShopState.PerPage + slot));
            }
            shop.Prev.onClick.AddListener(() => TurnShopPage(-1));
            shop.Next.onClick.AddListener(() => TurnShopPage(1));
            shop.Action.onClick.AddListener(BuildFromShop);
            shop.Close.onClick.AddListener(CloseBuildShop);
        }

        /// <summary>창의 단추 누름 소리 — 씬에서 불러온 버튼에도 붙도록 Bind 가 한 번 부른다.</summary>
        private void AddBuildShopClickSounds() {
            foreach (var button in shop.AllButtons()) {
                button.onClick.AddListener(() => playClick());
            }
        }

        /// <summary>건설 상점을 열 수 있는 때 — 게임이 돌아가는 중이고 일시정지 · 대화 · 기록 · 가림 창이 없을 때.</summary>
        public bool TryOpenBuildShop(PlayerController owner) {
            var g = Game.I;
            if (g == null || IsBuildShopOpen || shop == null) {
                return false;
            }
            bool hasBlocker = g.Dialogue.IsOpen || IsRecordOpen || IsCoveringScreenOpen || (photo != null && photo.IsOpen);
            if (!CanOpenRecordFrom(g.Running, g.Paused, hasBlocker)) {
                return false;
            }
            g.RequestPause(shopPauseKey);
            IsBuildShopOpen = true;
            shopOwner = owner;
            shopState.SelectTab(ShopTab.Living);
            RefreshBuildShop();
            return true;
        }

        private void RefreshBuildShop() {
            var g = Game.I;
            var content = BuildShopContent.Of(shopState, g.Data.Buildings, id => g.Village.LevelOf(id), id => g.Village.Count(id), res => g.Wallet.Get(res));
            shop.Show(content, ((RectTransform)canvas.transform).rect.size);
        }

        public void CloseBuildShop() {
            if (!IsBuildShopOpen) {
                return;
            }
            IsBuildShopOpen = false;
            shop.Hide();
            Game.I.ReleasePause(shopPauseKey);
        }

        private int ShopCardCount => BuildShopTabs.BuildingsOf(shopState.Tab, Game.I.Data.Buildings).Count;

        private void SelectShopTab(ShopTab tab) {
            if (!IsBuildShopOpen) {
                return;
            }
            shopState.SelectTab(tab);
            RefreshBuildShop();
        }

        private void PickShopCard(int index) {
            if (!IsBuildShopOpen) {
                return;
            }
            shopState.Select(index, ShopCardCount);
            RefreshBuildShop();
        }

        private void TurnShopPage(int pages) {
            if (!IsBuildShopOpen) {
                return;
            }
            shopState.Turn(pages, ShopCardCount);
            RefreshBuildShop();
        }

        /// <summary>`짓기`: 재료가 충분하면 창을 닫고 고른 건물로 배치 모드를 시작한다. 모자라면 소리만 난다.</summary>
        private void BuildFromShop() {
            if (!IsBuildShopOpen) {
                return;
            }
            var g = Game.I;
            var specs = BuildShopTabs.BuildingsOf(shopState.Tab, g.Data.Buildings);
            if (shopState.Index >= specs.Count) {
                return;
            }
            var spec = specs[shopState.Index];
            var detail = BuildShopInfo.Detail(spec, g.Village.LevelOf(spec.Id), g.Village.Count(spec.Id), res => g.Wallet.Get(res));
            if (!detail.CanBuild) {
                g.Sfx.Play("nomana");
                return;
            }
            var owner = shopOwner;
            int index = g.Data.IndexOfBuilding(spec.Id);
            CloseBuildShop();
            g.Build.Begin(owner, index);
        }

        // 열려 있는 동안 ← → ↑ ↓ 로 카드, LB / RB · Tab 으로 탭, PageUp / PageDown 으로 쪽, Enter · 스페이스 · 패드 A 로 짓기, B · 패드 B 로 닫기 (Esc 는 Update 가 처리)
        private void UpdateBuildShopInput() {
            if (!IsBuildShopOpen) {
                return;
            }
            var k = Keyboard.current;
            int tab = 0, dx = 0, dy = 0, turn = 0;
            bool isPick = false, isClose = false;
            if (k != null) {
                dx += (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                dy += (k.downArrowKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame ? 1 : 0);
                turn += (k.pageDownKey.wasPressedThisFrame ? 1 : 0) - (k.pageUpKey.wasPressedThisFrame ? 1 : 0);
                if (k.tabKey.wasPressedThisFrame) {
                    tab += k.shiftKey.isPressed ? -1 : 1;
                }
                isPick |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                isClose |= k.bKey.wasPressedThisFrame;
            }
            foreach (var pad in Gamepad.all) {
                tab += (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
                dx += (pad.dpad.right.wasPressedThisFrame ? 1 : 0) - (pad.dpad.left.wasPressedThisFrame ? 1 : 0);
                dy += (pad.dpad.down.wasPressedThisFrame ? 1 : 0) - (pad.dpad.up.wasPressedThisFrame ? 1 : 0);
                isPick |= pad.buttonSouth.wasPressedThisFrame;
                isClose |= pad.buttonEast.wasPressedThisFrame;
            }
            if (isClose) {
                playClick();
                CloseBuildShop();
            } else if (isPick) {
                BuildFromShop();
            } else if (tab != 0) {
                playClick();
                shopState.StepTab(tab > 0 ? 1 : -1);
                RefreshBuildShop();
            } else if (dx != 0 || dy != 0) {
                shopState.Move(dx, dy, ShopCardCount);
                RefreshBuildShop();
            } else if (turn != 0) {
                shopState.Turn(turn, ShopCardCount);
                RefreshBuildShop();
            }
        }
    }
}
