#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    internal sealed class RewardedAdDebugPanel : MonoBehaviour
    {
        private RewardedAds ads;
        private Font font;
        private Text status;
        private Text report;
        private Text copyLabel;
        private float refreshAt;
        private float copiedUntil;
#if UNITY_ANDROID && !UNITY_EDITOR
        private Button resetEea;
        private Button resetDevice;
#endif

        internal static void Open(Transform safeArea, Font font)
        {
            var root = Region(safeArea, "Ad Diagnostics", Vector2.zero, Vector2.one);
            // The full overlay catches touches even between controls and outside the scroll view.
            root.gameObject.AddComponent<Image>().color = new Color(.07f, .10f, .13f);
            var panel = root.gameObject.AddComponent<RewardedAdDebugPanel>();
            panel.ads = RewardedAds.Ensure();
            panel.font = font;
            panel.Build();
            panel.Refresh();
        }

        private void Build()
        {
            var title = Region(transform, "Title", Vector2.up, Vector2.one);
            title.offsetMin = new Vector2(20, -82);
            title.offsetMax = new Vector2(-20, -14);
            Label(title, 36).text = "REWARDED AD DIAGNOSTICS";

            var banner = Region(transform, "Readiness", Vector2.up, Vector2.one);
            banner.offsetMin = new Vector2(24, -186);
            banner.offsetMax = new Vector2(-24, -88);
            banner.gameObject.AddComponent<Image>().color = new Color(.14f, .19f, .22f);
            status = Label(Region(banner, "Reason", Vector2.zero, Vector2.one), 31);
            status.rectTransform.offsetMin = new Vector2(16, 0);
            status.rectTransform.offsetMax = new Vector2(-16, 0);

            var viewport = Region(transform, "Report View", Vector2.zero, Vector2.one);
#if UNITY_ANDROID && !UNITY_EDITOR
            const int reportBottom = 348;
#else
            const int reportBottom = 240;
#endif
            viewport.offsetMin = new Vector2(36, reportBottom);
            viewport.offsetMax = new Vector2(-68, -206);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 70;
            scroll.viewport = viewport;

            var content = Region(viewport, "Report", Vector2.up, Vector2.one);
            content.pivot = Vector2.up;
            report = Label(content, 30);
            report.alignment = TextAnchor.UpperLeft;
            report.lineSpacing = 1.12f;
            report.verticalOverflow = VerticalWrapMode.Overflow;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;

            var track = Region(transform, "Scroll Track", Vector2.right, Vector2.one);
            track.offsetMin = new Vector2(-50, reportBottom);
            track.offsetMax = new Vector2(-24, -206);
            track.gameObject.AddComponent<Image>().color = new Color(.14f, .19f, .22f);
            var thumb = Region(track, "Thumb", Vector2.zero, Vector2.one);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.targetGraphic = thumb.gameObject.AddComponent<Image>();
            scrollbar.targetGraphic.color = new Color(.76f, .57f, .25f);
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb;
            scroll.verticalScrollbar = scrollbar;

#if UNITY_ANDROID && !UNITY_EDITOR
            resetEea = ActionButton("RESET UMP · EEA TEST", false, 236, () => ads.ResetConsentForQa(true))
                .GetComponentInParent<Button>();
            resetDevice = ActionButton("RESET UMP · DEVICE REGION", true, 236, () => ads.ResetConsentForQa(false))
                .GetComponentInParent<Button>();
#endif
            ActionButton("REFRESH", false, 128, Refresh);
            ActionButton("RETRY LOAD", true, 128, () =>
            {
                ads.RequestRecovery();
                Refresh();
            });
            copyLabel = ActionButton("COPY DIAGNOSTICS", false, 20, Copy);
            ActionButton("CLOSE", true, 20, () =>
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            });
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup >= refreshAt) Refresh();
        }

        private void Refresh()
        {
            bool ready = ads.CanShow;
            status.text = ready ? "Ready to show" : ads.ReadinessBlocker;
            status.color = ready ? new Color(.58f, .95f, .75f) : new Color(1f, .81f, .46f);
            report.text = ads.DebugReport();
#if UNITY_ANDROID && !UNITY_EDITOR
            resetEea.interactable = resetDevice.interactable = ads.CanResetConsentForQa;
#endif
            copyLabel.text = Time.realtimeSinceStartup < copiedUntil ? "COPIED" : "COPY DIAGNOSTICS";
            refreshAt = Time.realtimeSinceStartup + 1f;
        }

        private void Copy()
        {
            Refresh();
            GUIUtility.systemCopyBuffer = report.text;
            copiedUntil = Time.realtimeSinceStartup + 2f;
            copyLabel.text = "COPIED";
        }

        private static RectTransform Region(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Text Label(RectTransform rect, int size)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = FunctionalUiStyle.Text;
            label.alignment = TextAnchor.MiddleCenter;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        private Text ActionButton(string title, bool right, int bottom, UnityEngine.Events.UnityAction action)
        {
            var rect = Region(transform, title, new Vector2(right ? .5f : 0, 0), new Vector2(right ? 1 : .5f, 0));
            rect.offsetMin = new Vector2(right ? 8 : 24, bottom);
            rect.offsetMax = new Vector2(right ? -24 : -8, bottom + 96);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = BattleUiArtCatalog.Button;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var label = Label(Region(rect, "Label", Vector2.zero, Vector2.one), 28);
            label.text = title;
            return label;
        }
    }
}
#endif
