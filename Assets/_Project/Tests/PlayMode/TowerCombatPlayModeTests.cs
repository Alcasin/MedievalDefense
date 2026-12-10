using System.Collections;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class TowerCombatPlayModeTests
    {
        private static IEnumerator Load()
        {
            SceneManager.LoadScene("M2_TowerPlacementAndCombat");
            yield return null;
        }

        private static M2DebugController Controller() => Object.FindFirstObjectByType<M2DebugController>();
        private static Vector2 ArcherSpot => new Vector2(0, -2.5f);
        private static Vector2 CannonSpot => new Vector2(0, -1.5f);

        [UnityTest]
        public IEnumerator SceneReferencesAndTapPlacementWork()
        {
            yield return Load();
            var controller = Controller();
            Assert.IsNotNull(controller);
            Assert.IsNotNull(Object.FindFirstObjectByType<InputSystemUIInputModule>());
            Assert.AreEqual(8, controller.Archer.ToStats().Damage);
            Assert.AreEqual(24, controller.Cannon.ToStats().Damage);
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            Assert.IsNotNull(surface);
            var shop = Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None);
            Assert.AreEqual(2, shop.Length);
            TowerShopDragSource archerShop = null;
            foreach (var item in shop) if (item.name == "ARCHER") archerShop = item;
            Assert.IsNotNull(archerShop);
            var eventSystem = EventSystem.current;
            archerShop.OnPointerClick(new PointerEventData(eventSystem) { pointerId = 1 });
            Assert.AreEqual(controller.Archer, controller.PendingTower);
            var screen = Camera.main.WorldToScreenPoint(ArcherSpot);
            var data = new PointerEventData(eventSystem) { pointerId = 1, position = screen,
                pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject } };
            surface.OnPointerDown(data);
            Assert.IsTrue(controller.HasPreview);
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            surface.OnPointerUp(data);
            Assert.AreEqual(1, controller.Combat.ActiveTowerCount);
            Assert.IsFalse(controller.HasPreview);
            Assert.IsNull(controller.PendingTower);
        }

        [UnityTest]
        public IEnumerator DragPreviewInvalidReleaseCancellationAndRemovalWork()
        {
            yield return Load();
            var controller = Controller();
            var shop = Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None);
            TowerShopDragSource cannonShop = null;
            foreach (var item in shop) if (item.name == "CANNON") cannonShop = item;
            Assert.IsNotNull(cannonShop);
            var eventSystem = EventSystem.current;
            var data = new PointerEventData(eventSystem) { pointerId = 42, position = Camera.main.WorldToScreenPoint(new Vector2(-1.9f, -2.6f)) };
            cannonShop.OnBeginDrag(data);
            data.pointerCurrentRaycast = new RaycastResult { gameObject = Object.FindFirstObjectByType<BattlefieldInputSurface>().gameObject };
            cannonShop.OnDrag(data);
            Assert.IsTrue(controller.HasPreview);
            cannonShop.OnEndDrag(data);
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(controller.Cannon, controller.PendingTower);
            data.position = Camera.main.WorldToScreenPoint(CannonSpot);
            cannonShop.OnBeginDrag(data);
            cannonShop.OnDrag(data);
            cannonShop.OnEndDrag(data);
            Assert.AreEqual(1, controller.Combat.ActiveTowerCount);
            var tower = controller.Combat.Towers[0];
            controller.SelectTowerAt(tower.Position);
            Assert.AreSame(tower, controller.SelectedTower);
            Assert.IsTrue(controller.RemoveSelectedTower());
            Assert.IsFalse(tower.IsActive);
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            controller.ChooseCannon();
            controller.ProposeAtWorld(CannonSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            controller.ChooseArcher();
            controller.ProposeAtWorld(new Vector2(0.8f, -2.5f));
            controller.CancelPlacement();
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(1, controller.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator BothTowersFireTrackingProjectilesAndKillEnemies()
        {
            yield return Load();
            var controller = Controller();
            controller.ChooseArcher(); controller.ProposeAtWorld(ArcherSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            controller.ChooseCannon(); controller.ProposeAtWorld(CannonSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            var archer = controller.Combat.Towers[0];
            var cannon = controller.Combat.Towers[1];
            var a = controller.Enemies.Spawn(0);
            var b = controller.Enemies.Spawn(1);
            a.SetSpeedMultiplier(0); b.SetSpeedMultiplier(0);
            controller.Simulate(0.01f);
            Assert.AreEqual(1, archer.ShotsFired);
            Assert.AreEqual(1, cannon.ShotsFired);
            Assert.AreEqual(2, controller.Combat.ActiveProjectileCount);
            Assert.AreEqual(30, a.Enemy.Health);
            Assert.AreEqual(30, b.Enemy.Health);
            controller.Simulate(0.4f);
            Assert.Greater(controller.Enemies.KilledCount, 0);
            Assert.Greater(archer.TotalDamageDealt + cannon.TotalDamageDealt, 0);
            Assert.AreEqual(0, controller.Combat.ProjectilePool.InUse);
            Assert.AreEqual(controller.Enemies.Castle.Maximum, controller.Enemies.Castle.Current);
        }

        [UnityTest]
        public IEnumerator RecycledTargetCannotTakeStaleProjectileDamage()
        {
            yield return Load();
            var controller = Controller();
            controller.ChooseArcher(); controller.ProposeAtWorld(ArcherSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            var old = controller.Enemies.Spawn(0);
            old.SetSpeedMultiplier(0);
            controller.Simulate(0.01f);
            Assert.AreEqual(1, controller.Combat.ActiveProjectileCount);
            controller.KillAllEnemies();
            var current = controller.Enemies.Spawn(0);
            current.SetSpeedMultiplier(0);
            Assert.AreSame(old.Enemy, current.Enemy);
            controller.Simulate(0.01f);
            Assert.AreEqual(30, current.Enemy.Health);
            Assert.AreEqual(0, controller.Combat.ActiveProjectileCount);
            Assert.AreEqual(1, controller.Enemies.KilledCount);
        }

        [UnityTest]
        public IEnumerator ResetClearsEnemiesTowersProjectilesAndPendingPreview()
        {
            yield return Load();
            var controller = Controller();
            controller.ChooseArcher(); controller.ProposeAtWorld(ArcherSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            controller.Enemies.Spawn(0).SetSpeedMultiplier(0);
            controller.Simulate(0.01f);
            Assert.AreEqual(1, controller.Combat.ActiveProjectileCount);
            controller.SpawnGroup();
            controller.ChooseCannon(); controller.ProposeAtWorld(CannonSpot);
            Assert.IsTrue(controller.HasPreview);
            controller.ResetSession();
            Assert.AreEqual(0, controller.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            Assert.AreEqual(0, controller.Enemies.ActiveCount);
            Assert.AreEqual(0, controller.Enemies.PendingCount);
            Assert.AreEqual(0, controller.Enemies.Pool.InUse);
            Assert.AreEqual(0, controller.Combat.ProjectilePool.InUse);
            Assert.IsFalse(controller.HasPreview);
            Assert.IsNull(controller.PendingTower);
            Assert.AreEqual(controller.Enemies.Castle.Maximum, controller.Enemies.Castle.Current);
            controller.Simulate(10);
            Assert.AreEqual(0, controller.Enemies.ActiveCount);
            controller.ChooseArcher(); controller.ProposeAtWorld(ArcherSpot);
            Assert.IsTrue(controller.ConfirmPlacement());
            controller.ResetSession();
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator SecondPointerCannotMovePreviewAndResetInterruptsGesture()
        {
            yield return Load();
            var controller = Controller();
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            controller.ChooseArcher();
            var one = new PointerEventData(EventSystem.current)
                { pointerId = 11, position = Camera.main.WorldToScreenPoint(ArcherSpot) };
            var two = new PointerEventData(EventSystem.current)
                { pointerId = 12, position = Camera.main.WorldToScreenPoint(CannonSpot) };
            surface.OnPointerDown(one);
            Assert.AreEqual(ArcherSpot.x, controller.ProposedPosition.x, 0.01f);
            surface.OnPointerDown(two);
            surface.OnDrag(two);
            Assert.AreEqual(ArcherSpot.y, controller.ProposedPosition.y, 0.01f);
            controller.ResetSession();
            surface.OnDrag(one);
            Assert.IsFalse(controller.HasPreview);
            surface.OnPointerUp(one);
            controller.ChooseCannon();
            surface.OnPointerDown(two);
            Assert.IsTrue(controller.HasPreview);
            surface.OnPointerUp(two);
        }

        [UnityTest]
        public IEnumerator SerializedCancelRemoveAndResetButtonsInvokeController()
        {
            yield return Load();
            var controller = Controller();
            Button FindButton(string name)
            {
                foreach (var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    if (button.name == name) return button;
                Assert.Fail("Missing button: " + name);
                return null;
            }
            controller.ChooseArcher();
            controller.ProposeAtWorld(ArcherSpot);
            FindButton("CANCEL").onClick.Invoke();
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            Assert.IsNull(controller.PendingTower);
            controller.ChooseArcher();
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            var data = new PointerEventData(EventSystem.current) { pointerId = 89, position = Camera.main.WorldToScreenPoint(ArcherSpot) };
            data.pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject };
            surface.OnPointerDown(data); surface.OnPointerUp(data);
            Assert.AreEqual(1, controller.Combat.ActiveTowerCount);
            controller.SelectTowerAt(ArcherSpot);
            FindButton("REMOVE TOWER").onClick.Invoke();
            Assert.AreEqual(0, controller.Combat.ActiveTowerCount);
            controller.SpawnRouteA();
            FindButton("RESET").onClick.Invoke();
            Assert.AreEqual(0, controller.Enemies.ActiveCount);
            Assert.AreEqual(controller.Enemies.Castle.Maximum, controller.Enemies.Castle.Current);
        }
    }
}
