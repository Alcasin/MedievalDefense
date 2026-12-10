using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Tower Definition")]
    public sealed class TowerDefinition : ScriptableObject
    {
        [SerializeField] private string towerId;
        [SerializeField] private string displayName;
        [SerializeField] private float damage;
        [SerializeField] private float attackInterval;
        [SerializeField] private float attackRange;
        [SerializeField] private float footprintRadius;
        [SerializeField] private float projectileSpeed;
        [SerializeField] private int purchasePrice;
        [SerializeField] private AttackBehavior attackBehavior;
        [SerializeField] private GameObject placeholderPrefab;
        [SerializeField] private Color projectileColor = Color.white;
        [SerializeField] private float projectileVisualSize = 0.12f;

        public string TowerId => towerId;
        public string DisplayName => displayName;
        public GameObject PlaceholderPrefab => placeholderPrefab;
        public Color ProjectileColor => projectileColor;
        public float ProjectileVisualSize => projectileVisualSize;
        public TowerStats ToStats() => new TowerStats(towerId, displayName, damage, attackInterval,
            attackRange, footprintRadius, projectileSpeed, purchasePrice, attackBehavior);
    }
}
