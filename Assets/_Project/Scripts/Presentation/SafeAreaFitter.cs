using UnityEngine;

namespace MedievalDefense.Presentation
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform target;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void OnEnable()
        {
            target = (RectTransform)transform;
            Refresh();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                Refresh();
        }

        public void Refresh()
        {
            if (target == null)
                target = (RectTransform)transform;

            var width = Mathf.Max(1, Screen.width);
            var height = Mathf.Max(1, Screen.height);
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            target.anchorMin = new Vector2(lastSafeArea.xMin / width, lastSafeArea.yMin / height);
            target.anchorMax = new Vector2(lastSafeArea.xMax / width, lastSafeArea.yMax / height);
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
        }
    }
}
