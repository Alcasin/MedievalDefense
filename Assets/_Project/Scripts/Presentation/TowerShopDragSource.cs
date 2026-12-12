using MedievalDefense.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MedievalDefense.Presentation
{
    public sealed class TowerShopDragSource : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private MonoBehaviour controller;
        [SerializeField] private TowerDefinition definition;
        public TowerDefinition Definition => definition;
        private int activePointer = int.MinValue;
        private IPlacementInputController Input => (IPlacementInputController)controller;

        public void OnPointerClick(PointerEventData data)
        {
            if (activePointer != int.MinValue || !Input.TryBeginPointer(data.pointerId)) return;
            Input.ChooseTower(definition);
            Input.EndPointer(data.pointerId);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (activePointer != int.MinValue || !Input.TryBeginPointer(data.pointerId)) return;
            activePointer = data.pointerId;
            Input.ChooseTower(definition);
            if (!Input.TryBeginPointer(data.pointerId)) activePointer = int.MinValue;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != activePointer || !Input.IsPointerActive(data.pointerId)) return;
            if (BattlefieldInputSurface.IsBattlefield(data)) Input.ProposeAtScreen(data.position);
            else Input.ClearGesturePreview();
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (data.pointerId == activePointer)
            {
                Input.ReleasePointer(data.pointerId, data.position, BattlefieldInputSurface.IsBattlefield(data));
                activePointer = int.MinValue;
            }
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
