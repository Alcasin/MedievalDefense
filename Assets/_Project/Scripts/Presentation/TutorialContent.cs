namespace MedievalDefense.Presentation
{
    internal static class TutorialContent
    {
        internal static string Tower(string id)
        {
            switch (id)
            {
                case "archer": return "Archer: Fast attacks against individual enemies.";
                case "cannon": return "Cannon: Powerful attacks against tougher enemies.";
                case "bomb": return "Bomb: Damage groups with explosions.";
                case "frost": return "Frost: Slow enemies so towers can attack longer.";
                case "tesla": return "Tesla: Lightning chains between nearby enemies.";
                case "ballista": return "Ballista: Bolts pierce multiple enemies.";
                case "inferno": return "Inferno: Sustained attacks against durable targets.";
                default: return null;
            }
        }

        internal static string Enemy(string id)
        {
            switch (id)
            {
                case "skeleton": return "Skeletons move quickly and often arrive in groups.";
                case "armored_orc": return "Armor reduces physical damage. Magic bypasses armor.";
                case "stone_golem": return "Stone Golems are slow and have high health.";
                case "troll": return "Trolls regenerate after avoiding damage.";
                case "dark_shaman": return "Dark Shamans heal and speed up nearby allies.";
                case "ogre_warlord": return "The Ogre Warlord becomes faster as its health falls.";
                default: return null;
            }
        }

        internal static string Control(string id)
        {
            switch (id)
            {
                case "pause": return "Pause to plan your defense.";
                case "speed": return "Change the game speed whenever you like.";
                case "auto": return "Enable Auto Start to launch later waves automatically.";
                default: return null;
            }
        }
    }
}
