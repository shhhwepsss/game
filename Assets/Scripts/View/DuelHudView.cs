using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PowerFantasy.Runtime
{
    public sealed class DuelHudView : MonoBehaviour
    {
        private readonly Image[] playerSegments = new Image[FighterSimulationRunner.PlayerMaxHealth];
        private readonly Color panelColor = new Color(0.025f, 0.045f, 0.075f, 0.92f);
        private readonly Color lockedPanelColor = new Color(0.33f, 0.17f, 0.055f, 0.97f);
        private readonly Color playerColor = new Color(0.25f, 0.84f, 1f);
        private readonly Color enemyColor = new Color(1f, 0.64f, 0.24f);
        private FighterSimulationRunner runner;
        private Camera viewCamera;
        private GameObject hud;
        private RectTransform hudRect;
        private Text playerLabel;
        private Image[][] enemySegments;
        private Image[] enemyPanels;
        private Text[] enemyLabels;

        internal void Initialize(FighterSimulationRunner simulation, Camera camera)
        {
            runner = simulation;
            viewCamera = camera;
            hud = new GameObject("Duel health", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(hud, gameObject.scene);
            hudRect = hud.GetComponent<RectTransform>();
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var playerPanel = CreateHealthPanel("Вы", 156f, playerSegments, font, out playerLabel);
            playerPanel.rectTransform.anchorMin = playerPanel.rectTransform.anchorMax =
                playerPanel.rectTransform.pivot = new Vector2(0f, 1f);
            playerPanel.rectTransform.anchoredPosition = new Vector2(24f, -24f);
            enemySegments = new Image[runner.EnemyCount][];
            enemyPanels = new Image[runner.EnemyCount];
            enemyLabels = new Text[runner.EnemyCount];
            for (int index = 0; index < enemySegments.Length; index++)
            {
                enemySegments[index] = new Image[runner.GetEnemyMaxHealth(index)];
                enemyPanels[index] = CreateHealthPanel(
                    runner.IsWardenDuel ? "Страж Бури" : $"Противник {index + 1}",
                    runner.IsWardenDuel ? 230f : 128f, enemySegments[index], font, out enemyLabels[index]);
                var rect = enemyPanels[index].rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0f);
            }
            UpdateHealth();
        }

        private void LateUpdate()
        {
            if (runner != null)
                UpdateHealth();
        }

        private void OnDestroy() => Destroy(hud);

        private void UpdateHealth()
        {
            hud.SetActive(runner.enabled);
            if (!runner.enabled)
                return;

            RenderHealth(playerSegments, runner.PlayerHealth, playerColor);
            SetLabel(playerLabel, $"Вы  {runner.PlayerHealth}/{playerSegments.Length}");
            for (int index = 0; index < enemySegments.Length; index++)
            {
                var panel = enemyPanels[index];
                int health = runner.GetEnemyHealth(index);
                if (health <= 0 || !runner.CanSeeEnemy(index) || !TryPositionEnemyPanel(index, panel.rectTransform))
                {
                    panel.gameObject.SetActive(false);
                    continue;
                }

                panel.gameObject.SetActive(true);
                bool locked = index == runner.LockedTargetIndex;
                panel.color = locked ? lockedPanelColor : panelColor;
                string marker = locked ? "◆ " : "";
                string name = runner.IsWardenDuel
                    ? (runner.WardenFight.Beat == WardenBeat.Exposed ? "Тыл открыт" : "Под щитом")
                    : $"#{index + 1}";
                SetLabel(enemyLabels[index], $"{marker}{name}  {health}/{enemySegments[index].Length}");
                RenderHealth(enemySegments[index], health, enemyColor);
            }
        }

        private bool TryPositionEnemyPanel(int index, RectTransform rect)
        {
            if (viewCamera == null)
                return false;

            var core = runner.GetEnemyModel(index).position;
            var viewport = viewCamera.WorldToViewportPoint(core);
            if (viewport.z < viewCamera.nearClipPlane || viewport.z > viewCamera.farClipPlane ||
                viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
                return false;

            var anchor = viewCamera.WorldToViewportPoint(core + Vector3.up * (runner.IsWardenDuel ? 4.35f : 2.8f));
            Vector2 position = Vector2.Scale(new Vector2(anchor.x - 0.5f, anchor.y - 0.5f), hudRect.rect.size);

            var bounds = hudRect.rect;
            float halfWidth = rect.rect.width * 0.5f;
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth),
                Mathf.Clamp(position.y, bounds.yMin, bounds.yMax - rect.rect.height));
            return true;
        }

        private Image CreateHealthPanel(string caption, float width, Image[] segments, Font font, out Text label)
        {
            var panel = new GameObject(caption, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(hud.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, 54f);
            var background = panel.GetComponent<Image>();
            background.color = panelColor;
            background.raycastTarget = false;

            label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.font = font;
            label.fontSize = 17;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            float contentWidth = width - 24f;
            Place(label.rectTransform, panel.transform, new Vector2(12f, -6f), new Vector2(contentWidth, 24f));

            const float gap = 4f;
            float segmentWidth = (contentWidth - gap * (segments.Length - 1)) / segments.Length;
            for (int index = 0; index < segments.Length; index++)
            {
                var segment = new GameObject("Health segment", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                segment.raycastTarget = false;
                Place(segment.rectTransform, panel.transform, new Vector2(12f + index * (segmentWidth + gap), -36f),
                    new Vector2(segmentWidth, 8f));
                segments[index] = segment;
            }

            return background;
        }

        private static void SetLabel(Text label, string value)
        {
            if (label.text != value)
                label.text = value;
        }

        private static void RenderHealth(Image[] segments, int health, Color color)
        {
            var depleted = new Color(0.21f, 0.27f, 0.34f);
            for (int index = 0; index < segments.Length; index++)
                segments[index].color = index < health ? color : depleted;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
