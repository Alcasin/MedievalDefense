using MedievalDefense.Application;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Shared by the M2 development controller and the M3 level controller.
    public interface IPlacementInputController
    {
        bool TryBeginPointer(int pointerId);
        bool IsPointerActive(int pointerId);
        void EndPointer(int pointerId);
        void ReleasePointer(int pointerId, Vector2 screenPosition, bool overBattlefield);
        void ClearGesturePreview();
        void BattlefieldPointer(Vector2 screenPosition);
        void ChooseTower(TowerDefinition definition);
        void ProposeAtScreen(Vector2 screenPosition);
    }
}
