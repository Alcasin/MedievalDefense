using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Presentation only: a missing sprite leaves the original tower prefab intact.
    public static class TowerVisualCatalog
    {
        private const string Root = "TowerVisuals/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        public static readonly string[] Families = { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };

        public static Sprite Resolve(string towerId, int level, string path)
        {
            if (Array.IndexOf(Families, towerId) < 0 || level < 1 || level > 5) return null;
            if (level < 4 && !string.IsNullOrEmpty(path)) return null;
            if (level >= 4 && path != "A" && path != "B") return null;
            if (level < 4 && towerId == "archer") return M11PrototypeArt.Sprite("ArcherTower");
            return Load(towerId + (level >= 4 ? "_" + path : ""));
        }

        public static Sprite Reinforcement => Load("Reinforcement");
        public static Sprite Pennants => Load("Pennants");
        public static Sprite Crown => Load("Crown");

        private static Sprite Load(string name)
        {
            if (!Cache.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>(Root + name);
                Cache.Add(name, sprite);
            }
            return sprite;
        }

        public static void Apply(GameObject view, string towerId, int level, string path, bool preview = false)
        {
            if (view == null) return;
            var sprite = Resolve(towerId, level, path);
            if (sprite == null) return;
            var renderer = view.GetComponent<SpriteRenderer>();
            if (renderer == null) return;
            renderer.sprite = sprite;
            renderer.color = Color.white;
            M11PrototypeArt.FitWidth(view.transform, sprite, 0.7f);
            var indicator = view.transform.Find("Attack Indicator");
            if (indicator != null) indicator.gameObject.SetActive(false);
            // Bomb's legacy placeholder uses a differently named dark square over the launcher.
            if (towerId == "bomb")
            {
                var emblem = view.transform.Find("Attack Emblem");
                if (emblem != null) emblem.gameObject.SetActive(false);
            }
            if (preview) return;
            SetDetail(view.transform, "Visual Reinforcement", level >= 2 ? Reinforcement : null, 0f, -0.25f, 0.21f);
            SetDetail(view.transform, "Visual Pennants", level >= 3 ? Pennants : null, 0.18f, -0.05f, 0.22f);
            SetDetail(view.transform, "Visual Crown", level >= 5 ? Crown : null, 0f, 0.26f, 0.26f);
        }

        private static void SetDetail(Transform parent, string name, Sprite sprite, float x, float y, float width)
        {
            var detail = parent.Find(name);
            if (sprite == null)
            {
                if (detail != null) detail.gameObject.SetActive(false);
                return;
            }
            if (detail == null)
            {
                var child = new GameObject(name, typeof(SpriteRenderer));
                child.transform.SetParent(parent, false);
                detail = child.transform;
            }
            detail.gameObject.SetActive(true);
            var renderer = detail.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 10;
            float parentScale = parent.localScale.x;
            detail.localPosition = new Vector3(x / parentScale, y / parentScale, -0.01f);
            float scale = width / (sprite.bounds.size.x * parentScale);
            detail.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
