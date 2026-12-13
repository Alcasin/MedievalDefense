using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Shared, deliberately plain palette and copy for the functional mobile UI.
    internal static class FunctionalUiStyle
    {
        internal static readonly Color Ready = new Color(0.18f, 0.35f, 0.30f);
        internal static readonly Color Selected = new Color(0.40f, 0.34f, 0.13f);
        internal static readonly Color Unaffordable = new Color(0.25f, 0.25f, 0.29f);
        internal static readonly Color Locked = new Color(0.16f, 0.18f, 0.21f);
        internal static readonly Color Text = new Color(0.97f, 0.96f, 0.88f);

        internal static string Role(TowerStats stats)
        {
            switch (stats.Id)
            {
                case "archer": return "Fast Attack";
                case "cannon": return "Heavy Hit";
                case "bomb": return "Area Damage";
                case "frost": return "Slow / Control";
                case "tesla": return "Chain Damage";
                case "ballista": return "Piercing";
                case "inferno": return "Ramp Damage";
                default: return stats.DisplayName;
            }
        }

        internal static string Placement(PlacementFailure failure)
        {
            switch (failure)
            {
                case PlacementFailure.None: return "Valid position. Release to build.";
                case PlacementFailure.OutsideBattlefield: return "Outside buildable area";
                case PlacementFailure.Road: return "Road is blocked";
                case PlacementFailure.Spawn: return "Too close to spawn";
                case PlacementFailure.Castle: return "Too close to castle";
                case PlacementFailure.Obstacle: return "Obstacle blocks this position";
                case PlacementFailure.Tower: return "Too close to another tower";
                default: return "Invalid position";
            }
        }

        internal static string SpecializationDescription(string name)
        {
            switch (name)
            {
                case "Rapid Archer": return "Faster attacks";
                case "Marksman": return "Powerful critical hits";
                case "Siege Cannon": return "Stronger cannon shots";
                case "Armor Breaker": return "Reduces enemy armor";
                case "Mega Bomb": return "Larger explosions";
                case "Cluster Bomb": return "Multiple explosions";
                case "Blizzard": return "Wider slowing area";
                case "Deep Freeze": return "Freezes enemies";
                case "Chain Storm": return "More chain targets";
                case "Thunder Strike": return "Stronger lightning strikes";
                case "Heavy Ballista": return "Pierces more enemies";
                case "Multi-Bolt": return "Fires multiple bolts";
                case "Focused Inferno": return "Stronger focused beam";
                case "Multi Inferno": return "Attacks multiple enemies";
                default: return "";
            }
        }
    }
}
