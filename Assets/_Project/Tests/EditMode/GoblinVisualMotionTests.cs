using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class GoblinVisualMotionTests
    {
        private GameObject view;
        private GoblinVisualMotion motion;
        private SpriteRenderer sprite;
        private EnemyPool pool;
        private EnemyStats stats;
        private Route route;
        private EnemyLease lease;

        [SetUp]
        public void SetUp()
        {
            view = new GameObject("Visual Goblin", typeof(SpriteRenderer), typeof(GoblinVisualMotion));
            view.transform.localScale = Vector3.one * .3f;
            sprite = view.GetComponent<SpriteRenderer>();
            motion = view.GetComponent<GoblinVisualMotion>();
            pool = new EnemyPool(1);
            stats = new EnemyStats("goblin", 30, 1, 1, 5);
            route = new Route("test", new[] { Vector2.zero, Vector2.up, Vector2.one, new Vector2(-1, 1) });
            lease = pool.Acquire(stats, route);
            motion.Initialize(lease, sprite);
        }

        [TearDown]
        public void TearDown()
        {
            if (lease.IsCurrent) pool.Release(lease);
            Object.DestroyImmediate(view);
        }

        [Test]
        public void InterpolationIsBoundedAndNeverChangesAuthoritativePosition()
        {
            Assert.IsTrue(motion.IsInitialized);
            Assert.AreEqual(Vector2.zero, (Vector2)view.transform.position);
            lease.Tick(SimulationClock.FixedStep);
            Vector2 authoritative = lease.Enemy.Position;
            motion.Render(lease, 1, 0f, LevelState.Combat);
            Assert.AreEqual(0f, motion.RenderedDistance);
            motion.Render(lease, 0, SimulationClock.FixedStep * .5f, LevelState.Combat);
            Assert.Greater(motion.RenderedDistance, 0f);
            Assert.Less(motion.RenderedDistance, lease.Enemy.DistanceTravelled);
            Assert.LessOrEqual(Vector2.Distance(view.transform.position,
                route.EvaluatePosition(motion.RenderedDistance)), .0121f);
            motion.Render(lease, 0, SimulationClock.FixedStep * 4f, LevelState.Combat);
            Assert.AreEqual(lease.Enemy.DistanceTravelled, motion.RenderedDistance, .00001f);
            Assert.AreEqual(authoritative, lease.Enemy.Position);
            Assert.AreEqual(SimulationClock.FixedStep, lease.Enemy.DistanceTravelled, .00001f);
        }

        [Test]
        public void RouteTurnsFlipHorizontallyWithoutRotatingSprite()
        {
            lease.Tick(1f);
            motion.Render(lease, 1, SimulationClock.FixedStep, LevelState.Combat);
            Assert.IsFalse(sprite.flipX);
            lease.Tick(.5f);
            motion.Render(lease, 1, SimulationClock.FixedStep, LevelState.Combat);
            Assert.IsFalse(sprite.flipX);
            lease.Tick(.5f);
            motion.Render(lease, 1, SimulationClock.FixedStep, LevelState.Combat);
            Assert.IsTrue(sprite.flipX);
            Assert.AreEqual(Quaternion.identity, view.transform.rotation);
            Assert.AreEqual(new Vector2(1, 1), lease.Enemy.Position);
        }

        [Test]
        public void PauseFreezesCosmeticsAndPoolReuseResetsThem()
        {
            lease.Tick(.5f);
            motion.Render(lease, 1, SimulationClock.FixedStep * .5f, LevelState.Combat);
            var pausedPosition = view.transform.position;
            var pausedScale = view.transform.localScale;
            motion.Render(lease, 0, SimulationClock.FixedStep, LevelState.TacticalPause);
            Assert.AreEqual(pausedPosition, view.transform.position);
            Assert.AreEqual(pausedScale, view.transform.localScale);
            motion.Release();
            Assert.IsFalse(motion.IsInitialized);
            Assert.IsFalse(sprite.flipX);
            Assert.AreEqual(Vector3.zero, view.transform.position);
            Assert.AreEqual(Vector3.one * .3f, view.transform.localScale);
            Assert.IsTrue(pool.Release(lease));
            lease = pool.Acquire(stats, route);
            motion.Initialize(lease, sprite);
            Assert.IsTrue(motion.IsInitialized);
            Assert.AreEqual(0f, motion.RenderedDistance);
            Assert.AreEqual(Vector3.zero, view.transform.position);
        }

        [TestCase("skeleton")]
        [TestCase("armored_orc")]
        [TestCase("stone_golem")]
        [TestCase("troll")]
        [TestCase("dark_shaman")]
        [TestCase("ogre_warlord")]
        public void OtherFamiliesShareBoundedPoolSafeVisualMotion(string id)
        {
            motion.Release();
            Assert.IsTrue(pool.Release(lease));
            stats = new EnemyStats(id, 100, 1, 1, 1, isBoss: id == "ogre_warlord");
            lease = pool.Acquire(stats, route);
            motion.Initialize(lease, sprite);
            lease.Tick(SimulationClock.FixedStep);
            Vector2 authoritative = lease.Enemy.Position;
            motion.Render(lease, 1, SimulationClock.FixedStep * .5f, LevelState.Combat);
            Assert.LessOrEqual(Vector2.Distance(view.transform.position,
                route.EvaluatePosition(motion.RenderedDistance)), .0121f);
            Assert.AreEqual(authoritative, lease.Enemy.Position);
            Assert.IsTrue(lease.ApplyFreeze(.5f));
            lease.Tick(SimulationClock.FixedStep);
            motion.Render(lease, 1, SimulationClock.FixedStep, LevelState.Combat);
            Assert.AreEqual(new Vector3(.3f, .3f, 1f), view.transform.localScale);
            motion.Release();
            Assert.IsFalse(motion.IsInitialized);
            Assert.AreEqual(Vector3.zero, view.transform.position);
        }
    }
}
