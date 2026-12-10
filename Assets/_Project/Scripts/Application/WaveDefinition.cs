using System;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Wave Definition")]
    public sealed class WaveDefinition : ScriptableObject
    {
        [SerializeField] private string waveId;
        [SerializeField] private int completionReward;
        [SerializeField] private EnemySpawnGroup[] groups;
        public string WaveId => waveId;
        public EnemySpawnGroup[] Groups => groups;
        public WavePlan ToPlan(Route routeA, Route routeB)
        {
            if (groups == null || groups.Length == 0) throw new ArgumentException("Wave needs spawn groups.");
            var plans = new SpawnPlan[groups.Length];
            for (int i = 0; i < plans.Length; i++)
            {
                if (groups[i] == null) throw new ArgumentException("Missing spawn group.");
                plans[i] = groups[i].ToPlan(routeA, routeB);
            }
            return new WavePlan(waveId, completionReward, plans);
        }
    }
}
