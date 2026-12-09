using System.Collections;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class RouteAndEnemyPlayModeTests
    {
        private IEnumerator LoadScene()
        {
            SceneManager.LoadScene("M1_RouteAndEnemy");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothRoutesSpawnMoveAndDamageCastleOnce()
        {
            yield return LoadScene();
            var controller = Object.FindFirstObjectByType<M1DebugController>();
            Assert.IsNotNull(controller);
            Assert.AreEqual("goblin", controller.Goblin.EnemyId);
            Assert.AreNotEqual(controller.RouteA.BuildRoute().TotalLength, controller.RouteB.BuildRoute().TotalLength);
            Assert.AreEqual(controller.RouteA.BuildRoute().End, controller.RouteB.BuildRoute().End);
            var session = controller.Session;
            controller.SpawnRouteA();
            controller.SpawnRouteB();
            Assert.AreEqual(2, session.ActiveCount);
            Assert.AreNotEqual(session.Active[0].Enemy.Route.Id, session.Active[1].Enemy.Route.Id);
            controller.Simulate(1);
            Assert.Greater(session.Active[0].Enemy.DistanceTravelled, 0);
            controller.Simulate(100);
            Assert.AreEqual(0, session.ActiveCount);
            Assert.AreEqual(2, session.ReachedCount);
            Assert.AreEqual(session.Castle.Maximum - 2, session.Castle.Current);
            controller.Simulate(100);
            Assert.AreEqual(session.Castle.Maximum - 2, session.Castle.Current);
        }

        [UnityTest]
        public IEnumerator DamagePoolingAndResetAreSafe()
        {
            yield return LoadScene();
            var controller = Object.FindFirstObjectByType<M1DebugController>();
            var session = controller.Session;
            controller.SpawnRouteA();
            var old = session.Active[0];
            controller.DamageFirst();
            Assert.AreEqual(20, old.Enemy.Health);
            controller.KillAll();
            Assert.AreEqual(0, session.ActiveCount);
            Assert.AreEqual(1, session.KilledCount);
            Assert.AreEqual(session.Castle.Maximum, session.Castle.Current);
            Assert.IsFalse(old.IsCurrent);
            controller.SpawnRouteB();
            Assert.AreSame(old.Enemy, session.Active[0].Enemy);
            Assert.AreEqual(30, session.Active[0].Enemy.Health);
            Assert.AreEqual(0, session.Active[0].Enemy.DistanceTravelled);
            Assert.AreEqual(0, session.Pool.InUse - session.ActiveCount);
            controller.SpawnGroup();
            Assert.Greater(session.PendingCount, 0);
            controller.ResetSession();
            Assert.AreEqual(0, session.ActiveCount);
            Assert.AreEqual(0, session.PendingCount);
            Assert.AreEqual(0, session.SpawnedCount);
            Assert.AreEqual(0, session.KilledCount);
            Assert.AreEqual(session.Castle.Maximum, session.Castle.Current);
            controller.Simulate(100);
            Assert.AreEqual(0, session.ActiveCount);
            controller.SpawnRouteA();
            Assert.AreEqual(1, session.ActiveCount);
        }

        [UnityTest]
        public IEnumerator DebugButtonsAreWiredAfterRepeatedReset()
        {
            yield return LoadScene();
            var controller = Object.FindFirstObjectByType<M1DebugController>();
            var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            Assert.AreEqual(6, buttons.Length);
            Button Find(string name)
            {
                foreach (var button in buttons) if (button.name == name) return button;
                Assert.Fail("Missing button: " + name);
                return null;
            }
            Find("SPAWN A").onClick.Invoke();
            Find("SPAWN B").onClick.Invoke();
            Assert.AreEqual(2, controller.Session.ActiveCount);
            Find("DAMAGE FIRST").onClick.Invoke();
            Assert.AreEqual(20, controller.Session.Active[0].Enemy.Health);
            Find("RESET").onClick.Invoke();
            Assert.AreEqual(0, controller.Session.ActiveCount);
            Find("SPAWN A").onClick.Invoke();
            Assert.AreEqual(1, controller.Session.ActiveCount);
            Find("KILL ALL").onClick.Invoke();
            Assert.AreEqual(0, controller.Session.ActiveCount);
            Assert.AreEqual(1, controller.Session.KilledCount);
        }
        [UnityTest]
        public IEnumerator GroupAndStressSimulationRecyclesTwoHundredEnemies()
        {
            yield return LoadScene();
            var controller = Object.FindFirstObjectByType<M1DebugController>();
            var session = controller.Session;
            controller.SpawnGroup();
            controller.Simulate(1);
            Assert.Greater(session.SpawnedCount, 1);
            controller.ResetSession();
            for (int i = 0; i < 200; i++) session.Spawn(i % 2);
            Assert.AreEqual(200, session.ActiveCount);
            Assert.AreEqual(200, session.Pool.InUse);
            controller.Simulate(100);
            Assert.AreEqual(0, session.ActiveCount);
            Assert.AreEqual(0, session.Pool.InUse);
            Assert.AreEqual(200, session.ReachedCount);
            Assert.AreEqual(0, session.Castle.Current);
        }
    }
}


