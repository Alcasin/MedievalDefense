using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Campaign Level")]
    public sealed class CampaignLevelDefinition : ScriptableObject
    {
        [SerializeField] private string levelId;
        [SerializeField] private string displayName;
        [SerializeField] private int order;
        [SerializeField] private string prerequisiteLevelId;
        [SerializeField] private LevelDefinition battle;
        [SerializeField] private MapDefinition map;

        public string LevelId => levelId;
        public string DisplayName => displayName;
        public int Order => order;
        public string PrerequisiteLevelId => prerequisiteLevelId;
        public LevelDefinition Battle => battle;
        public MapDefinition Map => map;
        public TowerDefinition[] AllowedTowers => battle == null ? null : battle.AvailableTowers;
    }
}
