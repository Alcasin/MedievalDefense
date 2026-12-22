using MedievalDefense.Application;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    // Presentation only. Existing buttons, data, and input handlers remain authoritative.
    [DefaultExecutionOrder(1000)]
    public sealed class BattleUiArtwork : MonoBehaviour
    {
        private M3GameController gameplay;
        private CampaignBattleController campaign;
        private Transform controls;
        private Text resultTitle, resultSummary, resultBattle, resultEconomy, resultStars;
        private CanvasGroup resultGroup;
        private float resultAge, resultDuration, emphasis;

        private void Start()
        {
            gameplay = FindFirstObjectByType<M3GameController>();
            campaign = FindFirstObjectByType<CampaignBattleController>();
            var canvas = FindFirstObjectByType<Canvas>();
            if (gameplay == null || gameplay.Session == null || canvas == null) return;
            var safe = canvas.transform.Find("Safe Area");
            if (safe == null) return;
            controls = safe.Find("M4 Gameplay Controls");
            foreach (var path in new[] { "M3 Gameplay HUD", "M4 Gameplay Controls",
                         "M4 Gameplay Controls/M6 Tower Shop", "M4 Gameplay Controls/M6 Tower Management",
                         "Result Panel", "Tutorial Guidance" })
                StylePanel(safe.Find(path));
            foreach (var button in safe.GetComponentsInChildren<Button>(true)) StyleButton(button);
            foreach (var source in safe.GetComponentsInChildren<TowerShopDragSource>(true)) StyleShop(source);
            StyleBoss(safe);
            StyleText(safe);
            AlignHeadings(safe);
            CreateResultLayout(safe.Find("Result Panel"));
            gameplay.Session.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (gameplay != null && gameplay.Session != null)
                gameplay.Session.StateChanged -= OnStateChanged;
        }

        private static void StylePanel(Transform target)
        {
            if (target == null || BattleUiArtCatalog.Panel == null) return;
            var image = target.GetComponent<Image>();
            if (image == null) return;
            image.sprite = BattleUiArtCatalog.Panel;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        private static void StyleButton(Button button)
        {
            if (button == null || BattleUiArtCatalog.Button == null) return;
            var image = button.GetComponent<Image>();
            if (image == null) return;
            image.sprite = BattleUiArtCatalog.Button;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4;
            if (button.transition == Selectable.Transition.ColorTint)
            {
                var colors = button.colors;
                colors.pressedColor = new Color(.86f, .81f, .7f);
                colors.fadeDuration = .065f;
                button.colors = colors;
            }
            AddFrameHighlight(button.transform);
        }

        private static void StyleShop(TowerShopDragSource source)
        {
            if (source == null) return;
            var image = source.GetComponent<Image>();
            if (image == null) return;
            if (BattleUiArtCatalog.Button != null)
            {
                image.sprite = BattleUiArtCatalog.Button;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 4;
                AddFrameHighlight(source.transform);
            }
            var sprite = source.Definition == null ? null : BattleUiArtCatalog.Tower(source.Definition.TowerId);
            if (sprite == null || source.transform.Find("Tower Icon") != null) return;
            var icon = new GameObject("Tower Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(source.transform, false);
            var iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0, .5f);
            iconRect.pivot = new Vector2(0, .5f);
            iconRect.sizeDelta = new Vector2(62, 76);
            iconRect.anchoredPosition = new Vector2(8, 0);
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = sprite; iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var label = source.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.fontSize = 17;
                var labelRect = label.rectTransform;
                labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(67, 1);
                labelRect.offsetMax = new Vector2(-3, -1);
            }
        }

        private static void AddFrameHighlight(Transform target)
        {
            if (target.Find("Art Surface") != null) return;
            var art = new GameObject("Art Surface", typeof(RectTransform), typeof(Image));
            art.transform.SetParent(target, false);
            var rect = art.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var surface = art.GetComponent<Image>();
            surface.sprite = BattleUiArtCatalog.Button;
            surface.type = Image.Type.Sliced;
            surface.pixelsPerUnitMultiplier = 4;
            surface.color = new Color(1, 1, 1, .58f);
            surface.raycastTarget = false;
            art.transform.SetAsFirstSibling();
        }

        private static void StyleBoss(Transform safe)
        {
            foreach (var image in safe.GetComponentsInChildren<Image>(true))
            {
                if (image.name != "Boss Health Bar") continue;
                if (BattleUiArtCatalog.Button != null)
                {
                    image.sprite = BattleUiArtCatalog.Button;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
                var fill = image.transform.Find("Fill") as RectTransform;
                if (fill != null)
                {
                    fill.offsetMin = new Vector2(6, 5);
                    fill.offsetMax = new Vector2(-6, -5);
                }
                var label = image.transform.Find("Label");
                if (label != null) AddShadow(label.GetComponent<Text>());
                break;
            }
        }

        private static void StyleText(Transform safe)
        {
            foreach (var text in safe.GetComponentsInChildren<Text>(true))
            {
                if (text.name == "Wave Preview" || text.name == "Status" ||
                    text.name == "Tower Details" || text.name == "Management Details")
                    AddShadow(text);
            }
            var title = safe.Find("M3 Gameplay HUD");
            if (title != null && title.childCount > 0)
            {
                var label = title.GetChild(0).GetComponent<Text>();
                if (label != null)
                {
                    label.color = new Color(.97f, .81f, .50f);
                    label.fontStyle = FontStyle.Bold;
                    AddShadow(label);
                }
            }
        }

        private static void AlignHeadings(Transform safe)
        {
            var hud = safe.Find("M3 Gameplay HUD");
            if (hud != null && hud.childCount > 0)
            {
                var title = hud.GetChild(0) as RectTransform;
                if (title != null)
                {
                    title.anchoredPosition += new Vector2(0, -12);
                    title.anchorMin = new Vector2(.23f, 1);
                    title.anchorMax = new Vector2(.79f, 1);
                }
                var campaignButton = hud.Find("Return to Campaign") as RectTransform;
                if (campaignButton != null)
                {
                    campaignButton.anchorMin = campaignButton.anchorMax = new Vector2(0, 1);
                    campaignButton.pivot = new Vector2(0, 1);
                    campaignButton.anchoredPosition = new Vector2(12, -10);
                    campaignButton.sizeDelta = new Vector2(220, 72);
                    campaignButton.GetComponentInChildren<Text>().fontSize = 26;
                    var status = (RectTransform)hud.Find("Status");
                    status.anchoredPosition = new Vector2(0, -83);
                    status.sizeDelta = new Vector2(status.sizeDelta.x, 62);
                    var details = (RectTransform)hud.Find("Tower Details");
                    details.anchoredPosition = new Vector2(0, -148);
                    details.sizeDelta = new Vector2(details.sizeDelta.x, 52);
                }
            }
            var header = safe.Find("M4 Gameplay Controls/M6 Tower Management/Management Details") as RectTransform;
            if (header != null) header.anchoredPosition = new Vector2(header.anchoredPosition.x, -20);
        }

        private static void AddShadow(Text text)
        {
            if (text == null || text.GetComponent<Shadow>() != null) return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.03f, .02f, .02f, .85f);
            shadow.effectDistance = new Vector2(1, -2);
        }

        private void CreateResultLayout(Transform panel)
        {
            if (panel == null) return;
            var old = panel.Find("Result")?.GetComponent<Text>();
            if (old == null) return;
            old.enabled = false; // Gameplay still maintains its original result data.
            resultTitle = ResultLabel(panel, "Outcome Heading", old.font, 52, -25, 76);
            resultSummary = ResultLabel(panel, "Outcome Summary", old.font, 29, -105, 66);
            resultBattle = ResultLabel(panel, "Battle Statistics", old.font, 22, -183, 190);
            resultEconomy = ResultLabel(panel, "Economy Statistics", old.font, 22, -183, 190);
            resultBattle.alignment = resultEconomy.alignment = TextAnchor.UpperLeft;
            var battleRect = resultBattle.rectTransform;
            battleRect.anchorMin = battleRect.anchorMax = new Vector2(.5f, 1);
            battleRect.sizeDelta = new Vector2(395, 190);
            battleRect.anchoredPosition = new Vector2(-207, -183);
            var economyRect = resultEconomy.rectTransform;
            economyRect.anchorMin = economyRect.anchorMax = new Vector2(.5f, 1);
            economyRect.sizeDelta = new Vector2(395, 190);
            economyRect.anchoredPosition = new Vector2(207, -183);
            resultStars = ResultLabel(panel, "Earned Stars", old.font, 41, -375, 48);
            resultStars.color = new Color(.98f, .80f, .43f);
            var campaignResult = panel.Find("Campaign Result")?.GetComponent<Text>();
            if (campaignResult != null)
            {
                campaignResult.fontSize = 29;
                campaignResult.color = new Color(.99f, .86f, .57f);
                AddShadow(campaignResult);
            }
        }

        private static Text ResultLabel(Transform parent, string name, Font font, int size,
            float y, float height)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Text));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(835, height);
            rect.anchoredPosition = new Vector2(0, y);
            var text = root.GetComponent<Text>();
            text.font = font; text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(.96f, .94f, .84f);
            text.raycastTarget = false;
            AddShadow(text);
            return text;
        }

        private void Update()
        {
            if (resultGroup == null || resultAge >= resultDuration) return;
            resultAge += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(resultAge / resultDuration);
            resultGroup.alpha = Mathf.SmoothStep(.86f, 1, t);
            resultTitle.transform.localScale = Vector3.one * (1 + emphasis * Mathf.Sin(t * Mathf.PI));
        }

        private void OnStateChanged(LevelState state)
        {
            if (controls != null) controls.gameObject.SetActive(state != LevelState.Victory && state != LevelState.Defeat);
            if (state != LevelState.Victory && state != LevelState.Defeat)
            {
                if (resultGroup != null)
                {
                    resultAge = resultDuration;
                    resultGroup.alpha = 1;
                    resultTitle.transform.localScale = Vector3.one;
                }
                return;
            }
            var session = gameplay.Session;
            if (resultTitle == null || session == null) return;
            bool victory = state == LevelState.Victory;
            resultTitle.text = victory ? "VICTORY" : "DEFEAT";
            resultTitle.color = victory ? new Color(.98f, .80f, .43f) : new Color(.96f, .49f, .42f);
            resultSummary.text = $"WAVES  {session.CompletedWaves}/{session.TotalWaves}     CASTLE  {session.Enemies.Castle.Current}/{session.Enemies.Castle.Maximum}";
            resultBattle.text = $"BATTLE\nDefeated  {session.Enemies.KilledCount}\nReached castle  {session.Enemies.ReachedCount}\nDamage  {session.ActualDamageDealt:0}";
            resultEconomy.text = $"RESOURCES\nGold earned  {session.Wallet.TotalEarned}\nGold spent  {session.Wallet.TotalSpent}\nGold left  {session.Wallet.Current}\nTowers built  {session.TowersPurchased}\nTowers sold  {session.TowersSold}\nUpgrades  {session.UpgradesPurchased}";
            int earned = victory && campaign != null ? campaign.AttemptStars : 0;
            resultStars.text = victory ? new string('★', earned) + new string('☆', 3 - earned) : "";
            var panel = resultTitle.transform.parent;
            if (resultGroup == null) resultGroup = panel.gameObject.AddComponent<CanvasGroup>();
            bool finale = victory && campaign != null && campaign.LevelId == "ashlands_04" && CampaignRuntime.Progression.IsComplete;
            resultAge = 0;
            resultDuration = finale ? .42f : .28f;
            emphasis = finale ? .085f : victory ? .045f : -.015f;
            resultGroup.alpha = .86f;
            var retry = panel.Find("RETRY") as RectTransform;
            var next = panel.Find("NEXT LEVEL") as RectTransform;
            var back = panel.Find("RETURN") as RectTransform;
            if (retry != null && next != null && back != null)
            {
                bool three = next.gameObject.activeSelf;
                retry.anchoredPosition = new Vector2(three ? -290 : -145, retry.anchoredPosition.y);
                next.anchoredPosition = new Vector2(0, next.anchoredPosition.y);
                back.anchoredPosition = new Vector2(three ? 290 : 145, back.anchoredPosition.y);
            }
        }
    }
}
