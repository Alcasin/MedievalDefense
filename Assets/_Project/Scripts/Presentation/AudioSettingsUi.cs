using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    // A small scene-local control; the persistent audio manager owns the settings.
    [DefaultExecutionOrder(1200)]
    public sealed class AudioSettingsUi : MonoBehaviour
    {
        private const int PanelWidth = 440;
        private const int PanelHeight = 190;
        // Set after verifying the final public HTTPS page without signing in.
        private static readonly string PrivacyPolicyUrl = "";
        private RewardedAds ads;
        private Button privacy;
        private Button privacyPolicy;
        private RectTransform settings;
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
        private Button debugButton;
#endif

        private void Update()
        {
            if (privacy == null) return;
            bool required = ads.PrivacyRequired;
            if (privacy.gameObject.activeSelf != required)
            {
                privacy.gameObject.SetActive(required);
                SizeSettings(required);
            }
            privacy.interactable = ads.CanShowPrivacyOptions;
        }

        private void SizeSettings(bool includePrivacy)
        {
            int height = includePrivacy ? 274 : PanelHeight;
            if (privacyPolicy != null)
            {
                ((RectTransform)privacyPolicy.transform).anchoredPosition = new Vector2(0, 2 - height);
                height += 84;
            }
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
            ((RectTransform)debugButton.transform).anchoredPosition = new Vector2(0, 2 - height);
            height += 84;
#endif
            settings.sizeDelta = new Vector2(PanelWidth, height);
        }

        private void Start()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            var audioSystem = GameAudio.Ensure();
            if (canvas == null) return;
            var safe = canvas.transform.Find("Safe Area");
            var parent = safe != null ? safe : canvas.transform;
            var sample = canvas.GetComponentInChildren<Text>(true);
            if (sample == null) return;
            Font font = sample.font;
            bool battle = GetComponent<CampaignBattleController>() != null;
            var button = new GameObject("Audio Settings", typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(parent, false);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.sizeDelta = battle ? new Vector2(188, 72) : new Vector2(112, 55);
            rect.anchoredPosition = battle ? new Vector2(-12, -10) : new Vector2(-14, -12);
            var image = button.GetComponent<Image>();
            image.color = new Color(.22f, .24f, .23f, .96f);
            var art = BattleUiArtCatalog.Button;
            if (art != null) { image.sprite = art; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 4; }
            Label(button.transform, "AUDIO", font, battle ? 26 : 20, Vector2.zero, Vector2.one);
            var panel = new GameObject("Audio Settings Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(1, 1);
            panelRect.pivot = new Vector2(1, 1);
            settings = panelRect;
            panelRect.anchoredPosition = new Vector2(-14, battle ? -478 : -72);
            var background = panel.GetComponent<Image>();
            background.color = new Color(.2f, .22f, .23f, .98f);
            if (BattleUiArtCatalog.Panel != null) { background.sprite = BattleUiArtCatalog.Panel; background.type = Image.Type.Sliced; }
            CreateSlider(panel.transform, "MUSIC", font, -20, audioSystem.MusicVolume, value => audioSystem.MusicVolume = value);
            CreateSlider(panel.transform, "SFX", font, -104, audioSystem.SfxVolume, value => audioSystem.SfxVolume = value);
            if (GetComponent<CampaignSelectionController>() != null)
            {
                ads = RewardedAds.Ensure();
                privacy = AddOption("Privacy Options", font);
                privacy.onClick.AddListener(ads.ShowPrivacyOptions);
                privacy.gameObject.SetActive(false);
            }
            if (System.Uri.TryCreate(PrivacyPolicyUrl, System.UriKind.Absolute, out var policyUri) &&
                policyUri.Scheme == System.Uri.UriSchemeHttps && !string.IsNullOrEmpty(policyUri.Host))
            {
                privacyPolicy = AddOption("Privacy Policy", font);
                privacyPolicy.onClick.AddListener(() => UnityEngine.Application.OpenURL(policyUri.AbsoluteUri));
            }
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
            debugButton = AddOption("AD DEBUG", font);
            debugButton.onClick.AddListener(() =>
            {
                panel.SetActive(false);
                RewardedAdDebugPanel.Open(parent, font);
            });
#endif
            SizeSettings(false);
            panel.SetActive(false);
            button.GetComponent<Button>().onClick.AddListener(() => { panel.SetActive(!panel.activeSelf); audioSystem.Play(AudioCue.Ui); });
            foreach (var control in parent.GetComponentsInChildren<Button>(true))
            {
                if (control == button.GetComponent<Button>() || control.name == "SELL" ||
                    control.name.StartsWith("Upgrade") || control.name.StartsWith("Level ") ||
                    control.name == "Replay Tutorial" || control.name == "Return to Campaign" ||
                    control.name == "Rewarded Bonus" || control.name == "NEXT LEVEL" || control.name == "RETURN" || control.name == "START WAVE") continue;
                control.onClick.AddListener(() => audioSystem.Play(AudioCue.Ui));
            }
        }

        private Button AddOption(string title, Font font)
        {
            var root = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)root.transform;
            rect.SetParent(settings, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -188);
            rect.sizeDelta = new Vector2(380, 66);
            var image = root.GetComponent<Image>();
            image.sprite = BattleUiArtCatalog.Button;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4;
            Label(root.transform, title.ToUpperInvariant(), font, 20, Vector2.zero, Vector2.one);
            return root.GetComponent<Button>();
        }

        private static void Label(Transform parent, string value, Font font, int size, Vector2 min, Vector2 max)
        {
            var root = new GameObject(value, typeof(RectTransform), typeof(Text));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = root.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.text = value;
            text.color = new Color(.96f, .88f, .68f); text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }
        private static void CreateSlider(Transform parent, string name, Font font, float y,
            float initial, UnityEngine.Events.UnityAction<float> changed)
        {
            var row = new GameObject(name + " Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(392, 72);
            row.GetComponent<Image>().color = Color.clear;
            rect.anchoredPosition = new Vector2(0, y);
            Label(row.transform, name, font, 23, new Vector2(0, 0), new Vector2(.33f, 1));
            var track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(row.transform, false);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(.38f, .35f); trackRect.anchorMax = new Vector2(1, .65f);
            trackRect.offsetMin = trackRect.offsetMax = Vector2.zero;
            track.GetComponent<Image>().color = new Color(.08f, .09f, .10f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(track.transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().raycastTarget = false;
            fill.GetComponent<Image>().color = new Color(.76f, .57f, .25f);
            var slider = row.GetComponent<Slider>();
            slider.fillRect = fillRect; slider.targetGraphic = track.GetComponent<Image>();
            slider.minValue = 0; slider.maxValue = 1;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(changed);
        }
    }
}
