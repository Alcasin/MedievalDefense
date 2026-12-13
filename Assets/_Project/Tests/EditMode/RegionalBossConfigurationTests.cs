using System;
using System.Linq;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class RegionalBossConfigurationTests
    {
        private const string Root = "Assets/_Project/Data/M5_Enemies/Ogre_Warlord";
        private const string CampaignPath = "Assets/_Project/Data/M7_Campaign/M7_Campaign.asset";

        private static EnemyDefinition Load(string suffix) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Root + suffix + ".asset");

        [Test]
        public void AuthoredBossWavesUseOnlyApprovedRegionalHealthAndPreserveOtherParameters()
        {
            var original = Load(""); var frost = Load("_Frostlands"); var ash = Load("_Ashlands");
            Assert.IsNotNull(original); Assert.IsNotNull(frost); Assert.IsNotNull(ash);
            Assert.AreEqual(1500,original.MaximumHealth);
            Assert.AreEqual(2500,frost.MaximumHealth);
            Assert.AreEqual(3000,ash.MaximumHealth);
            CheckOtherParameters(original,frost);
            CheckOtherParameters(original,ash);

            var levels = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath).Validate();
            Assert.AreEqual(12,levels.Length);
            Assert.AreEqual(164,levels.Sum(l=>l.Battle.Waves.Length));
            var expected = new[] { new { Index=3, Asset=original }, new { Index=7, Asset=frost },
                new { Index=11, Asset=ash } };
            int bosses = 0;
            foreach (var item in expected)
            {
                var waves = levels[item.Index].Battle.Waves;
                var final = waves[waves.Length-1];
                var groups = final.Groups.Where(g=>g.Enemy.IsBoss).ToArray();
                Assert.AreEqual(1,groups.Length,levels[item.Index].LevelId);
                Assert.AreEqual(1,groups[0].Count);
                Assert.AreSame(item.Asset,groups[0].Enemy);
                Assert.AreEqual("ogre_warlord",groups[0].Enemy.EnemyId);
                bosses += groups[0].Count;
            }
            Assert.AreEqual(3,bosses);
            foreach (int other in Enumerable.Range(0,12).Except(expected.Select(x=>x.Index)))
                Assert.IsFalse(levels[other].Battle.Waves.SelectMany(w=>w.Groups).Any(g=>g.Enemy.IsBoss));

            var m5 = AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/_Project/Data/M5_Waves/Wave_08.asset");
            var m6 = AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/_Project/Data/M6_Waves/Wave_10.asset");
            Assert.IsTrue(m5.Groups.Any(g=>ReferenceEquals(g.Enemy,original)));
            Assert.IsTrue(m6.Groups.Any(g=>ReferenceEquals(g.Enemy,original)));
        }

        [Test]
        public void PoolReuseHealthRatioPhasesAndHealingFollowActiveDefinition()
        {
            var original=Load("").ToStats(); var frost=Load("_Frostlands").ToStats();
            var ash=Load("_Ashlands").ToStats();
            var a=new Route("route_a",new[] { Vector2.zero,new Vector2(12,0) });
            var b=new Route("route_b",new[] { new Vector2(0,2),new Vector2(12,2) });
            var session=new EnemySession(original,a,b,100,1);
            int killed=0,arrived=0,phases=0;
            session.Removed += (_,outcome)=> { if (outcome==EnemyOutcome.Died) killed++;
                if (outcome==EnemyOutcome.ReachedDestination) arrived++; };
            session.BossPhaseChanged += (_,__)=>phases++;
            foreach (var stats in new[] { frost,original,ash,frost })
            {
                var lease=session.Spawn(0,stats);
                Assert.AreEqual(stats.MaximumHealth,lease.Enemy.MaximumHealth);
                Assert.AreEqual(stats.MaximumHealth,lease.Enemy.Health);
                Assert.AreEqual(BossPhase.Normal,lease.Enemy.Phase);
                Assert.IsTrue(session.Damage(lease,stats.MaximumHealth*.5f));
                Assert.AreEqual(BossPhase.Enraged,lease.Enemy.Phase);
                Assert.IsTrue(session.Damage(lease,stats.MaximumHealth*.25f));
                Assert.AreEqual(BossPhase.Berserk,lease.Enemy.Phase);
                Assert.AreEqual(stats.MaximumHealth*.75f,lease.Heal(stats.MaximumHealth*2));
                Assert.AreEqual(stats.MaximumHealth,lease.Enemy.Health);
                Assert.IsTrue(session.Damage(lease,stats.MaximumHealth));
                Assert.IsFalse(lease.IsCurrent);
                Assert.AreEqual(1,session.Pool.Available);
            }
            Assert.AreEqual(4,killed);
            Assert.AreEqual(0,arrived);
            Assert.AreEqual(8,phases);
            Assert.AreEqual(0,session.ActiveCount);
        }

        private static void CheckOtherParameters(EnemyDefinition expected,EnemyDefinition actual)
        {
            Assert.AreEqual(expected.EnemyId,actual.EnemyId);
            Assert.AreEqual(expected.DisplayName,actual.DisplayName);
            Assert.AreEqual(expected.BaseSpeed,actual.BaseSpeed);
            Assert.AreEqual(expected.CastleDamage,actual.CastleDamage);
            Assert.AreEqual(expected.KillReward,actual.KillReward);
            Assert.AreEqual(expected.PhysicalArmor,actual.PhysicalArmor);
            Assert.AreEqual(expected.CollisionRadius,actual.CollisionRadius);
            Assert.AreEqual(expected.RegenerationRate,actual.RegenerationRate);
            Assert.AreEqual(expected.RegenerationDelay,actual.RegenerationDelay);
            Assert.AreEqual(expected.AuraRadius,actual.AuraRadius);
            Assert.AreEqual(expected.AuraHealingRate,actual.AuraHealingRate);
            Assert.AreEqual(expected.AuraHaste,actual.AuraHaste);
            Assert.AreEqual(expected.SlowResistance,actual.SlowResistance);
            Assert.AreEqual(expected.IsBoss,actual.IsBoss);
            Assert.AreEqual(expected.EnrageThreshold,actual.EnrageThreshold);
            Assert.AreEqual(expected.BerserkThreshold,actual.BerserkThreshold);
            Assert.AreEqual(expected.EnrageSpeedMultiplier,actual.EnrageSpeedMultiplier);
            Assert.AreEqual(expected.BerserkSpeedMultiplier,actual.BerserkSpeedMultiplier);
            Assert.AreSame(expected.PlaceholderPrefab,actual.PlaceholderPrefab);
        }
    }
}
