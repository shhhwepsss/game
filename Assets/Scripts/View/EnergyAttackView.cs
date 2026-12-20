using System.Collections.Generic;
using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PowerFantasy.Runtime
{
    public sealed class EnergyAttackView : MonoBehaviour
    {
        private sealed class EnemyEffects
        {
            public Transform Model;
            public GameObject ChargeOrb;
            public LineRenderer ChargeRing;
            public Renderer Core;
            public Renderer[][] ChargeWindows;
            public int LitWindow = -1;
            public MaterialPropertyBlock Appearance;
            public MaterialPropertyBlock FlashAppearance;
            public float FlashRemaining;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int HitFlash = Shader.PropertyToID("_HitFlash");
        private static readonly Color InactiveWindow = new(0.26f, 0.075f, 0.016f);
        private static readonly Color ActiveWindow = new(3.2f, 0.83f, 0.061f);
        private MaterialPropertyBlock burstWindowAppearance;
        private readonly Dictionary<int, TrailRenderer> bolts = new Dictionary<int, TrailRenderer>();
        private readonly HashSet<int> visibleBolts = new HashSet<int>();
        private readonly List<int> expiredBolts = new List<int>();
        private FighterSimulationRunner runner;
        private EnemyEffects[] enemies;
        private GameObject chargeOrb;
        private ParticleSystem playerImpact;
        private ParticleSystem wardenShieldImpact;
        private Material wardenShieldMaterial;
        private int lastWardenBlockCount;
        private Material enemyEnergyMaterial;
        private Material burstEnergyMaterial;
        private Material heavyEnergyMaterial;
        private Material playerImpactMaterial;
        private int lastPlayerHitCount;
        private LineRenderer chargeRing;
        private ParticleSystem impact;
        private Material energyMaterial;
        private Material impactMaterial;
        private int lastHitCount;
        private ParticleSystem interruptBurst;
        private Material interruptMaterial;
        private int lastInterruptCount;
        private GameObject reticle;

        internal void Initialize(FighterSimulationRunner simulation)
        {
            runner = simulation;
            burstWindowAppearance = new MaterialPropertyBlock();
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            energyMaterial = new Material(unlit) { color = new Color(0.35f, 1.5f, 2.25f) };
            impactMaterial = new Material(unlit) { color = new Color(2f, 0.83f, 0.22f) };
            enemyEnergyMaterial = new Material(unlit) { color = new Color(2.4f, 1.05f, 0.18f) };
            burstEnergyMaterial = new Material(unlit) { color = new Color(1.25f, 0.36f, 3.4f) };
            heavyEnergyMaterial = new Material(unlit) { color = new Color(3.2f, 0.28f, 0.12f) };
            playerImpactMaterial = new Material(unlit) { color = new Color(3f, 0.23f, 0.08f) };
            chargeOrb = CreateSphere("Charge glow", 0.3f, energyMaterial);
            chargeRing = CreateChargeRing(chargeOrb, energyMaterial);
            enemies = new EnemyEffects[runner.EnemyCount];
            for (int index = 0; index < enemies.Length; index++)
            {
                var model = runner.GetEnemyModel(index);
                Material chargeMaterial = EnemyMaterial(runner.GetEnemyAttackKind(index));
                var orb = CreateSphere("Enemy charge glow", 0.3f, chargeMaterial);
                var core = model.Find("Core").GetComponent<Renderer>();
                var windows = model.Find("Burst charge windows");
                Renderer[][] cues = null;
                if (windows != null)
                {
                    cues = new Renderer[windows.childCount][];
                    for (int cue = 0; cue < cues.Length; cue++)
                        cues[cue] = windows.GetChild(cue).GetComponentsInChildren<Renderer>();
                }
                var appearance = new MaterialPropertyBlock();
                var flashAppearance = new MaterialPropertyBlock();
                core.GetPropertyBlock(appearance);
                core.GetPropertyBlock(flashAppearance);
                flashAppearance.SetFloat(HitFlash, 1f);
                enemies[index] = new EnemyEffects
                {
                    Model = model,
                    ChargeOrb = orb,
                    ChargeRing = CreateChargeRing(orb, chargeMaterial),
                    Core = core,
                    ChargeWindows = cues,
                    Appearance = appearance,
                    FlashAppearance = flashAppearance
                };
            }
            impact = CreateImpact("Enemy impact burst", impactMaterial);
            playerImpact = CreateImpact("Player impact burst", playerImpactMaterial);
            if (runner.IsWardenDuel)
            {
                wardenShieldMaterial = new Material(unlit) { color = new Color(2.4f, 1.55f, 0.84f) };
                wardenShieldImpact = CreateImpact("Warden shield sparks", wardenShieldMaterial);
            }
            interruptMaterial = new Material(unlit) { color = new Color(2.1f, 4f, 5f) };
            interruptBurst = CreateInterruptBurst();
            reticle = CreateCrosshair();
        }

        private void LateUpdate()
        {
            if (runner == null)
                return;

            reticle.SetActive(runner.enabled && !runner.IsTargetLocked);
            RenderCharge();
            for (int index = 0; index < enemies.Length; index++)
            {
                float progress = runner.GetEnemyChargeProgress(index);
                RenderEnemyCharge(enemies[index], progress);
                RenderBurstCue(enemies[index], progress, runner.GetEnemyBurstShotsRemaining(index));
            }
            RenderBolts();
            RenderImpact();
            RenderWardenShieldImpact();
            RenderInterrupt();
        }

        private void RenderCharge()
        {
            float progress = runner.ChargeProgress;
            chargeOrb.SetActive(progress > 0f);
            if (progress <= 0f)
                return;

            Transform fighter = runner.FighterModel;
            chargeOrb.transform.SetPositionAndRotation(
                fighter.position + fighter.forward * 0.95f + Vector3.up * 0.35f, fighter.rotation);
            float orbScale = Mathf.Lerp(0.22f, 0.65f, progress);
            chargeOrb.transform.localScale = Vector3.one * orbScale;
            chargeRing.transform.localScale = Vector3.one * (Mathf.Lerp(0.85f, 0.28f, progress) / orbScale);
        }

        private void RenderEnemyCharge(EnemyEffects enemy, float progress)
        {
            bool charging = runner.enabled && progress > 0f;
            enemy.ChargeOrb.SetActive(charging);
            if (!charging)
                return;

            Vector3 position = enemy.Model.position + Vector3.up * (runner.IsWardenDuel ? 1.9f : 1.3f);
            Vector3 direction = runner.FighterModel.position - position;
            Quaternion rotation = direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction)
                : enemy.Model.rotation;
            float orbScale = Mathf.Lerp(0.35f, 1.0f, progress);
            enemy.ChargeOrb.transform.SetPositionAndRotation(position, rotation);
            enemy.ChargeOrb.transform.localScale = Vector3.one * orbScale;
            enemy.ChargeRing.transform.localScale = Vector3.one * (Mathf.Lerp(0.95f, 1.7f, progress) / orbScale);
        }

        private void RenderBurstCue(EnemyEffects enemy, float progress, int remaining)
        {
            if (enemy.ChargeWindows == null)
                return;

            int lit = -1;
            if (runner.enabled && enemy.Model.gameObject.activeSelf)
            {
                if (progress > 0f)
                    lit = 0;
                else if (remaining > 0)
                    lit = enemy.ChargeWindows.Length - remaining;
            }
            if (lit == enemy.LitWindow)
                return;
            enemy.LitWindow = lit;
            for (int i = 0; i < enemy.ChargeWindows.Length; i++)
            {
                burstWindowAppearance.SetColor(BaseColor, i == lit ? ActiveWindow : InactiveWindow);
                foreach (Renderer window in enemy.ChargeWindows[i])
                    window.SetPropertyBlock(burstWindowAppearance);
            }
        }

        private void RenderBolts()
        {
            visibleBolts.Clear();
            RenderBolts(runner.ActiveBolts, false);
            RenderBolts(runner.EnemyBolts, true);

            expiredBolts.Clear();
            foreach (var bolt in bolts)
            {
                if (!visibleBolts.Contains(bolt.Key))
                    expiredBolts.Add(bolt.Key);
            }
            foreach (int id in expiredBolts)
            {
                Destroy(bolts[id].gameObject);
                bolts.Remove(id);
            }
        }

        private void RenderBolts(IReadOnlyList<EnergyBolt> activeBolts, bool enemy)
        {
            foreach (var bolt in activeBolts)
            {
                visibleBolts.Add(bolt.Id);
                if (!bolts.TryGetValue(bolt.Id, out var trail))
                {
                    bool heavy = bolt.Kind == SentinelAttackKind.Heavy;
                    Material material = enemy ? EnemyMaterial(bolt.Kind) : energyMaterial;
                    var orb = CreateSphere(enemy ? "Enemy energy bolt" : "Energy bolt", heavy ? 1.05f : 0.46f, material);
                    orb.transform.position = bolt.Position.ToUnity();
                    trail = orb.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = material;
                    trail.time = heavy ? 0.5f : 0.26f;
                    trail.startWidth = heavy ? 0.75f : 0.30f;
                    trail.endWidth = 0f;
                    bolts.Add(bolt.Id, trail);
                }
                trail.transform.position = bolt.Position.ToUnity();
            }
        }

        private Material EnemyMaterial(SentinelAttackKind kind)
        {
            return kind switch
            {
                SentinelAttackKind.Burst => burstEnergyMaterial,
                SentinelAttackKind.Heavy => heavyEnergyMaterial,
                _ => enemyEnergyMaterial
            };
        }

        private void RenderImpact()
        {
            if (runner.HitCount < lastHitCount)
            {
                impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach (var enemy in enemies)
                {
                    enemy.Core.SetPropertyBlock(enemy.Appearance);
                    enemy.FlashRemaining = 0f;
                }
            }
            else if (runner.HitCount > lastHitCount)
            {
                bool finalSeal = runner.IsWardenDuel && runner.EnemyHealth == 0;
                EmitImpact(impact, finalSeal ? runner.WardenCore : runner.LastHitPoint, finalSeal ? 110 : 24);
                var enemy = enemies[runner.LastHitEnemyIndex];
                enemy.Core.SetPropertyBlock(enemy.FlashAppearance);
                enemy.FlashRemaining = 0.18f;
            }
            lastHitCount = runner.HitCount;

            if (runner.PlayerHitCount < lastPlayerHitCount)
                playerImpact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (runner.PlayerHitCount > lastPlayerHitCount)
                EmitImpact(playerImpact, runner.LastPlayerHitPoint, 32);
            lastPlayerHitCount = runner.PlayerHitCount;

            foreach (var enemy in enemies)
            {
                if (enemy.FlashRemaining <= 0f)
                    continue;

                enemy.FlashRemaining -= Time.deltaTime;
                if (enemy.FlashRemaining <= 0f)
                    enemy.Core.SetPropertyBlock(enemy.Appearance);
            }
        }

        private void RenderWardenShieldImpact()
        {
            if (wardenShieldImpact == null) return;
            if (runner.WardenBlockCount < lastWardenBlockCount)
                wardenShieldImpact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (runner.WardenBlockCount > lastWardenBlockCount)
                EmitImpact(wardenShieldImpact, runner.LastWardenBlockPoint, 14);
            lastWardenBlockCount = runner.WardenBlockCount;
        }

        private void RenderInterrupt()
        {
            int interruptCount = runner.InterruptCount;
            if (interruptCount < lastInterruptCount)
                interruptBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (interruptCount > lastInterruptCount)
                EmitImpact(interruptBurst, runner.LastInterruptPoint, 56);
            lastInterruptCount = interruptCount;
        }

        private void OnDestroy()
        {
            if (enemies != null)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy != null && enemy.Core != null)
                        enemy.Core.SetPropertyBlock(enemy.Appearance);
                }
            }
            Destroy(reticle);
            Destroy(energyMaterial);
            Destroy(impactMaterial);
            Destroy(enemyEnergyMaterial);
            Destroy(burstEnergyMaterial);
            Destroy(heavyEnergyMaterial);
            Destroy(playerImpactMaterial);
            Destroy(wardenShieldMaterial);
            if (interruptBurst != null)
                Destroy(interruptBurst.gameObject);
            Destroy(interruptMaterial);
        }

        private GameObject CreateSphere(string objectName, float scale, Material material)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = objectName;
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * scale;
            var collider = sphere.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            sphere.GetComponent<Renderer>().sharedMaterial = material;
            return sphere;
        }

        private LineRenderer CreateChargeRing(GameObject orb, Material material)
        {
            var ring = new GameObject("Charge ring");
            ring.transform.SetParent(orb.transform, false);
            var line = ring.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = 0.05f;
            line.positionCount = 32;
            for (int index = 0; index < line.positionCount; index++)
            {
                float angle = index * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(index, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
            }
            orb.SetActive(false);
            return line;
        }

        private ParticleSystem CreateImpact(string objectName, Material material)
        {
            var host = new GameObject(objectName);
            host.transform.SetParent(transform, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.24f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            host.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return system;
        }

        private ParticleSystem CreateInterruptBurst()
        {
            var system = CreateImpact("Charge interruption burst", interruptMaterial);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var shards = system.GetComponent<ParticleSystemRenderer>();
            shards.renderMode = ParticleSystemRenderMode.Stretch;
            shards.lengthScale = 2.5f;
            shards.velocityScale = 0.08f;
            return system;
        }

        private GameObject CreateCrosshair()
        {
            var hud = new GameObject("Combat HUD", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(hud, gameObject.scene);
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var dot = new GameObject("Free aim reticle", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(hud.transform, false);
            var rect = dot.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(5f, 5f);
            var image = dot.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
            hud.SetActive(false);
            return hud;
        }

        private static void EmitImpact(ParticleSystem system, Vector3 position, int count)
        {
            system.transform.position = position;
            if (!system.isPlaying)
                system.Play();
            system.Emit(count);
        }
    }
}
