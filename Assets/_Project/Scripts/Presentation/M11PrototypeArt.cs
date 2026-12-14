using MedievalDefense.Application;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Visual-only references. Missing prototype art leaves the existing placeholders usable.
    public static class M11PrototypeArt
    {
        private const string Root = "M11Prototype/";
        public static bool Applies(MapDefinition map) => map != null && map.MapId == "greenlands_01_map";
        public static Sprite Sprite(string name) => Resources.Load<Sprite>(Root + name);

        public static void FitWidth(Transform view, Sprite sprite, float worldWidth)
        {
            if (view == null || sprite == null || sprite.bounds.size.x <= 0) return;
            float scale = worldWidth / sprite.bounds.size.x;
            view.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
