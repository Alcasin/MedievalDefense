using System.Linq;
using System.Reflection;
using MedievalDefense.Application;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEditor;

namespace MedievalDefense.Tests.EditMode
{
    public sealed class RewardedBonusTests
    {
        [Test]
        public void EveryAuthoredLevelGetsExactlyOneRoundedBonusBoundToItsAttempt()
        {
            var campaign = AssetDatabase.FindAssets("t:CampaignDefinition")
                .Select(guid => AssetDatabase.LoadAssetAtPath<CampaignDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Single();
            var levels = campaign.Regions.SelectMany(region => region.Levels).ToArray();
            Assert.AreEqual(12, levels.Length);
            // Authorization construction is intentionally inaccessible to game callers and test assemblies.
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(CampaignBattleController).Assembly.GetType("MedievalDefense.Presentation.BattleBonusAuthorization", true);
            var constructor = type.GetConstructor(flags, null, new[] { typeof(string) }, null);
            var consume = type.GetMethod("Consume", flags);
            foreach (var level in levels)
            {
                object authorization = constructor.Invoke(new object[] { level.LevelId });
                string attempt = (string)type.GetProperty("AttemptId", flags).GetValue(authorization);
                var gold = level.Battle.StartingGold;
                int Read(string id, string key) => (int)consume.Invoke(authorization, new object[] { id, key, gold });
                Assert.Zero(Read("wrong level", attempt));
                Assert.Zero(Read(level.LevelId, "wrong attempt"));
                int bonus = Read(level.LevelId, attempt);
                Assert.AreEqual((int)System.Math.Floor(gold * 0.10m), bonus, level.LevelId);
                Assert.Zero(Read(level.LevelId, attempt));
                var wallet = new GoldWallet(gold, bonus);
                Assert.AreEqual(gold + bonus, wallet.Current);
                Assert.AreEqual(bonus, wallet.StartingBonusGold);
                Assert.Zero(wallet.TotalEarned);
            }
        }
    }
}
