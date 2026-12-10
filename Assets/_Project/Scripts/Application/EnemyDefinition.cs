using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Enemy Definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string enemyId = "goblin";
        [SerializeField] private string displayName = "Goblin";
        [SerializeField, Min(1)] private float maximumHealth = 30;
        [SerializeField, Min(0.01f)] private float baseSpeed = 1.4f;
        [SerializeField, Min(0)] private int castleDamage = 1;
        [SerializeField, Min(0)] private int killReward = 5;
        [SerializeField, Min(0)] private float physicalArmor;
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.2f;
        [SerializeField] private GameObject placeholderPrefab;

        public string EnemyId => enemyId;
        public string DisplayName => displayName;
        public float MaximumHealth => maximumHealth;
        public float BaseSpeed => baseSpeed;
        public int CastleDamage => castleDamage;
        public int KillReward => killReward;
        public GameObject PlaceholderPrefab => placeholderPrefab;
        public EnemyStats ToStats() => new EnemyStats(enemyId, maximumHealth, baseSpeed, castleDamage, killReward,
            physicalArmor, collisionRadius);

        private void OnValidate()
        {
            maximumHealth = Mathf.Max(1, maximumHealth);
            baseSpeed = Mathf.Max(0.01f, baseSpeed);
            castleDamage = Mathf.Max(0, castleDamage);
            killReward = Mathf.Max(0, killReward);
            physicalArmor = Mathf.Max(0, physicalArmor);
            collisionRadius = Mathf.Max(0.01f, collisionRadius);
        }
    }
}
