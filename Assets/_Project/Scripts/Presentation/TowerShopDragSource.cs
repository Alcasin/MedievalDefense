using MedievalDefense.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MedievalDefense.Presentation
{
    public sealed class TowerShopDragSource : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private M2DebugController controller;
        [SerializeField] private TowerDefinition definition;
        private int activePointer = int.MinValue;

        public void OnPointerClick(PointerEventData data)
        {
            if (activePointer != int.MinValue || !controller.TryBeginPointer(data.pointerId)) return;
            controller.ChooseTower(definition);
            controller.EndPointer(data.pointerId);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (activePointer != int.MinValue || !controller.TryBeginPointer(data.pointerId)) return;
            activePointer = data.pointerId;
            controller.ChooseTower(definition);
            controller.ProposeAtScreen(data.position);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == activePointer && controller.IsPointerActive(data.pointerId)) controller.ProposeAtScreen(data.position);
        }

        public void OnEndDrag(PointerEventData data)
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
