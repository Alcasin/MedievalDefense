using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    // The campaign sprites are views. Combat and placement read TowerRuntime.Position exclusively.
    public sealed partial class M3GameController
    {
        private sealed class TowerMotion
        {
            public TowerRuntime Tower;
            public SpriteRenderer Art;
            public Vector3 Scale;
            public Vector2 Kick;
            public int BeamStage;
            public float Settle, Upgrade;
            public double Fired = -1;
        }

        private sealed class Echo
        {
            public SpriteRenderer Art;
            public Vector3 Scale;
            public Color Tint;
            public double Start;
            public float Duration;
        }

        private sealed class Reward
        {
            public Text Label;
            public Vector3 Origin;
            public double Start;
        }

        private readonly Dictionary<int, TowerMotion> towerMotion = new Dictionary<int, TowerMotion>();
        private readonly Dictionary<int, double> hits = new Dictionary<int, double>();
        private readonly Echo[] echoes = new Echo[8];
        private readonly Reward[] rewards = new Reward[3];
        private readonly LineRenderer[] contacts = new LineRenderer[3];
        private readonly float[] contactLife = new float[3];
        private readonly int[] contactOwner = new int[3];
        private SpriteRenderer castleArt;
        private Color castleTint;
        private CanvasGroup bossGroup, panelFade;
        private float goldTime, waveTime;
        private int lastWave = -1;
        private double castleHit = -1, bossStart = -1, phaseStart = -1, nextReward;
        private double Now => session.Clock.SimulationTime;
        private float Remaining(double start, float duration) =>
            start < 0 ? 0 : Mathf.Clamp01(1 - (float)(Now - start) / duration);

        private void InitializeFeedback()
        {
            castleArt = GameObject.Find("Shared Castle Destination")?.GetComponent<SpriteRenderer>();
            if (castleArt != null) castleTint = castleArt.color;
            bossGroup = bossHealthRoot.AddComponent<CanvasGroup>();
            statusText.supportRichText = true;
            session.TowerPurchased += PurchaseMotion;
            session.TowerUpgraded += UpgradeMotion;
            session.Combat.TowerFired += Recoil;
            session.Enemies.Damaged += Hit;
            session.Enemies.Castle.Changed += CastleChanged;
            session.Enemies.BossPhaseChanged += PhaseChanged;
            session.KillRewardCredited += Credit;
            session.WaveRewardCredited += WaveCredit;
        }

        private void DisposeFeedback()
        {
            session.TowerPurchased -= PurchaseMotion;
            session.TowerUpgraded -= UpgradeMotion;
            session.Combat.TowerFired -= Recoil;
            session.Enemies.Damaged -= Hit;
            session.Enemies.Castle.Changed -= CastleChanged;
            session.Enemies.BossPhaseChanged -= PhaseChanged;
            session.KillRewardCredited -= Credit;
            session.WaveRewardCredited -= WaveCredit;
            foreach (var reward in rewards) if (reward?.Label != null) Destroy(reward.Label.gameObject);
            foreach (var echo in echoes) if (echo?.Art != null) Destroy(echo.Art.gameObject);
            foreach (var contact in contacts) if (contact != null) Destroy(contact.gameObject);
        }

        private void PurchaseMotion(TowerRuntime tower)
        {
            var view = towerViews[tower.RuntimeId];
            var motion = new TowerMotion { Tower = tower, Art = view.GetComponent<SpriteRenderer>(),
                Scale = view.transform.localScale, Settle = .2f };
            towerMotion.Add(tower.RuntimeId, motion);
            Pose(motion);
            for (int i = 0; i < contacts.Length; i++)
            {
                if (contactLife[i] > 0) continue;
                if (contacts[i] == null)
                {
                    contacts[i] = Circle("Ground contact", towerContainer, tower.Position, .32f, Color.clear);
                    ClipRange(contacts[i]);
                }
                var line = contacts[i];
                line.gameObject.SetActive(true);
                line.transform.position = tower.Position + Vector2.down * .21f;
                contactLife[i] = .2f;
                contactOwner[i] = tower.RuntimeId;
                DrawContact(i);
                break;
            }
        }

        private void DrawContact(int i)
        {
            float k = contactLife[i] / .2f;
            var line = contacts[i];
            if (k <= 0) { line.gameObject.SetActive(false); return; }
            line.transform.localScale = new Vector3(1.18f - .55f * k, .42f - .2f * k, 1);
            line.startColor = line.endColor = new Color(.91f, .76f, .5f, .48f * k);
        }

        private void UpgradeMotion(TowerRuntime tower)
        {
            var view = towerViews[tower.RuntimeId];
            TowerVisualCatalog.Apply(view, tower.Stats.Id, tower.Level, tower.Path);
            if (!towerMotion.TryGetValue(tower.RuntimeId, out var motion)) return;
            motion.Scale = view.transform.localScale;
            motion.Upgrade = .28f;
            Pose(motion);
        }

        private void Recoil(TowerRuntime tower, Vector2 aim)
        {
            if (!towerMotion.TryGetValue(tower.RuntimeId, out var motion)) return;
            motion.Fired = Now;
            motion.Kick = (tower.Position - aim).normalized;
        }

        private void Pose(TowerMotion motion)
        {
            var tower = motion.Tower;
            float settle = motion.Settle / .2f, upgrade = motion.Upgrade / .28f;
            float scale = 1 + .045f * Mathf.Sin(upgrade * Mathf.PI);
            Vector2 offset = Vector2.up * (.065f * settle * settle - .023f * Mathf.Sin(settle * Mathf.PI));
            Color tint = Color.white;
            if (tower.Stats.Id == "inferno")
            {
                if (motion.BeamStage > 0)
                    tint = Color.Lerp(Color.white, new Color(1, .62f, .26f), .11f * motion.BeamStage + .035f * Mathf.Sin((float)Now * 5));
            }
            else if (motion.Fired >= 0)
            {
                float k = Remaining(motion.Fired, tower.Stats.Id == "ballista" ? .21f : .16f);
                float kick = k * k;
                switch (tower.Stats.Id)
                {
                    case "archer": offset += motion.Kick * (.023f * kick); break;
                    case "ballista": offset += motion.Kick * (.052f * kick); break;
                    case "bomb": offset += Vector2.down * (.032f * kick); break;
                    case "cannon":
                        offset += motion.Kick * (.046f * kick);
                        tint = Color.Lerp(Color.white, new Color(1, .86f, .62f), kick);
                        break;
                    case "frost":
                        scale += .025f * k;
                        tint = Color.Lerp(Color.white, new Color(.7f, .94f, 1), k);
                        break;
                    case "tesla":
                        scale += .018f * kick;
                        tint = Color.Lerp(Color.white, new Color(.68f, .81f, 1), kick);
                        break;
                }
                if (k == 0) motion.Fired = -1;
            }
            motion.Art.color = Color.Lerp(tint, new Color(1, .85f, .46f), upgrade);
            motion.Art.transform.position = tower.Position + offset;
            motion.Art.transform.localScale = motion.Scale * scale;
        }

        private void Hit(EnemyLease lease)
        {
            int id = lease.Enemy.RuntimeId;
            if (!hits.TryGetValue(id, out double last) || Now - last >= .25) hits[id] = Now;
        }

        private void TintEnemy(EnemyLease lease, SpriteRenderer art)
        {
            if (hits.TryGetValue(lease.Enemy.RuntimeId, out double last))
                art.color = Color.Lerp(art.color, new Color(1, .42f, .31f), .32f * Remaining(last, .13f));
            if (lease.Enemy.IsBoss)
                art.color = Color.Lerp(art.color, new Color(1, .72f, .36f),
                    .48f * Mathf.Max(Remaining(bossStart, .45f), Remaining(phaseStart, .36f)));
        }

        private void RetireEnemy(EnemyLease lease, EnemyOutcome outcome, GameObject view)
        {
            hits.Remove(lease.Enemy.RuntimeId);
            if (lease.Enemy.IsBoss) bossStart = phaseStart = -1;
            if (outcome != EnemyOutcome.Died || session.State != LevelState.Combat) return;
            var source = view.GetComponent<SpriteRenderer>();
            // Last slot is reserved for the boss. Never retain a lease or a pooled transform.
            for (int i = lease.Enemy.IsBoss ? echoes.Length - 1 : 0; i < echoes.Length; i++)
            {
                if (!lease.Enemy.IsBoss && i == echoes.Length - 1) break;
                if (echoes[i] == null)
                {
                    var obj = new GameObject("Fallen silhouette", typeof(SpriteRenderer));
                    obj.transform.SetParent(enemyContainer, false);
                    echoes[i] = new Echo { Art = obj.GetComponent<SpriteRenderer>() };
                }
                var echo = echoes[i];
                if (echo.Duration > 0) continue;
                echo.Duration = lease.Enemy.IsBoss ? .38f : .23f;
                echo.Start = Now;
                echo.Art.sprite = source.sprite;
                echo.Art.flipX = source.flipX;
                echo.Art.sortingOrder = source.sortingOrder - 1;
                echo.Art.color = echo.Tint = source.color;
                echo.Art.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
                echo.Art.transform.localScale = echo.Scale = view.transform.localScale;
                echo.Art.gameObject.SetActive(true);
                break;
            }
        }

        private void Credit(Vector2 point, int amount)
        {
            if (Now < nextReward) return;
            var field = campaignMap.Battlefield;
            point.x = Mathf.Clamp(point.x, field.xMin + .45f, field.xMax - .45f);
            point.y = Mathf.Clamp(point.y + .16f, field.yMin + .2f, field.yMax - .5f);
            foreach (var active in rewards)
                if (active != null && active.Label.gameObject.activeSelf &&
                    ((Vector2)active.Origin - point).sqrMagnitude < .36f) return;
            for (int i = 0; i < rewards.Length; i++)
            {
                if (rewards[i] == null)
                {
                    var obj = new GameObject("Credited gold", typeof(RectTransform), typeof(Text), typeof(Shadow));
                    obj.transform.SetParent(statusText.canvas.transform, false);
                    var label = obj.GetComponent<Text>();
                    label.font = statusText.font;
                    label.fontSize = 27;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.raycastTarget = false;
                    label.rectTransform.sizeDelta = new Vector2(130, 44);
                    obj.SetActive(false);
                    rewards[i] = new Reward { Label = label };
                }
                var item = rewards[i];
                if (item.Label.gameObject.activeSelf) continue;
                item.Origin = point;
                item.Start = Now;
                item.Label.text = "+" + amount + "G";
                item.Label.gameObject.SetActive(true);
                DrawReward(item);
                nextReward = Now + .25;
                break;
            }
        }

        private void DrawReward(Reward item)
        {
            float k = Remaining(item.Start, .72f);
            if (k <= 0) { item.Label.gameObject.SetActive(false); return; }
            var rect = item.Label.rectTransform;
            var screen = worldCamera.WorldToScreenPoint(item.Origin + Vector3.up * (.29f * (1 - k)));
            var canvas = item.Label.canvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, screen, camera, out var local);
            rect.anchoredPosition = local;
            item.Label.color = new Color(1, .88f, .36f, Mathf.Min(1, k * 2));
        }

        private void CastleChanged(int current, int maximum)
        {
            if (current < maximum && Now - castleHit >= .4) castleHit = Now;
        }

        private void BossEntrance()
        {
            bossStart = Now;
            phaseStart = -1;
            bossGroup.alpha = .62f;
        }

        private void PhaseChanged(EnemyLease lease, BossPhase phase) => phaseStart = Now;
        private void WaveCredit(int amount) => goldTime = .55f;

        private string HudValues()
        {
            bool hurt = Remaining(castleHit, .32f) > 0;
            var castle = session.Enemies.Castle;
            return $"{(hurt ? "<color=#FF9773>" : "")}CASTLE {castle.Current}/{castle.Maximum}{(hurt ? "</color>" : "")}     " +
                $"{(goldTime > 0 ? "<color=#FFDC57>" : "")}GOLD {session.Wallet.Current}{(goldTime > 0 ? "</color>" : "")}     " +
                $"{(waveTime > 0 ? "<color=#FFDC85>" : "")}WAVE {session.CurrentWaveNumber}/{session.TotalWaves}{(waveTime > 0 ? "</color>" : "")}\n";
        }

        private void BeginPanelFade(TowerPanelMode mode)
        {
            if (panelFade != null) panelFade.alpha = 1;
            var panel = mode == TowerPanelMode.Shop ? shopPanel : managementPanel;
            if (!panel.TryGetComponent(out panelFade)) panelFade = panel.gameObject.AddComponent<CanvasGroup>();
            panelFade.alpha = .8f;
        }

        private void AnimateFeedback(float delta)
        {
            goldTime = Mathf.Max(0, goldTime - delta);
            waveTime = Mathf.Max(0, waveTime - delta);
            if (panelFade != null && panelFade.alpha < 1)
                panelFade.alpha = Mathf.MoveTowards(panelFade.alpha, 1, delta * 1.8f);
            foreach (var motion in towerMotion.Values)
            {
                if (motion.Settle <= 0 && motion.Upgrade <= 0 && motion.Fired < 0) continue;
                motion.Settle = Mathf.Max(0, motion.Settle - delta);
                motion.Upgrade = Mathf.Max(0, motion.Upgrade - delta);
                Pose(motion);
            }
            for (int i = 0; i < contacts.Length; i++)
                if (contactLife[i] > 0) { contactLife[i] -= delta; DrawContact(i); }
            foreach (var echo in echoes)
            {
                if (echo == null || echo.Duration <= 0) continue;
                float k = Remaining(echo.Start, echo.Duration);
                if (k <= 0) { echo.Duration = 0; echo.Art.gameObject.SetActive(false); continue; }
                var color = echo.Tint;
                color.a *= k;
                echo.Art.color = color;
                echo.Art.transform.localScale = echo.Scale * (.83f + .17f * k);
            }
            foreach (var item in rewards)
                if (item != null && item.Label.gameObject.activeSelf) DrawReward(item);
            if (castleArt != null)
                castleArt.color = Color.Lerp(castleTint, new Color(1, .56f, .35f), .65f * Remaining(castleHit, .24f));
            bossGroup.alpha = 1 - .38f * Remaining(bossStart, .35f);
            bossHealthLabel.color = Color.Lerp(Color.white, new Color(1, .72f, .28f), Remaining(phaseStart, .4f));
        }

        private void FeedbackState(LevelState state)
        {
            if (state == LevelState.Combat && lastWave != session.CurrentWaveIndex)
            {
                waveTime = .45f;
                lastWave = session.CurrentWaveIndex;
            }
            // Victory follows WaveComplete synchronously. Keep the just-credited wave HUD cue.
            if (state == LevelState.WaveComplete || state == LevelState.Defeat ||
                (state == LevelState.Preparation && session.CompletedWaves == 0)) ResetFeedback();
        }

        private void ResetFeedback()
        {
            if (panelFade != null) panelFade.alpha = 1;
            hits.Clear();
            castleHit = bossStart = phaseStart = -1;
            nextReward = 0;
            lastWave = -1;
            waveTime = goldTime = 0;
            foreach (var motion in towerMotion.Values)
            {
                motion.Fired = -1;
                motion.BeamStage = 0;
                motion.Settle = motion.Upgrade = 0;
                Pose(motion);
            }
            foreach (var echo in echoes)
                if (echo != null) { echo.Duration = 0; echo.Art.gameObject.SetActive(false); }
            foreach (var item in rewards)
                if (item != null) item.Label.gameObject.SetActive(false);
            for (int i = 0; i < contacts.Length; i++)
            {
                contactLife[i] = 0;
                if (contacts[i] != null) contacts[i].gameObject.SetActive(false);
            }
            if (castleArt != null) castleArt.color = castleTint;
            bossGroup.alpha = 1;
            bossHealthLabel.color = Color.white;
        }
    }
}
