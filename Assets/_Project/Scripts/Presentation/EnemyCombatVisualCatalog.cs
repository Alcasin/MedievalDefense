using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Render-only assets. A missing image leaves the existing prefab presentation usable.
    public static class EnemyCombatVisualCatalog
    {
        private const string Root = "EnemyCombatVisuals/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly string[] LegacyDetails = { "Identity Marker", "Armor Plate" };
        public static readonly string[] EnemyFamilies =
            { "goblin", "skeleton", "armored_orc", "stone_golem", "troll", "dark_shaman", "ogre_warlord" };

        public static Sprite Enemy(string id)
        {
            if (id != "goblin") return Load(id);
            if (!Cache.TryGetValue(id, out var sprite))
            {
                sprite = M11PrototypeArt.Sprite("Goblin");
                Cache.Add(id, sprite);
            }
            return sprite;
        }
        public static Sprite Projectile(string towerId)
        {
            switch (towerId)
            {
                case "archer":
                    if (!Cache.TryGetValue("Arrow", out var arrow))
                    {
                        arrow = M11PrototypeArt.Sprite("Arrow");
                        Cache.Add("Arrow", arrow);
                    }
                    return arrow;
                case "cannon": return Load("Cannonball");
                case "bomb": return Load("Bomb");
                case "ballista": return Load("BallistaBolt");
                case "tesla": return Load("TeslaSpark");
                default: return null;
            }
        }
        public static Sprite Effect(string name) => Load(name);

        public static void HideLegacyPlaceholderDetails(Transform view)
        {
            if (view == null) return;
            foreach (var name in LegacyDetails)
            {
                var detail = view.Find(name);
                if (detail != null) detail.gameObject.SetActive(false);
            }
        }

        private static Sprite Load(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!Cache.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>(Root + name);
                Cache.Add(name, sprite);
            }
            return sprite;
        }
    }
}
