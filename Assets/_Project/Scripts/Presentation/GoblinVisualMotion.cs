using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Render-only movement for the Greenlands prototype Goblin. No gameplay reads this transform.
    public sealed class GoblinVisualMotion : MonoBehaviour
    {
        private const float StepLength = .42f;
        private const float BobHeight = .012f;
        private const float Stretch = .012f;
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
            float phase = renderedDistance * (Mathf.PI * 2f / StepLength);
            float stride = moving ? Mathf.Sin(phase) : 0f;
            float bob = moving ? BobHeight * Mathf.Max(0f, stride) : 0f;
            transform.position = position + Vector2.up * bob;
            float stretch = moving ? Stretch * stride : 0f;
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
