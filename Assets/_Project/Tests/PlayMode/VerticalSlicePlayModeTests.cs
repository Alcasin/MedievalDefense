using System.Collections;
using MedievalDefense.Application;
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
    public class VerticalSlicePlayModeTests
    {
        private static IEnumerator Load()
        {
            SceneManager.LoadScene("M3_WavesEconomyVerticalSlice");
            yield return null;
        }
        private static M3GameController Controller() => Object.FindFirstObjectByType<M3GameController>();
        private static Button Button(string name)
        {
            foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (button.name == name) return button;
            Assert.Fail("Missing button: " + name);
            return null;
        }
        private static void Until(LevelSession session, System.Func<bool> done, int maxFrames = 3000)
        {
            for (int i = 0; i < maxFrames && !done(); i++) session.AdvanceFrame(0.1f);
            Assert.IsTrue(done(), "Timed out waiting for level state.");
        }
        private static PointerEventData Pointer(int id, Vector2 world, GameObject hit)
            => new PointerEventData(EventSystem.current)
            {
                pointerId = id,
                position = Camera.main.WorldToScreenPoint(world),
                pointerCurrentRaycast = new RaycastResult { gameObject = hit }
            };

        [UnityTest]
        public IEnumerator RepositionUiReleaseCancellationAndCompetingPointersAreSafe()
        {
            yield return Load();
            var controller = Controller();
            var session = controller.Session;
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            controller.ChooseTower(controller.Archer);
            var first = Pointer(101, new Vector2(0, -2.5f), surface.gameObject);
            var other = Pointer(102, new Vector2(0, -1.5f), surface.gameObject);
            surface.OnPointerDown(first);
            Assert.IsTrue(controller.HasPreview);
            Assert.AreEqual(400, session.Wallet.Current);
            first.position = Camera.main.WorldToScreenPoint(new Vector2(-0.9f, -2.5f));
            surface.OnDrag(first);
            Assert.AreEqual(-0.9f, controller.ProposedPosition.x, 0.01f);
            surface.OnPointerDown(other); surface.OnPointerUp(other);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            first.pointerCurrentRaycast = new RaycastResult { gameObject = Button("CANCEL").gameObject };
            surface.OnPointerUp(first);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(controller.Archer, controller.PendingTower);

            var cancelled = Pointer(103, new Vector2(0, -2.5f), surface.gameObject);
            surface.OnPointerDown(cancelled);
            controller.EndPointer(103);
            surface.OnPointerUp(cancelled);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.IsFalse(controller.HasPreview);

            var switched = Pointer(105, new Vector2(0, -2.5f), surface.gameObject);
            surface.OnPointerDown(switched);
            controller.ChooseTower(controller.Cannon);
            surface.OnPointerUp(switched);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(controller.Cannon, controller.PendingTower);
            controller.ChooseTower(controller.Archer);
            var focus = Pointer(106, new Vector2(0, -2.5f), surface.gameObject);
            surface.OnPointerDown(focus);
            controller.SendMessage("OnApplicationFocus", false);
            surface.SendMessage("OnApplicationFocus", false);
            surface.OnPointerUp(focus);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.IsFalse(controller.HasPreview);

            var stationary = Pointer(104, new Vector2(0, -2.5f), surface.gameObject);
            surface.OnPointerDown(stationary);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            surface.OnPointerUp(stationary); surface.OnPointerUp(stationary);
            Assert.AreEqual(1, session.Combat.ActiveTowerCount);
            Assert.AreEqual(300, session.Wallet.Current);
            Assert.IsNull(controller.PendingTower);
        }

        [UnityTest]
        public IEnumerator ShopDragAndBattlefieldReleaseWorkDuringCombatAndPause()
        {
            yield return Load();
            var controller = Controller();
            var session = controller.Session;
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            TowerShopDragSource cannonShop = null;
            foreach (var shop in Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
                if (shop.name == "CANNON 180") cannonShop = shop;
            Assert.IsNotNull(cannonShop);
            cannonShop.OnPointerClick(Pointer(201, Vector2.zero, cannonShop.gameObject));
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(400, session.Wallet.Current);
            var drag = Pointer(202, Vector2.zero, cannonShop.gameObject);
            cannonShop.OnBeginDrag(drag);
            drag.position = Camera.main.WorldToScreenPoint(new Vector2(0, -2.5f));
            drag.pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject };
            cannonShop.OnDrag(drag);
            Assert.IsTrue(controller.HasPreview);
            drag.pointerCurrentRaycast = new RaycastResult { gameObject = Button("CANCEL").gameObject };
            cannonShop.OnEndDrag(drag);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(controller.Cannon, controller.PendingTower);

            drag = Pointer(203, Vector2.zero, cannonShop.gameObject);
            cannonShop.OnBeginDrag(drag);
            drag.position = Camera.main.WorldToScreenPoint(new Vector2(0, -2.5f));
            drag.pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject };
            cannonShop.OnDrag(drag); cannonShop.OnEndDrag(drag);
            Assert.AreEqual(1, session.Combat.ActiveTowerCount);
            Assert.AreEqual(220, session.Wallet.Current);
            Button("START WAVE").onClick.Invoke();
            controller.ChooseTower(controller.Archer);
            var combat = Pointer(204, new Vector2(-1.2f, 1.5f), surface.gameObject);
            surface.OnPointerDown(combat);
            combat.position = Camera.main.WorldToScreenPoint(new Vector2(-0.9f, -2.5f));
            surface.OnDrag(combat); surface.OnPointerUp(combat);
            Assert.AreEqual(2, session.Combat.ActiveTowerCount);
            Assert.AreEqual(120, session.Wallet.Current);
            Button("PAUSE").onClick.Invoke();
            Assert.AreEqual(LevelState.TacticalPause, session.State);
            controller.ChooseTower(controller.Archer);
            var paused = Pointer(205, new Vector2(0, -1.5f), surface.gameObject);
            surface.OnPointerDown(paused); surface.OnPointerUp(paused);
            Assert.AreEqual(3, session.Combat.ActiveTowerCount);
            Assert.AreEqual(20, session.Wallet.Current);
            Assert.AreEqual(LevelState.TacticalPause, session.State);
        }

        [UnityTest]
        public IEnumerator SceneLoadsWithLevelHudAndManualFirstWave()
        {
            yield return Load();
            var controller = Controller();
            Assert.IsNotNull(controller);
            Assert.IsNotNull(Object.FindFirstObjectByType<InputSystemUIInputModule>());
            Assert.AreEqual(400, controller.Session.Wallet.Current);
            Assert.AreEqual(20, controller.Session.Enemies.Castle.Current);
            Assert.AreEqual(5, controller.Session.TotalWaves);
            Assert.AreEqual(LevelState.Preparation, controller.Session.State);
            Assert.IsTrue(Object.FindFirstObjectByType<Canvas>().isActiveAndEnabled);
            Assert.IsTrue(GameObject.Find("Wave Preview").GetComponent<Text>().text.Contains("8 Goblin"));
            Button("AUTO OFF").onClick.Invoke();
            Assert.IsTrue(controller.Session.AutoStart);
            controller.SimulateFrame(10);
            Assert.AreEqual(LevelState.Preparation, controller.Session.State);
            Assert.AreEqual(0, controller.Session.Enemies.SpawnedCount);
            Button("START WAVE").onClick.Invoke();
            Assert.AreEqual(LevelState.Combat, controller.Session.State);
        }

        [UnityTest]
        public IEnumerator ShopPurchaseInvalidPlacementAndSaleUseActualUiPaths()
        {
            yield return Load();
            var controller = Controller();
            var shop = Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None);
            TowerShopDragSource archerShop = null;
            foreach (var item in shop) if (item.name == "ARCHER 100") archerShop = item;
            Assert.IsNotNull(archerShop);
            var eventSystem = EventSystem.current;
            archerShop.OnPointerClick(new PointerEventData(eventSystem) { pointerId = 5 });
            Assert.AreEqual(0, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(400, controller.Session.Wallet.Current);
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            var invalid = new PointerEventData(eventSystem)
                { pointerId = 5, position = Camera.main.WorldToScreenPoint(new Vector2(-1.9f, -2.6f)),
                    pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject } };
            surface.OnPointerDown(invalid);
            Assert.IsTrue(controller.HasPreview);
            Assert.AreEqual(400, controller.Session.Wallet.Current);
            surface.OnPointerUp(invalid);
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(400, controller.Session.Wallet.Current);
            var valid = new PointerEventData(eventSystem)
                { pointerId = 5, position = Camera.main.WorldToScreenPoint(new Vector2(0, -2.5f)),
                    pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject } };
            surface.OnPointerDown(valid);
            Assert.AreEqual(0, controller.Session.Combat.ActiveTowerCount);
            surface.OnPointerUp(valid);
            Assert.AreEqual(1, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(300, controller.Session.Wallet.Current);
            surface.OnPointerUp(valid);
            Assert.AreEqual(1, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(300, controller.Session.Wallet.Current);
            controller.SelectTowerAt(new Vector2(0, -2.5f));
            Button("SELL").onClick.Invoke();
            Assert.AreEqual(0, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(370, controller.Session.Wallet.Current);
            Assert.IsFalse(controller.SellSelectedTower());
            controller.ChooseTower(controller.Cannon);
            controller.CancelPlacement();
            Assert.AreEqual(370, controller.Session.Wallet.Current);
            TowerShopDragSource cannonShop = null;
            foreach (var item in shop) if (item.name == "CANNON 180") cannonShop = item;
            var drag = new PointerEventData(eventSystem)
                { pointerId = 17, position = Camera.main.WorldToScreenPoint(new Vector2(0, -1.5f)) };
            cannonShop.OnBeginDrag(drag);
            drag.pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject };
            cannonShop.OnDrag(drag);
            cannonShop.OnEndDrag(drag);
            Assert.AreEqual(1, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(190, controller.Session.Wallet.Current);
            Assert.IsFalse(controller.HasPreview);
        }

        [UnityTest]
        public IEnumerator PauseSpeedAndTowerManagementWorkDuringCombat()
        {
            yield return Load();
            var controller = Controller();
            controller.ChooseTower(controller.Archer);
            controller.ProposeAtWorld(new Vector2(0, -2.5f));
            Assert.IsTrue(controller.ConfirmPlacement());
            Button("START WAVE").onClick.Invoke();
            controller.SimulateFrame(0.1f);
            var session = controller.Session;
            Assert.Greater(session.Enemies.ActiveCount, 0);
            Button("SPEED 1x").onClick.Invoke();
            Button("SPEED 1x").onClick.Invoke();
            Assert.AreEqual(3, session.Clock.Speed);
            Button("PAUSE").onClick.Invoke();
            Assert.AreEqual(LevelState.TacticalPause, session.State);
            double time = session.Clock.SimulationTime;
            float distance = session.Enemies.Active[0].Enemy.DistanceTravelled;
            controller.SimulateFrame(10);
            Assert.AreEqual(time, session.Clock.SimulationTime);
            Assert.AreEqual(distance, session.Enemies.Active[0].Enemy.DistanceTravelled);
            controller.ChooseTower(controller.Cannon);
            controller.ProposeAtWorld(new Vector2(0, -1.5f));
            Assert.IsTrue(controller.ConfirmPlacement());
            controller.SelectTowerAt(new Vector2(0, -1.5f));
            Assert.IsTrue(controller.SellSelectedTower());
            Button("PAUSE").onClick.Invoke();
            Assert.AreEqual(LevelState.Combat, session.State);
            controller.SimulateFrame(0.1f);
            Assert.Greater(session.Clock.SimulationTime, time);
            Assert.AreEqual(3, session.Clock.Speed);
        }

        [UnityTest]
        public IEnumerator ArrivalWaveRewardAutoStartDefeatAndRetryWork()
        {
            yield return Load();
            var controller = Controller();
            var session = controller.Session;
            Button("AUTO OFF").onClick.Invoke();
            Button("START WAVE").onClick.Invoke();
            Until(session, () => session.CompletedWaves == 1);
            Assert.AreEqual(450, session.Wallet.Current);
            Assert.AreEqual(8, session.Enemies.ReachedCount);
            Assert.AreEqual(0, session.Enemies.KilledCount);
            Assert.AreEqual(LevelState.Preparation, session.State);
            session.AdvanceFrame(0.1f);
            Assert.AreEqual(LevelState.Combat, session.State);
            Assert.AreEqual(2, session.CurrentWaveNumber);
            controller.ChooseTower(controller.Archer);
            controller.ProposeAtWorld(new Vector2(0, -2.5f));
            Assert.IsTrue(controller.HasPreview);
            Until(session, () => session.State == LevelState.Defeat);
            Assert.AreEqual(0, session.Enemies.Castle.Current);
            Assert.IsFalse(controller.HasPreview);
            Assert.IsNull(controller.PendingTower);
            Assert.AreEqual(1, session.CompletedWaves);
            Assert.AreEqual(450, session.Wallet.Current);
            Button("RETRY").onClick.Invoke();
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(20, session.Enemies.Castle.Current);
            Assert.IsFalse(session.AutoStart);
            Assert.AreEqual(1, session.Clock.Speed);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }

        [UnityTest]
        public IEnumerator FiveWaveCombatStrategyCanWinAndRetry()
        {
            yield return Load();
            var controller = Controller();
            var session = controller.Session;
            var positions = new[]
            {
                new Vector2(0, -2.5f), new Vector2(-0.9f, -2.5f), new Vector2(0.9f, -2.5f),
                new Vector2(0, -1.5f), new Vector2(-1.2f, 1.5f), new Vector2(1.9f, 2.4f),
                new Vector2(-1.5f, 2.7f), new Vector2(0.9f, 3.1f), new Vector2(1.6f, -0.3f),
                new Vector2(-1.35f, 0.5f), new Vector2(0.2f, 3.2f)
            };
            int nextPosition = 0, placements = 0;
            string placementLog = "";
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(session.TryPurchase("archer", positions[nextPosition++], out _, out var reason), reason.ToString());
                placements++;
                placementLog += $"prep {positions[i]}; ";
            }
            Assert.IsTrue(session.StartWave());
            int frames = 0;
            while (session.State != LevelState.Victory && session.State != LevelState.Defeat && frames++ < 6000)
            {
                if (session.State == LevelState.Preparation) Assert.IsTrue(session.StartWave());
                if (nextPosition < positions.Length && session.Wallet.Current >= 100)
                {
                    if (session.TryPurchase("archer", positions[nextPosition], out _, out _))
                    {
                        placements++;
                        placementLog += $"wave {session.CurrentWaveNumber} {positions[nextPosition]}; ";
                    }
                    nextPosition++;
                }
                session.AdvanceFrame(0.1f);
            }
            Debug.Log($"M3 strategy: {placements} Archer towers placed; state {session.State}; waves {session.CompletedWaves}; castle {session.Enemies.Castle.Current}; kills {session.Enemies.KilledCount}; escaped {session.Enemies.ReachedCount}; gold {session.Wallet.Current}. Placements: {placementLog}");
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.AreEqual(5, session.CompletedWaves);
            Assert.Greater(session.Enemies.Castle.Current, 0);
            Assert.AreEqual(88, session.Enemies.KilledCount + session.Enemies.ReachedCount);
            Assert.AreEqual(690, session.Wallet.TotalEarned);
            Assert.AreEqual(1000, session.Wallet.TotalSpent);
            Assert.IsFalse(session.StartWave());
            Assert.IsFalse(session.TryPurchase("archer", new Vector2(0, -2.5f), out _, out _));
            Button("RETRY").onClick.Invoke();
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(0, session.Enemies.ActiveCount);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
        }

        [UnityTest]
        public IEnumerator UnaffordableReleaseAndRetryDuringActiveWaveAreSafe()
        {
            yield return Load();
            var controller = Controller();
            var session = controller.Session;
            var positions = new[] { new Vector2(0, -2.5f), new Vector2(-0.9f, -2.5f),
                new Vector2(0.9f, -2.5f), new Vector2(0, -1.5f) };
            foreach (var position in positions)
                Assert.IsTrue(session.TryPurchase("archer", position, out _, out _));
            Assert.AreEqual(0, session.Wallet.Current);
            controller.ChooseTower(controller.Cannon);
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            var unaffordable = new PointerEventData(EventSystem.current)
                { pointerId = 72, position = Camera.main.WorldToScreenPoint(new Vector2(-1.2f, 1.5f)),
                    pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject } };
            surface.OnPointerDown(unaffordable); surface.OnPointerUp(unaffordable);
            Assert.IsFalse(controller.HasPreview);
            Assert.AreEqual(controller.Cannon, controller.PendingTower);
            Assert.AreEqual(0, session.Wallet.Current);
            Assert.AreEqual(4, session.Combat.ActiveTowerCount);
            controller.Retry();
            controller.ChooseTower(controller.Archer);
            var valid = new PointerEventData(EventSystem.current)
                { pointerId = 73, position = Camera.main.WorldToScreenPoint(positions[0]),
                    pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject } };
            surface.OnPointerDown(valid); surface.OnPointerUp(valid);
            Assert.AreEqual(1, session.Combat.ActiveTowerCount);
            Button("START WAVE").onClick.Invoke();
            controller.SimulateFrame(0.1f);
            Assert.Greater(session.Wave.PendingCount, 0);
            Assert.Greater(session.Enemies.ActiveCount, 0);
            Assert.Greater(session.Combat.ActiveProjectileCount, 0);
            controller.ChooseTower(controller.Cannon);
            controller.ProposeAtWorld(new Vector2(0, -1.5f));
            Assert.IsTrue(controller.HasPreview);
            controller.Retry();
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(0, session.Enemies.ActiveCount);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.IsFalse(controller.HasPreview);
            Assert.IsTrue(session.StartWave());
        }
    }
}
