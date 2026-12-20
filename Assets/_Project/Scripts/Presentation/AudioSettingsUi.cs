using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    // A small scene-local control; the persistent audio manager owns the settings.
    [DefaultExecutionOrder(1200)]
    public sealed class AudioSettingsUi : MonoBehaviour
    {
        private RewardedAds ads;
        private Button privacy;
        private RectTransform settings;

        private void Update()
        {
            if (privacy == null) return;
            bool required = ads.PrivacyRequired;
            if (privacy.gameObject.activeSelf != required)
            {
                privacy.gameObject.SetActive(required);
                settings.sizeDelta = new Vector2(340, required ? 224 : 170);
            }
            privacy.interactable = ads.CanShowPrivacyOptions;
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
            var button = new GameObject("Audio Settings", typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(parent, false);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.sizeDelta = new Vector2(112, 55);
            rect.anchoredPosition = new Vector2(-14, -12);
            var image = button.GetComponent<Image>();
            image.color = new Color(.22f, .24f, .23f, .96f);
            var art = BattleUiArtCatalog.Button;
            if (art != null) { image.sprite = art; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 4; }
            Label(button.transform, "AUDIO", font, 20, Vector2.zero, Vector2.one);
            var panel = new GameObject("Audio Settings Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(1, 1);
            panelRect.pivot = new Vector2(1, 1);
            panelRect.sizeDelta = new Vector2(340, 170);
            panelRect.anchoredPosition = new Vector2(-14, -72);
            var background = panel.GetComponent<Image>();
            background.color = new Color(.2f, .22f, .23f, .98f);
            if (BattleUiArtCatalog.Panel != null) { background.sprite = BattleUiArtCatalog.Panel; background.type = Image.Type.Sliced; }
            CreateSlider(panel.transform, "MUSIC", font, -50, audioSystem.MusicVolume, value => audioSystem.MusicVolume = value);
            CreateSlider(panel.transform, "SFX", font, -110, audioSystem.SfxVolume, value => audioSystem.SfxVolume = value);
            if (GetComponent<CampaignSelectionController>() != null)
            {
                ads = RewardedAds.Ensure();
                settings = panelRect;
                var privacyRoot = new GameObject("Privacy Options", typeof(RectTransform), typeof(Image), typeof(Button));
                privacyRoot.transform.SetParent(panel.transform, false);
                var privacyRect = (RectTransform)privacyRoot.transform;
                privacyRect.anchorMin = privacyRect.anchorMax = new Vector2(.5f, 1);
                privacyRect.pivot = new Vector2(.5f, 1);
                privacyRect.anchoredPosition = new Vector2(0, -158);
                privacyRect.sizeDelta = new Vector2(276, 50);
                var privacyImage = privacyRoot.GetComponent<Image>();
                privacyImage.sprite = BattleUiArtCatalog.Button;
                privacyImage.type = Image.Type.Sliced;
                privacyImage.pixelsPerUnitMultiplier = 4;
                privacy = privacyRoot.GetComponent<Button>();
                privacy.onClick.AddListener(ads.ShowPrivacyOptions);
                Label(privacyRoot.transform, "PRIVACY OPTIONS", font, 20, Vector2.zero, Vector2.one);
                privacyRoot.SetActive(false);
            }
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
            var row = new GameObject(name + " Slider", typeof(RectTransform), typeof(Slider));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(280, 42);
            rect.anchoredPosition = new Vector2(0, y);
            Label(row.transform, name, font, 17, new Vector2(0, 0), new Vector2(.33f, 1));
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
            fill.GetComponent<Image>().color = new Color(.76f, .57f, .25f);
            var slider = row.GetComponent<Slider>();
            slider.fillRect = fillRect; slider.targetGraphic = track.GetComponent<Image>();
            slider.minValue = 0; slider.maxValue = 1;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(changed);
        }
    }
}
