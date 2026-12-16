using UnityEngine;

namespace MedievalDefense.Presentation
{
    public static class CampaignMenuArtCatalog
    {
        public static Sprite Background => Resources.Load<Sprite>("CampaignMenu/Background");

        public static Sprite Region(string regionId)
        {
            switch (regionId)
            {
                case "greenlands": return Resources.Load<Sprite>("CampaignMenu/Greenlands");
                case "frostlands": return Resources.Load<Sprite>("CampaignMenu/Frostlands");
                case "ashlands": return Resources.Load<Sprite>("CampaignMenu/Ashlands");
                default: return null;
            }
        }
    }
}
