using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace MedievalDefense.Presentation
{
    public sealed class BattlefieldInputSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MonoBehaviour controller;
        private int activePointer = int.MinValue;
        private IPlacementInputController Input => (IPlacementInputController)controller;

        public void OnPointerDown(PointerEventData data)
        {
            if (activePointer != int.MinValue || !Input.TryBeginPointer(data.pointerId)) return;
            activePointer = data.pointerId;
            Input.BattlefieldPointer(data.position);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == activePointer && Input.IsPointerActive(data.pointerId)) Input.BattlefieldPointer(data.position);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == activePointer)
            {
                Input.ReleasePointer(data.pointerId, data.position, IsBattlefield(data));
                activePointer = int.MinValue;
            }
        }

        public static bool IsBattlefield(PointerEventData data)
        {
            if (data == null || EventSystem.current == null) return false;
            if (data.pointerCurrentRaycast.gameObject != null)
                return data.pointerCurrentRaycast.gameObject.GetComponentInParent<BattlefieldInputSurface>() != null;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<BattlefieldInputSurface>() != null;
        }

        private void OnDisable()
        {
            if (controller != null) Input.EndPointer(activePointer);
            activePointer = int.MinValue;
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) CancelActivePointer();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelActivePointer();
        }

        private void CancelActivePointer()
        {
            if (controller != null) Input.EndPointer(activePointer);
            activePointer = int.MinValue;
        }
    }
}
