using UnityEngine;
using UnityEngine.EventSystems;

namespace MedievalDefense.Presentation
{
    public sealed class BattlefieldInputSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private M2DebugController controller;
        private int activePointer = int.MinValue;

        public void OnPointerDown(PointerEventData data)
        {
            if (activePointer != int.MinValue || !controller.TryBeginPointer(data.pointerId)) return;
            activePointer = data.pointerId;
            controller.BattlefieldPointer(data.position);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == activePointer && controller.IsPointerActive(data.pointerId)) controller.BattlefieldPointer(data.position);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == activePointer)
            {
                controller.EndPointer(data.pointerId);
                activePointer = int.MinValue;
            }
        }

        private void OnDisable()
        {
            if (controller != null) controller.EndPointer(activePointer);
            activePointer = int.MinValue;
        }
    }
}
