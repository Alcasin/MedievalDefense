using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Pool-owned children only; status and phase are always read from EnemyRuntime.
    public sealed class EnemyVisualCues : MonoBehaviour
    {
        private static Material phaseMaterial;
        private SpriteRenderer freeze;
        private SpriteRenderer slow;
        private SpriteRenderer armor;
        private SpriteRenderer healing;
        private SpriteRenderer haste;
        private LineRenderer phaseRing;

        public void Initialize(EnemyRuntime enemy, Sprite square)
        {
            if (freeze == null)
            {
                freeze = MakeCue("Freeze Cue", EnemyCombatVisualCatalog.Effect("FrostBurst"), .09f);
                slow = MakeCue("Slow Cue", EnemyCombatVisualCatalog.Effect("FrostBurst"), .075f);
                armor = MakeCue("Armor Break Cue", square, .065f);
                healing = MakeCue("Healing Cue", EnemyCombatVisualCatalog.Effect("TeslaSpark"), .075f);
                haste = MakeCue("Haste Cue", square, .06f);
            }
            if (enemy.IsBoss && phaseRing == null)
            {
                var obj = new GameObject("Boss Phase Ring", typeof(LineRenderer));
                obj.transform.SetParent(transform, false);
                obj.transform.localScale = Vector3.one / transform.localScale.x;
                phaseRing = obj.GetComponent<LineRenderer>();
                phaseRing.useWorldSpace = false;
                phaseRing.loop = true;
                phaseRing.positionCount = 48;
                phaseRing.widthMultiplier = .055f;
                if (phaseMaterial == null) phaseMaterial = new Material(Shader.Find("Sprites/Default"));
                phaseRing.sharedMaterial = phaseMaterial;
                phaseRing.sortingOrder = 9;
                float radius = enemy.CollisionRadius * 1.45f;
                for (int i = 0; i < 48; i++)
                {
                    float angle = i * Mathf.PI * 2f / 48;
                    phaseRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0));
                }
            }
            Render(enemy);
        }

        private SpriteRenderer MakeCue(string name, Sprite sprite, float width)
        {
            var obj = new GameObject(name, typeof(SpriteRenderer));
            obj.transform.SetParent(transform, false);
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 13;
            float scale = sprite == null ? 1f : width / (sprite.bounds.size.x * transform.localScale.x);
            obj.transform.localScale = Vector3.one * scale;
            obj.SetActive(false);
            return renderer;
        }

        public void Render(EnemyRuntime enemy, bool healed = false)
        {
            if (freeze == null) return;
            float scale = transform.localScale.x;
            freeze.transform.localPosition = new Vector3(-.12f / scale, .36f / scale, 0);
            slow.transform.localPosition = new Vector3(0, .36f / scale, 0);
            armor.transform.localPosition = new Vector3(.12f / scale, .36f / scale, 0);
            healing.transform.localPosition = new Vector3(-.07f / scale, .47f / scale, 0);
            haste.transform.localPosition = new Vector3(.07f / scale, .47f / scale, 0);
            freeze.gameObject.SetActive(enemy.IsFrozen);
            slow.gameObject.SetActive(enemy.StrongestSlow > 0 && !enemy.IsFrozen);
            armor.gameObject.SetActive(enemy.EffectivePhysicalArmor < enemy.PhysicalArmor);
            healing.gameObject.SetActive(enemy.IsRegenerating || healed);
            haste.gameObject.SetActive(enemy.Haste > 0);
            freeze.color = Color.white;
            slow.color = new Color(.5f, .85f, 1f);
            armor.color = new Color(1f, .55f, .22f);
            healing.color = new Color(.3f, 1f, .45f);
            haste.color = new Color(1f, .92f, .25f);
            haste.transform.localRotation = Quaternion.Euler(0, 0, 45);
            if (phaseRing != null)
            {
                phaseRing.transform.localScale = Vector3.one / scale;
                phaseRing.gameObject.SetActive(enemy.Phase != BossPhase.Normal);
                phaseRing.startColor = phaseRing.endColor = enemy.Phase == BossPhase.Berserk ?
                    new Color(1f, .18f, .1f, .9f) : new Color(1f, .65f, .12f, .85f);
            }
        }

        public void Clear()
        {
            if (freeze != null) freeze.gameObject.SetActive(false);
            if (slow != null) slow.gameObject.SetActive(false);
            if (armor != null) armor.gameObject.SetActive(false);
            if (healing != null) healing.gameObject.SetActive(false);
            if (haste != null) haste.gameObject.SetActive(false);
            if (phaseRing != null) phaseRing.gameObject.SetActive(false);
        }
    }
}
