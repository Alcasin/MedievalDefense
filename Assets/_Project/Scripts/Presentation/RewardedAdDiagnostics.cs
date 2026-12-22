using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    internal sealed class RewardedAdDiagnostics : MonoBehaviour, IPointerDownHandler
    {
        internal static void Trace(string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && !MEDIEVAL_DEFENSE_LIVE_ADS
            Debug.Log("[RewardedQA] " + message);
#endif
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var button = GetComponent<Button>();
            var ads = RewardedAds.Ensure();
            Trace($"Bonus touch. interactable={button.IsInteractable()}, state={ads.State}, ready={ads.CanShow}");
        }
    }
}
