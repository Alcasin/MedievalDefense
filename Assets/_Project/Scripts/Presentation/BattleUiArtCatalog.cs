using UnityEngine;

namespace MedievalDefense.Presentation
{
    public static class BattleUiArtCatalog
    {
        private static Sprite panel;
        private static Sprite button;

        public static Sprite Panel => panel != null ? panel : panel = Resources.Load<Sprite>("BattleUI/StonePanel");
        public static Sprite Button => button != null ? button : button = Resources.Load<Sprite>("BattleUI/StoneButton");
        public static Sprite Tower(string towerId) => TowerVisualCatalog.Resolve(towerId, 1, "");
    }
}
