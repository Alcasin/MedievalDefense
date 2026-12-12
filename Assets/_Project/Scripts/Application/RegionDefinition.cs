using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Campaign Region")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [SerializeField] private string regionId;
        [SerializeField] private string displayName;
        [SerializeField] private int order;
        [SerializeField] private CampaignLevelDefinition[] levels;

        public string RegionId => regionId;
        public string DisplayName => displayName;
        public int Order => order;
        public CampaignLevelDefinition[] Levels => levels;
    }
}
