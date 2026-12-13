using System;
using System.Collections;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class ContextualTowerUiPlayModeTests
    {
        private static bool usedHeadlessRaycastFallback;
        private static M3GameController Controller => UnityEngine.Object.FindFirstObjectByType<M3GameController>();
        private static RectTransform Safe => UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area") as RectTransform;
        private static RectTransform Controls => Safe.Find("M4 Gameplay Controls") as RectTransform;
        private static RectTransform Shop => Controls.Find("M6 Tower Shop") as RectTransform;
        private static RectTransform Management => Controls.Find("M6 Tower Management") as RectTransform;
        private static readonly string[] Ids = { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };
        private static readonly string[] Roles = { "Fast Attack", "Heavy Hit", "Area Damage", "Slow / Control",
            "Chain Damage", "Piercing", "Ramp Damage" };

        private static IEnumerator Load()
        {
            usedHeadlessRaycastFallback = false;
            Screen.SetResolution(1080, 1920, false);
            SceneManager.LoadScene("M6_TowerUpgrades");
            yield return null;
            Canvas.ForceUpdateCanvases();
        }
        private static Vector2 Center(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
        }
        private static RaycastResult Top(Vector2 position)
        {
            var data = new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            if (hits.Count > 0) return hits[0];
            // Unity batch Test Runner leaves every Graphic.depth at -1, so GraphicRaycaster
            // deliberately skips them. Keep its actual result above; use the same graphic
            // eligibility/raycast checks and Canvas hierarchy order for headless dispatch.
            usedHeadlessRaycastFallback = true;
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            Graphic top = null;
            var graphics = GraphicRegistry.GetGraphicsForCanvas(canvas);
            for (int i = 0; i < graphics.Count; i++)
            {
                var graphic = graphics[i];
                if (graphic == null || !graphic.isActiveAndEnabled || !graphic.raycastTarget ||
                    !RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, position) ||
                    !graphic.Raycast(position, null)) continue;
                if (top == null || HierarchyOrder(graphic.transform, top.transform) > 0) top = graphic;
            }
            Assert.IsNotNull(top, $"No UI graphic hit at {position}; screen={Screen.width}x{Screen.height}");
            return new RaycastResult { gameObject = top.gameObject, screenPosition = position };
        }
        private static int HierarchyOrder(Transform left, Transform right)
        {
            var a = new List<int>(); var b = new List<int>();
            for (var node = left; node != null; node = node.parent) a.Add(node.GetSiblingIndex());
            for (var node = right; node != null; node = node.parent) b.Add(node.GetSiblingIndex());
            a.Reverse(); b.Reverse();
            for (int i = 0; i < Math.Min(a.Count, b.Count); i++)
                if (a[i] != b[i]) return a[i].CompareTo(b[i]);
            return a.Count.CompareTo(b.Count);
        }
        private static void Click(Vector2 position, int pointer = 1)
        {
            var hit = Top(position);
            var data = new PointerEventData(EventSystem.current)
            {
                position = position, pointerId = pointer, button = PointerEventData.InputButton.Left,
                pointerCurrentRaycast = hit
            };
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
        private static TowerShopDragSource Tile(string id)
        {
            foreach (var source in Shop.GetComponentsInChildren<TowerShopDragSource>())
                if (source.name.StartsWith(id.ToUpperInvariant() + " ", StringComparison.Ordinal)) return source;
            Assert.Fail("Missing shop tile " + id);
            return null;
        }
        private static TowerStats Stats(string id)
        {
            var field = typeof(TowerShopDragSource).GetField("definition",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return ((TowerDefinition)field.GetValue(Tile(id))).ToStats();
        }
        private static Vector2 AvailableField(TowerStats stats, Vector2 preference, out Vector2 world)
        {
            var session = Controller.Session; var camera = Camera.main;
            float best = float.PositiveInfinity; world = default; Vector2 screen = default;
            for (float y = -3.1f; y <= 3.3f; y += .2f)
                for (float x = -2.3f; x <= 2.3f; x += .2f)
                {
                    var point = new Vector2(x, y);
                    float distance = (point - preference).sqrMagnitude;
                    if (distance >= best || session.Combat.CheckPlacement(stats, point) != PlacementFailure.None) continue;
                    var projected = (Vector2)camera.WorldToScreenPoint(point);
                    if (Top(projected).gameObject.GetComponentInParent<BattlefieldInputSurface>() == null) continue;
                    best = distance; world = point; screen = projected;
                }
            Assert.Less(best, float.PositiveInfinity, "No visible legal battlefield point for " + stats.Id);
            return screen;
        }
        private static void PressBattlefield(Vector2 screen, int pointer)
        {
            var hit = Top(screen);
            Assert.IsNotNull(hit.gameObject.GetComponentInParent<BattlefieldInputSurface>());
            var data = new PointerEventData(EventSystem.current)
            {
                position = screen, pointerId = pointer, button = PointerEventData.InputButton.Left,
                pointerCurrentRaycast = hit
            };
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerUpHandler);
        }
        private static void DragFromTile(string id, Vector2 field, int pointer)
        {
            var tile = Tile(id);
            var shopHit = Top(Center(tile.GetComponent<RectTransform>()));
            Assert.AreSame(tile, shopHit.gameObject.GetComponentInParent<TowerShopDragSource>());
            var data = new PointerEventData(EventSystem.current)
            {
                position = Center(tile.GetComponent<RectTransform>()), pointerId = pointer,
                button = PointerEventData.InputButton.Left, pointerCurrentRaycast = shopHit
            };
            ExecuteEvents.ExecuteHierarchy(shopHit.gameObject, data, ExecuteEvents.beginDragHandler);
            var battlefieldHit = Top(field);
            data.position = field; data.pointerCurrentRaycast = battlefieldHit;
            ExecuteEvents.ExecuteHierarchy(shopHit.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.ExecuteHierarchy(shopHit.gameObject, data, ExecuteEvents.endDragHandler);
        }
        private static TowerRuntime Buy(string id, Vector2 preference, out Vector2 screen)
        {
            screen = AvailableField(Stats(id), preference, out var world);
            Assert.IsTrue(Controller.Session.TryPurchase(id, world, out var tower, out var reason), reason.ToString());
            return tower;
        }
        private static void CheckGlobalControls()
        {
            foreach (var name in new[] { "START WAVE", "AUTO OFF", "SPEED 1x", "PAUSE" })
            {
                var control = Controls.Find(name).GetComponent<Button>();
                Assert.AreSame(control, Top(Center(control.GetComponent<RectTransform>())).gameObject.GetComponentInParent<Button>(), name);
            }
        }

        [UnityTest]
        public IEnumerator FunctionalCardsAndPlacementFeedbackUseCurrentDefinitions()
        {
            yield return Load();
            var status = Safe.Find("M3 Gameplay HUD/Status")?.GetComponent<Text>();
            Assert.IsNotNull(status);
            StringAssert.Contains("CASTLE", status.text);
            StringAssert.Contains("GOLD", status.text);
            StringAssert.Contains("WAVE", status.text);
            for (int i = 0; i < Ids.Length; i++)
            {
                var id = Ids[i];
                var tile = Tile(id);
                var label = tile.GetComponentInChildren<Text>();
                var lines = label.text.Split('\n');
                Assert.AreEqual(3, lines.Length, id);
                Assert.AreEqual(Stats(id).DisplayName.Replace(" Tower", ""), lines[0]);
                StringAssert.Contains(Stats(id).PurchasePrice + "G", label.text);
                Assert.AreEqual(Roles[i], lines[2]);
                Assert.AreEqual(new Color(.18f, .35f, .30f), tile.GetComponent<Image>().color);
                Assert.IsFalse(tile.GetComponent<Outline>().enabled);
                Assert.IsFalse(label.text.EndsWith(" Label", StringComparison.Ordinal));
                Assert.IsFalse(label.text.Contains("READY") || label.text.Contains("SELECTED") || label.text.Contains("NEED GOLD"));
            }
            Click(Center(Tile("archer").GetComponent<RectTransform>()));
            Assert.AreEqual(new Color(.40f, .34f, .13f), Tile("archer").GetComponent<Image>().color);
            Assert.IsTrue(Tile("archer").GetComponent<Outline>().enabled);
            Assert.IsFalse(Tile("archer").GetComponentInChildren<Text>().text.Contains("SELECTED"));
            var gold = Controller.Session.Wallet.Current;
            Controller.ProposeAtWorld(new Vector2(100, 100));
            Assert.IsFalse(Controller.ConfirmPlacement());
            Assert.AreEqual(gold, Controller.Session.Wallet.Current);
            Assert.AreEqual(0, Controller.Session.Combat.ActiveTowerCount);
            var details = Safe.Find("M3 Gameplay HUD/Tower Details")?.GetComponent<Text>();
            Assert.IsNotNull(details);
            StringAssert.Contains("Outside buildable area", details.text);
            Assert.IsTrue(Controller.Session.Wallet.TrySpend(Controller.Session.Wallet.Current, "ui-affordability-check"));
            Controller.SimulateFrame(0);
            var cannon = Tile("cannon");
            Assert.AreEqual(new Color(.25f, .25f, .29f), cannon.GetComponent<Image>().color);
            StringAssert.Contains("<color=#FF7777>" + Stats("cannon").PurchasePrice + "G</color>",
                cannon.GetComponentInChildren<Text>().text);
            Assert.IsFalse(cannon.GetComponent<Outline>().enabled);
        }

        [UnityTest]
        public IEnumerator AllSevenShopTilesAreTopmostRaycastTargetsAndSelectable()
        {
            yield return Load();
            Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
            Assert.IsTrue(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
            Assert.IsFalse(Shop.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(Management.GetComponent<Image>().raycastTarget);
            CheckGlobalControls();
            foreach (var id in Ids)
            {
                var tile = Tile(id);
                var top = Top(Center(tile.GetComponent<RectTransform>()));
                Assert.AreSame(tile, top.gameObject.GetComponentInParent<TowerShopDragSource>(), id);
                Click(Center(tile.GetComponent<RectTransform>()));
                Assert.AreEqual(id, Controller.PendingTower.TowerId);
                Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
                Assert.IsFalse(Management.gameObject.activeInHierarchy);
            }
            Debug.Log("M6.1 EventSystem raycast test: headless Canvas fallback=" + usedHeadlessRaycastFallback);
        }

        [UnityTest]
        public IEnumerator AllSevenTapToPlaceInteractionsUseEventSystemAndLeaveShopVisible()
        {
            yield return Load();
            int pointer = 20;
            foreach (var id in Ids)
            {
                var tile = Tile(id);
                Click(Center(tile.GetComponent<RectTransform>()), pointer++);
                var screen = AvailableField(Stats(id), new Vector2(0, -.5f), out _);
                int beforeGold = Controller.Session.Wallet.Current;
                int beforeTowers = Controller.Session.Combat.ActiveTowerCount;
                PressBattlefield(screen, pointer++);
                Assert.AreEqual(beforeTowers + 1, Controller.Session.Combat.ActiveTowerCount, id);
                Assert.AreEqual(beforeGold - Stats(id).PurchasePrice, Controller.Session.Wallet.Current, id);
                Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
                Assert.IsTrue(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
            }
        }

        [UnityTest]
        public IEnumerator AllSevenShopDragsUseEventSystemAndPurchaseOnce()
        {
            yield return Load();
            int pointer = 40;
            foreach (var id in Ids)
            {
                var screen = AvailableField(Stats(id), new Vector2(0, -.5f), out _);
                int beforeGold = Controller.Session.Wallet.Current;
                int beforeTowers = Controller.Session.Combat.ActiveTowerCount;
                DragFromTile(id, screen, pointer++);
                Assert.AreEqual(beforeTowers + 1, Controller.Session.Combat.ActiveTowerCount, id);
                Assert.AreEqual(beforeGold - Stats(id).PurchasePrice, Controller.Session.Wallet.Current, id);
                Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
            }
        }

        [UnityTest]
        public IEnumerator SelectionCloseUpgradeAndSellUseExclusivePanelsAndPointerRaycasts()
        {
            yield return Load();
            var session = Controller.Session;
            Vector2 field = AvailableField(Stats("archer"), new Vector2(-.5f, .3f), out var world);
            Assert.IsTrue(session.TryPurchase("archer", world, out var tower, out _));
            var camera = Camera.main;
            float zoom = camera.orthographicSize; Vector3 cameraPosition = camera.transform.position;
            Vector3 centerWorld = camera.ScreenToWorldPoint(new Vector3(Screen.width * .5f, Screen.height * .5f,
                -camera.transform.position.z));
            PressBattlefield(field, 90);
            Assert.AreSame(tower, Controller.SelectedTower);
            Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            Assert.IsFalse(Shop.gameObject.activeSelf); Assert.IsTrue(Management.gameObject.activeSelf);
            CheckGlobalControls();
            Assert.IsNotNull(GameObject.Find("Selected Range"));
            var upgradeA = Management.Find("Upgrade A").GetComponent<Button>();
            Assert.AreSame(upgradeA, Top(Center(upgradeA.GetComponent<RectTransform>())).gameObject.GetComponentInParent<Button>());
            Click(Center(upgradeA.GetComponent<RectTransform>()), 91);
            Assert.AreEqual(2, tower.Level); Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            Assert.IsFalse(Shop.gameObject.activeSelf);
            Assert.IsTrue(Management.Find("Management Details").GetComponent<Text>().text.Contains("LV 2"));
            var close = Management.Find("CLOSE").GetComponent<Button>();
            Click(Center(close.GetComponent<RectTransform>()), 92);
            Assert.IsNull(Controller.SelectedTower); Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
            Assert.IsNull(GameObject.Find("Selected Range"));
            Assert.IsTrue(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
            PressBattlefield(field, 93);
            Assert.AreSame(tower, Controller.SelectedTower);
            int refund = session.GetSaleRefund(tower); int gold = session.Wallet.Current;
            var sell = Management.Find("SELL").GetComponent<Button>();
            Click(Center(sell.GetComponent<RectTransform>()), 94);
            Assert.IsNull(Controller.SelectedTower); Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
            Assert.AreEqual(gold + refund, session.Wallet.Current);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(zoom, camera.orthographicSize);
            Assert.AreEqual(cameraPosition, camera.transform.position);
            Assert.AreEqual(centerWorld, camera.ScreenToWorldPoint(new Vector3(Screen.width * .5f, Screen.height * .5f,
                -camera.transform.position.z)));
        }

        [UnityTest]
        public IEnumerator SwitchingSelectedTowersAndEmptyTerrainKeepsOnePanelActive()
        {
            yield return Load();
            var first = Buy("archer", new Vector2(-1.2f, .3f), out var firstScreen);
            var second = Buy("cannon", new Vector2(1.2f, .3f), out var secondScreen);
            for (int i = 0; i < 5; i++)
            {
                PressBattlefield(firstScreen, 100 + i * 2);
                Assert.AreSame(first, Controller.SelectedTower);
                Assert.IsFalse(Shop.gameObject.activeSelf); Assert.IsTrue(Management.gameObject.activeSelf);
                PressBattlefield(secondScreen, 101 + i * 2);
                Assert.AreSame(second, Controller.SelectedTower);
                Assert.IsTrue(Management.Find("Management Details").GetComponent<Text>().text.Contains("Cannon"));
                Assert.IsFalse(Shop.gameObject.activeSelf); Assert.IsTrue(Management.gameObject.activeSelf);
            }
            var empty = AvailableField(Stats("archer"), new Vector2(0, -2f), out _);
            PressBattlefield(empty, 120);
            Assert.IsNull(Controller.SelectedTower);
            Assert.IsNull(GameObject.Find("Selected Range"));
            Assert.IsTrue(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator LevelThreeChoicesAndMaximumLevelUseActualButtonPointerDispatch()
        {
            yield return Load();
            var tower = Buy("archer", Vector2.zero, out var screen);
            PressBattlefield(screen, 130);
            var a = Management.Find("Upgrade A").GetComponent<Button>();
            var b = Management.Find("Upgrade B").GetComponent<Button>();
            Click(Center(a.GetComponent<RectTransform>()), 131);
            Assert.AreEqual(2, tower.Level);
            Click(Center(a.GetComponent<RectTransform>()), 132);
            Assert.AreEqual(2, tower.Level, "Rapid duplicate click bought another level.");
            yield return new WaitForSecondsRealtime(.22f);
            Click(Center(a.GetComponent<RectTransform>()), 133);
            Assert.AreEqual(3, tower.Level);
            Assert.IsTrue(a.gameObject.activeSelf); Assert.IsTrue(b.gameObject.activeSelf);
            Assert.IsTrue(a.GetComponentInChildren<Text>().text.Contains("Rapid Archer"));
            Assert.IsTrue(b.GetComponentInChildren<Text>().text.Contains("Marksman"));
            yield return new WaitForSecondsRealtime(.22f);
            Canvas.ForceUpdateCanvases();
            var choiceHit = Top(Center(b.GetComponent<RectTransform>()));
            Assert.AreSame(b, choiceHit.gameObject.GetComponentInParent<Button>(),
                $"Top graphic was {choiceHit.gameObject.name} at {Center(b.GetComponent<RectTransform>())}; B active={b.gameObject.activeInHierarchy}, rect={b.GetComponent<RectTransform>().rect}");
            Click(Center(b.GetComponent<RectTransform>()), 134);
            Assert.AreEqual("B", tower.Path); Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            yield return new WaitForSecondsRealtime(.22f);
            Click(Center(a.GetComponent<RectTransform>()), 135);
            Assert.AreEqual(5, tower.Level);
            Assert.IsFalse(a.interactable); Assert.IsFalse(b.gameObject.activeSelf);
            Assert.IsFalse(a.gameObject.activeSelf);
            StringAssert.Contains("MAX LEVEL", Management.Find("Management Details").GetComponent<Text>().text);
            StringAssert.Contains("Maximum level", Safe.Find("M3 Gameplay HUD/Tower Details").GetComponent<Text>().text);
            Assert.IsFalse(Shop.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ManagementShowsOnlyDecisionsAndAllFourteenAuthoredSpecializations()
        {
            var descriptionsA = new[] { "Faster attacks", "Stronger cannon shots", "Larger explosions",
                "Wider slowing area", "More chain targets", "Pierces more enemies", "Stronger focused beam" };
            var descriptionsB = new[] { "Powerful critical hits", "Reduces enemy armor", "Multiple explosions",
                "Freezes enemies", "Stronger lightning strikes", "Fires multiple bolts", "Attacks multiple enemies" };
            for (int i = 0; i < Ids.Length; i++)
            {
                yield return Load();
                string id = Ids[i];
                var tower = Buy(id, Vector2.zero, out _);
                Controller.SelectTowerAt(tower.Position);
                var session = Controller.Session;
                var details = Management.Find("Management Details").GetComponent<Text>();
                var choiceA = Management.Find("Upgrade A").GetComponentInChildren<Text>();
                Assert.AreEqual($"{tower.Stats.DisplayName}  •  LV 1\nSELL +{session.GetSaleRefund(tower)}G", details.text);
                Assert.IsTrue(session.Upgrades.TryNext(id, 1, "", out var level2));
                StringAssert.Contains("UPGRADE TO LV 2", choiceA.text);
                StringAssert.Contains(level2.Cost + "G", choiceA.text);
                Assert.AreEqual(2, choiceA.text.Split('\n').Length);
                Assert.IsFalse(choiceA.text.Contains("AVAILABLE") || choiceA.text.Contains("NEED GOLD"));
                Assert.AreEqual(new Color(.18f, .35f, .30f), Management.Find("Upgrade A").GetComponent<Image>().color);
                Assert.IsTrue(Controller.UpgradeSelected(level2.Id, 1, ""));
                Assert.IsTrue(session.Upgrades.TryNext(id, 2, "", out var level3));
                StringAssert.Contains("UPGRADE TO LV 3", choiceA.text);
                StringAssert.Contains(level3.Cost + "G", choiceA.text);
                Assert.IsTrue(Controller.UpgradeSelected(level3.Id, 2, ""));
                Assert.IsTrue(session.Upgrades.TryNext(id, 3, "A", out var pathA));
                Assert.IsTrue(session.Upgrades.TryNext(id, 3, "B", out var pathB));
                string textA = choiceA.text;
                string textB = Management.Find("Upgrade B").GetComponentInChildren<Text>().text;
                StringAssert.Contains(pathA.Name, textA);
                StringAssert.Contains(pathB.Name, textB);
                StringAssert.Contains(descriptionsA[i], textA);
                StringAssert.Contains(descriptionsB[i], textB);
                StringAssert.Contains(pathA.Cost + "G", textA);
                StringAssert.Contains(pathB.Cost + "G", textB);
                Assert.AreEqual(3, textA.Split('\n').Length);
                Assert.AreEqual(3, textB.Split('\n').Length);
                Assert.IsFalse(textA.Contains("AVAILABLE") || textA.Contains("NEED GOLD"));
                Assert.IsFalse(textB.Contains("AVAILABLE") || textB.Contains("NEED GOLD"));
                Assert.AreEqual(new Color(.18f, .35f, .30f), Management.Find("Upgrade A").GetComponent<Image>().color);
                Assert.AreEqual(new Color(.18f, .35f, .30f), Management.Find("Upgrade B").GetComponent<Image>().color);
                foreach (var text in new[] { details.text, textA, textB })
                    foreach (var technical in new[] { "DPS", "DMG", "INTERVAL", "RANGE", "DEALT", "RETAIN", "→" })
                        Assert.IsFalse(text.Contains(technical), id + " displayed " + technical);
                switch (id)
                {
                    case "archer": Assert.Less(pathA.Stats.AttackInterval, tower.Stats.AttackInterval);
                        Assert.Greater(pathB.Stats.CriticalEvery, 0); break;
                    case "cannon": Assert.Greater(pathA.Stats.Damage, tower.Stats.Damage);
                        Assert.Greater(pathB.Stats.ArmorBreakStrength, 0); break;
                    case "bomb": Assert.Greater(pathA.Stats.EffectRadius, tower.Stats.EffectRadius);
                        Assert.Greater(pathB.Stats.ClusterCount, 0); break;
                    case "frost": Assert.Greater(pathA.Stats.EffectRadius, tower.Stats.EffectRadius);
                        Assert.Greater(pathB.Stats.FreezeDuration, 0); break;
                    case "tesla": Assert.Greater(pathA.Stats.MaxTargets, tower.Stats.MaxTargets);
                        Assert.Greater(pathB.Stats.Damage, tower.Stats.Damage); break;
                    case "ballista": Assert.Greater(pathA.Stats.MaxTargets, tower.Stats.MaxTargets);
                        Assert.Greater(pathB.Stats.BoltCount, 1); break;
                    case "inferno": Assert.Greater(pathA.Stats.Stage3Dps, tower.Stats.Stage3Dps);
                        Assert.Greater(pathB.Stats.BeamSlots, 1); break;
                }
            }
        }

        [UnityTest]
        public IEnumerator InvalidReleaseFocusLossPauseAndRetryMaintainContext()
        {
            yield return Load();
            var tile = Tile("archer");
            Click(Center(tile.GetComponent<RectTransform>()), 140);
            var session = Controller.Session;
            int gold = session.Wallet.Current;
            Vector2 invalid = default; bool found = false;
            var route = UnityEngine.Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None)[0].BuildRoute();
            for (float progress = .1f; progress < .9f; progress += .1f)
            {
                Vector2 world = route.EvaluatePosition(route.TotalLength * progress);
                var screen = (Vector2)Camera.main.WorldToScreenPoint(world);
                if (Top(screen).gameObject.GetComponentInParent<BattlefieldInputSurface>() == null) continue;
                invalid = screen; found = true; break;
            }
            Assert.IsTrue(found);
            PressBattlefield(invalid, 141);
            Assert.AreEqual(gold, session.Wallet.Current);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);

            var valid = AvailableField(Stats("archer"), Vector2.zero, out _);
            var hit = Top(valid);
            var interrupted = new PointerEventData(EventSystem.current)
            {
                position = valid, pointerId = 142, button = PointerEventData.InputButton.Left,
                pointerCurrentRaycast = hit
            };
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, interrupted, ExecuteEvents.pointerDownHandler);
            Assert.IsTrue(Controller.HasPreview);
            Controller.gameObject.SendMessage("OnApplicationFocus", false);
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, interrupted, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(gold, session.Wallet.Current);

            Controller.CancelPlacement();
            var tower = Buy("archer", Vector2.zero, out var towerScreen);
            Assert.IsTrue(session.StartWave());
            PressBattlefield(towerScreen, 143);
            Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            Assert.IsTrue(session.Pause());
            double time = session.Clock.SimulationTime;
            var upgrade = Management.Find("Upgrade A").GetComponent<Button>();
            Click(Center(upgrade.GetComponent<RectTransform>()), 144);
            Assert.AreEqual(2, tower.Level);
            Assert.AreEqual(0, session.AdvanceFrame(1));
            Assert.AreEqual(time, session.Clock.SimulationTime);
            Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            Controller.Retry();
            Assert.AreEqual(TowerPanelMode.Shop, Controller.PanelMode);
            Assert.IsTrue(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
            Assert.IsNull(Controller.SelectedTower);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator DefeatClearsManagementAndDisablesBothContentPanels()
        {
            yield return Load();
            Buy("archer", Vector2.zero, out var screen);
            PressBattlefield(screen, 150);
            Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
            Assert.IsTrue(Controller.Session.Enemies.Castle.ApplyDamage(1000));
            Assert.AreEqual(LevelState.Defeat, Controller.Session.State);
            Assert.IsNull(Controller.SelectedTower);
            Assert.IsFalse(Shop.gameObject.activeSelf); Assert.IsFalse(Management.gameObject.activeSelf);
            Assert.IsNull(GameObject.Find("Selected Range"));
        }

        [UnityTest]
        public IEnumerator InsufficientGoldDisablesOnlyUnaffordableUpgradeAndHiddenShopCannotIntercept()
        {
            yield return Load();
            var session = Controller.Session;
            var firstSupport = Buy("tesla", new Vector2(-1.2f, -1f), out _);
            Buy("tesla", new Vector2(1.2f, -1f), out _);
            var inferno = Buy("inferno", new Vector2(0, 1f), out var screen);
            foreach (var id in new[] { "inferno_l2", "inferno_l3", "inferno_l4a" })
                Assert.IsTrue(session.TryUpgrade(inferno, inferno.Level, inferno.Path, id, out var failure), failure.ToString());
            Assert.AreEqual(1150, session.Wallet.Current);
            PressBattlefield(screen, 160);
            yield return null;
            var upgrade = Management.Find("Upgrade A").GetComponent<Button>();
            Assert.IsFalse(upgrade.interactable);
            StringAssert.Contains("<color=#FF7777>1225G</color>", upgrade.GetComponentInChildren<Text>().text);
            Assert.AreEqual(new Color(.25f, .25f, .29f), upgrade.GetComponent<Image>().color);
            Assert.IsFalse(upgrade.GetComponentInChildren<Text>().text.Contains("NEED GOLD"));
            Assert.IsFalse(upgrade.GetComponentInChildren<Text>().text.Contains("AVAILABLE"));
            Assert.IsNull(Top(Center(upgrade.GetComponent<RectTransform>())).gameObject.GetComponentInParent<TowerShopDragSource>());
            Assert.IsFalse(Shop.gameObject.activeInHierarchy);
            Assert.IsTrue(session.TrySell(firstSupport, out var refund));
            Assert.AreEqual(210, refund);
            yield return null;
            Assert.IsTrue(upgrade.interactable);
            Assert.AreEqual(new Color(.18f, .35f, .30f), upgrade.GetComponent<Image>().color);
            Assert.IsFalse(upgrade.GetComponentInChildren<Text>().text.Contains("<color=#FF7777>"));
            Assert.AreEqual(TowerPanelMode.Management, Controller.PanelMode);
        }
    }
}
