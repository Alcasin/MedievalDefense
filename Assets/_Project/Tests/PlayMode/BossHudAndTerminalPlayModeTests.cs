using System.Collections;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class BossHudAndTerminalPlayModeTests
    {
        private static IEnumerator Load()
        {
            SceneManager.LoadScene("M5_EnemyRoster");
            yield return null;
        }

        private static EnemyStats Boss() => new EnemyStats("ogre_warlord", 1500, 0.55f, 20, 100,
            physicalArmor: 10, collisionRadius: 0.5f, slowResistance: 0.5f, isBoss: true);

        private static Bounds RelativeBounds(RectTransform safe, RectTransform child)
            => RectTransformUtility.CalculateRelativeRectTransformBounds(safe, child);

        private static bool Overlaps(Bounds a, Bounds b) =>
            a.min.x < b.max.x && a.max.x > b.min.x && a.min.y < b.max.y && a.max.y > b.min.y;

        [UnityTest]
        public IEnumerator BossBarUsesSerializedSafeAreaSlotBelowHudAtPortraitReferenceSize()
        {
            yield return Load();
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.AreEqual(new Vector2(1080, 1920), scaler.referenceResolution);
            var safe = canvas.transform.Find("Safe Area") as RectTransform;
            var header = safe.Find("M3 Gameplay HUD") as RectTransform;
            var controls = safe.Find("M4 Gameplay Controls") as RectTransform;
            var area = safe.Find("Boss Health Area") as RectTransform;
            Assert.IsNotNull(area);
            Assert.AreEqual(new Vector2(0.08f, 1), area.anchorMin);
            Assert.AreEqual(new Vector2(0.92f, 1), area.anchorMax);
            Assert.AreEqual(-296, area.anchoredPosition.y);
            Assert.AreEqual(30, area.sizeDelta.y);
            Canvas.ForceUpdateCanvases();
            var areaBounds = RelativeBounds(safe, area);
            Assert.IsFalse(Overlaps(areaBounds, RelativeBounds(safe, header)));
            Assert.IsFalse(Overlaps(areaBounds, RelativeBounds(safe, controls)));
            Assert.IsFalse(Overlaps(areaBounds, RelativeBounds(safe, safe.Find("M3 Gameplay HUD/Status") as RectTransform)));
            Assert.IsFalse(Overlaps(areaBounds, RelativeBounds(safe, safe.Find("M3 Gameplay HUD/Tower Details") as RectTransform)));
            Assert.IsFalse(Overlaps(areaBounds, RelativeBounds(safe, safe.Find("M3 Gameplay HUD/Wave Preview") as RectTransform)));
            var controller = Object.FindFirstObjectByType<M3GameController>();
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            controller.Session.Enemies.Spawn(0, Boss());
            controller.SimulateFrame(0);
            var bar = GameObject.Find("Boss Health Bar");
            Assert.IsNotNull(bar);
            Assert.AreEqual(area, bar.transform.parent);
            Assert.IsFalse(Overlaps(RelativeBounds(safe, bar.GetComponent<RectTransform>()), RelativeBounds(safe, header)));
        }

        [UnityTest]
        public IEnumerator BossBarTracksDamageHealingPhaseDeathArrivalDefeatAndRetry()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var boss = session.Enemies.Spawn(0, Boss());
            controller.SimulateFrame(0);
            var bar = GameObject.Find("Boss Health Bar");
            var fill = bar.transform.Find("Fill").GetComponent<Image>();
            var label = bar.transform.Find("Label").GetComponent<Text>();
            Assert.AreEqual(1, fill.fillAmount);
            StringAssert.Contains("1500/1500", label.text);
            Assert.IsTrue(session.Enemies.Damage(boss, 750));
            controller.SimulateFrame(0);
            Assert.AreEqual(0.5f, fill.fillAmount, 0.0001f);
            StringAssert.Contains("ENRAGED", label.text);
            Assert.AreEqual(100, boss.Heal(100));
            controller.SimulateFrame(0);
            Assert.AreEqual(850f / 1500f, fill.fillAmount, 0.0001f);
            StringAssert.Contains("850/1500", label.text);
            Assert.IsTrue(session.Enemies.Damage(boss, 500));
            controller.SimulateFrame(0);
            StringAssert.Contains("BERSERK", label.text);
            Assert.IsTrue(session.Enemies.Damage(boss, 1000));
            Assert.IsNull(GameObject.Find("Boss Health Bar"));

            controller.Retry();
            var arriving = session.Enemies.Spawn(0, Boss());
            arriving.SetSpeedMultiplier(1000);
            controller.SimulateFrame(0);
            Assert.IsNotNull(GameObject.Find("Boss Health Bar"));
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(1f / 30f);
            Assert.IsFalse(arriving.IsCurrent);
            Assert.AreEqual(10, session.Enemies.Castle.Current);
            Assert.IsNull(GameObject.Find("Boss Health Bar"));

            controller.Retry();
            session.Enemies.Spawn(0, Boss()); controller.SimulateFrame(0);
            Assert.IsNotNull(GameObject.Find("Boss Health Bar"));
            session.Enemies.Castle.ApplyDamage(30);
            Assert.AreEqual(LevelState.Defeat, session.State);
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            controller.Retry();
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
        }

        [UnityTest]
        public IEnumerator DefeatImmediatelyHidesProjectileViewAndShowsZeroShots()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(0, -2.5f), out _, out _));
            var target = session.Enemies.Spawn(0, new EnemyStats("durable_fixture", 1000, 1, 0, 0));
            target.SetSpeedMultiplier(0);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(1, session.Combat.ActiveProjectileCount);
            Assert.IsNotNull(GameObject.Find("Projectile"));
            float health = target.Enemy.Health;
            float damage = session.ActualDamageDealt;
            int gold = session.Wallet.Current;
            session.Enemies.Castle.ApplyDamage(30);
            Assert.AreEqual(LevelState.Defeat, session.State);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.IsNull(GameObject.Find("Projectile"));
            Assert.AreEqual(health, target.Enemy.Health);
            Assert.AreEqual(damage, session.ActualDamageDealt);
            Assert.AreEqual(gold, session.Wallet.Current);
            Text status = null;
            foreach (var label in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                if (label.text.StartsWith("CASTLE")) { status = label; break; }
            Assert.IsNotNull(status);
            StringAssert.Contains("SHOTS 0", status.text);
            controller.Retry();
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }

        [UnityTest]
        public IEnumerator FinalVictoryCancelsNewShotAndClearsBossHud()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            for (int wave = 1; wave <= 7; wave++)
            {
                Assert.IsTrue(session.StartWave());
                for (int frame = 0; frame < 500 && session.State == LevelState.Combat; frame++)
                { controller.SimulateFrame(0.1f); session.Enemies.KillAll(); }
                Assert.AreEqual(LevelState.Preparation, session.State);
            }
            Assert.IsTrue(session.StartWave());
            for (int frame = 0; frame < 500 && session.Wave.PendingCount > 0; frame++)
                controller.SimulateFrame(0.1f);
            Assert.AreEqual(LevelState.Combat, session.State);
            Assert.AreEqual(0, session.Wave.PendingCount);
            session.Enemies.KillAll();
            var durable = session.Enemies.Spawn(0, new EnemyStats("durable_fixture", 1000, 1, 0, 0));
            durable.SetSpeedMultiplier(0);
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(0, -2.5f), out _, out _));
            int launched = 0, cancelled = 0;
            session.Combat.ProjectileLaunched += _ => launched++;
            session.Combat.ProjectileRemoved += (_, outcome) => { if (outcome == ProjectileOutcome.Cancelled) cancelled++; };
            float health = durable.Enemy.Health;
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.AreEqual(1, launched);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.IsNull(GameObject.Find("Projectile"));
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            Assert.AreEqual(health, durable.Enemy.Health);
            Text status = null;
            foreach (var label in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                if (label.text.StartsWith("CASTLE")) { status = label; break; }
            Assert.IsNotNull(status);
            StringAssert.Contains("SHOTS 0", status.text);
            controller.Retry();
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }
    }
}
