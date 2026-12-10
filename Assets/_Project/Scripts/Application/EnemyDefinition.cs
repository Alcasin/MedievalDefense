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
        [SerializeField, Min(0)] private float regenerationRate;
        [SerializeField, Min(0)] private float regenerationDelay;
        [SerializeField, Min(0)] private float auraRadius;
        [SerializeField, Min(0)] private float auraHealingRate;
        [SerializeField, Min(0)] private float auraHaste;
        [SerializeField, Range(0, 1)] private float slowResistance;
        [SerializeField] private bool isBoss;
        [SerializeField, Range(0, 1)] private float enrageThreshold = 0.5f;
        [SerializeField, Range(0, 1)] private float berserkThreshold = 0.25f;
        [SerializeField, Min(1)] private float enrageSpeedMultiplier = 1.4f;
        [SerializeField, Min(1)] private float berserkSpeedMultiplier = 1.8f;
        [SerializeField] private GameObject placeholderPrefab;

        public string EnemyId => enemyId;
        public string DisplayName => displayName;
        public float MaximumHealth => maximumHealth;
        public float BaseSpeed => baseSpeed;
        public int CastleDamage => castleDamage;
        public int KillReward => killReward;
        public float PhysicalArmor => physicalArmor;
        public float CollisionRadius => collisionRadius;
        public float RegenerationRate => regenerationRate;
        public float RegenerationDelay => regenerationDelay;
        public float AuraRadius => auraRadius;
        public float AuraHealingRate => auraHealingRate;
        public float AuraHaste => auraHaste;
        public float SlowResistance => slowResistance;
        public bool IsBoss => isBoss;
        public float EnrageThreshold => enrageThreshold;
        public float BerserkThreshold => berserkThreshold;
        public float EnrageSpeedMultiplier => enrageSpeedMultiplier;
        public float BerserkSpeedMultiplier => berserkSpeedMultiplier;
        public GameObject PlaceholderPrefab => placeholderPrefab;
        public EnemyStats ToStats() => new EnemyStats(enemyId, maximumHealth, baseSpeed, castleDamage, killReward,
            physicalArmor, collisionRadius, regenerationRate, regenerationDelay, auraRadius, auraHealingRate,
            auraHaste, slowResistance, isBoss, enrageThreshold, berserkThreshold,
            enrageSpeedMultiplier, berserkSpeedMultiplier);

        private void OnValidate()
        {
            maximumHealth = Mathf.Max(1, maximumHealth);
            baseSpeed = Mathf.Max(0.01f, baseSpeed);
            castleDamage = Mathf.Max(0, castleDamage);
            killReward = Mathf.Max(0, killReward);
            physicalArmor = Mathf.Max(0, physicalArmor);
            collisionRadius = Mathf.Max(0.01f, collisionRadius);
            regenerationRate = Mathf.Max(0, regenerationRate);
            regenerationDelay = Mathf.Max(0, regenerationDelay);
            auraRadius = Mathf.Max(0, auraRadius);
            auraHealingRate = Mathf.Max(0, auraHealingRate);
            auraHaste = Mathf.Max(0, auraHaste);
            slowResistance = Mathf.Clamp01(slowResistance);
            if (isBoss)
            {
                enrageThreshold = Mathf.Clamp(enrageThreshold, 0.01f, 0.99f);
                berserkThreshold = Mathf.Clamp(berserkThreshold, 0.001f, enrageThreshold - 0.001f);
                enrageSpeedMultiplier = Mathf.Max(1, enrageSpeedMultiplier);
                berserkSpeedMultiplier = Mathf.Max(enrageSpeedMultiplier, berserkSpeedMultiplier);
            }
        }
    }
}
