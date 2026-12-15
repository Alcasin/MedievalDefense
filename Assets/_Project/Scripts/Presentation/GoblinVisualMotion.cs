using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Render-only movement shared by enemy artwork. No gameplay reads this transform.
    public sealed class GoblinVisualMotion : MonoBehaviour
    {
        private float stepLength = .42f;
        private float bobHeight = .012f;
        private float stretchAmount = .012f;
        private EnemyLease lease;
        private SpriteRenderer sprite;
        private float baseScale;
        private float observedDistance;
        private float fromDistance;
        private float toDistance;
        private float renderedDistance;
        private float lastAlpha;
        private float lastFacingChangeDistance;
        private bool initialized;

        public bool IsInitialized => initialized;
        public float RenderedDistance => renderedDistance;

        public void Initialize(EnemyLease current, SpriteRenderer renderer)
        {
            if (!current.IsCurrent || renderer == null) return;
            switch (current.Enemy.EnemyId)
            {
                case "skeleton": stepLength = .35f; bobHeight = .009f; stretchAmount = .008f; break;
                case "armored_orc": stepLength = .55f; bobHeight = .008f; stretchAmount = .006f; break;
                case "stone_golem": stepLength = .72f; bobHeight = .005f; stretchAmount = .003f; break;
                case "troll": stepLength = .62f; bobHeight = .008f; stretchAmount = .006f; break;
                case "dark_shaman": stepLength = .48f; bobHeight = .006f; stretchAmount = .004f; break;
                case "ogre_warlord": stepLength = .68f; bobHeight = .009f; stretchAmount = .006f; break;
                default: stepLength = .42f; bobHeight = .012f; stretchAmount = .012f; break;
            }
            lease = current;
            sprite = renderer;
            baseScale = transform.localScale.x;
            observedDistance = fromDistance = toDistance = renderedDistance = current.Enemy.DistanceTravelled;
            lastAlpha = 0f;
            lastFacingChangeDistance = -1f;
            sprite.flipX = current.Enemy.Direction.x < -.5f;
            transform.localScale = Vector3.one * baseScale;
            transform.position = current.Enemy.Position;
            initialized = true;
        }

        public void Render(EnemyLease current, int executedTicks, float accumulator, LevelState state)
        {
            if (!initialized || !current.Equals(lease) || !current.IsCurrent) return;
            if (executedTicks > 0)
            {
                float next = current.Enemy.DistanceTravelled;
                float moved = Mathf.Max(0f, next - observedDistance);
                fromDistance = Mathf.Max(observedDistance, next - moved / executedTicks);
                toDistance = observedDistance = next;
            }
            if (state == LevelState.Combat)
                lastAlpha = Mathf.Clamp01(accumulator / SimulationClock.FixedStep);
            renderedDistance = Mathf.Lerp(fromDistance, toDistance, lastAlpha);
            var route = current.Enemy.Route;
            Vector2 position = route.EvaluatePosition(renderedDistance);
            bool moving = toDistance - fromDistance > .00001f;
            float phase = renderedDistance * (Mathf.PI * 2f / stepLength);
            float stride = moving ? Mathf.Sin(phase) : 0f;
            float bob = moving ? bobHeight * Mathf.Max(0f, stride) : 0f;
            transform.position = position + Vector2.up * bob;
            float stretch = moving ? stretchAmount * stride : 0f;
            transform.localScale = new Vector3(baseScale * (1f - stretch * .5f),
                baseScale * (1f + stretch), 1f);
            if (moving)
            {
                float horizontal = route.EvaluateDirection(renderedDistance).x;
                bool faceLeft = horizontal < -.5f;
                bool faceRight = horizontal > .5f;
                if ((faceLeft || faceRight) && faceLeft != sprite.flipX &&
                    renderedDistance - lastFacingChangeDistance >= .12f)
                {
                    sprite.flipX = faceLeft;
                    lastFacingChangeDistance = renderedDistance;
                }
            }
        }

        public void Release()
        {
            if (sprite != null) sprite.flipX = false;
            if (baseScale > 0f) transform.localScale = Vector3.one * baseScale;
            transform.position = Vector3.zero;
            lease = default;
            sprite = null;
            baseScale = observedDistance = fromDistance = toDistance = renderedDistance = lastAlpha = 0f;
            lastFacingChangeDistance = 0f;
            initialized = false;
        }
    }
}
