using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PowerFantasy.Runtime
{
    public sealed class DuelHudView : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.026f, 0.058f, 0.083f, 0.88f);
        private static readonly Color LockedPanelColor = new Color(0.09f, 0.115f, 0.13f, 0.96f);
        private static readonly Color PlayerColor = new Color(0.28f, 0.84f, 1f);
        private static readonly Color EnemyColor = new Color(1f, 0.64f, 0.24f);
        private static readonly Color DepletedColor = new Color(0.21f, 0.27f, 0.34f);
        private static readonly Color StunColor = new Color(1f, 0.85f, 0.54f);
        private readonly Image[] playerSegments = new Image[FighterSimulationRunner.PlayerMaxHealth];
        private FighterSimulationRunner runner;
        private Camera viewCamera;
        private GameObject hud;
        private RectTransform hudRect;
        private Text playerLabel;
        private Text dashLabel;
        private float dashRechargeSeconds;
        private Image firstDashFill;
        private Image secondDashFill;
        private EnemyPanel[] enemyPanels;

        private sealed class EnemyPanel
        {
            public Image Background;
            public Text Label;
            public Image[] Segments;
            public RectTransform Stun;
            public Image StunFill;
            public Rect PlacedBounds;
        }

        internal void Initialize(FighterSimulationRunner simulation, Camera camera, float rechargeSeconds)
        {
            runner = simulation;
            viewCamera = camera;
            dashRechargeSeconds = rechargeSeconds;
            hud = new GameObject("Duel health", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(hud, gameObject.scene);
            hudRect = hud.GetComponent<RectTransform>();
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CreatePlayerPanel(font);
            enemyPanels = new EnemyPanel[runner.EnemyCount];
            for (int index = 0; index < enemyPanels.Length; index++)
                enemyPanels[index] = CreateEnemyPanel(index, font);
            UpdateHud();
        }

        private void LateUpdate()
        {
            if (runner != null)
                UpdateHud();
        }

        private void OnDestroy() => Destroy(hud);

        private void CreatePlayerPanel(Font font)
        {
            var panel = CreateImage("Вы", hudRect, Vector2.zero, new Vector2(268f, 52f), PanelColor);
            var rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 18f);
            CreateImage("Top accent", rect, new Vector2(0f, 0f), new Vector2(268f, 1f),
                new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, 0.35f));
            playerLabel = CreateLabel("Health", rect, font, 15, new Vector2(12f, -6f), new Vector2(126f, 21f));
            CreateSegments(rect, playerSegments, new Vector2(12f, -32f), 126f, 6f);
            dashLabel = CreateLabel("Dash", rect, font, 12, new Vector2(152f, -6f), new Vector2(104f, 20f));
            firstDashFill = CreateMeter("Dash charge 1", rect, new Vector2(152f, -31f), new Vector2(47f, 8f),
                PlayerColor);
            secondDashFill = CreateMeter("Dash charge 2", rect, new Vector2(206f, -31f), new Vector2(47f, 8f),
                PlayerColor);
        }

        private EnemyPanel CreateEnemyPanel(int index, Font font)
        {
            string enemyName = runner.GetEnemyModel(index).name;
            var background = CreateImage($"{enemyName} status", hudRect, Vector2.zero, new Vector2(110f, 32f),
                PanelColor);
            var rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            var label = CreateLabel("Name and health", rect, font, 13, new Vector2(8f, -2f), new Vector2(94f, 20f));
            var segments = new Image[runner.GetEnemyMaxHealth(index)];
            CreateSegments(rect, segments, new Vector2(8f, -23f), 94f, 4f);
            var stun = CreateImage("Stun recovery", rect, new Vector2(8f, -30f), new Vector2(94f, 13f),
                Color.clear).rectTransform;
            var stunLabel = CreateLabel("Stunned", stun, font, 9, Vector2.zero, new Vector2(57f, 13f));
            stunLabel.text = "ОГЛУШЁН";
            stunLabel.color = StunColor;
            var stunFill = CreateMeter("Stun countdown", stun, new Vector2(57f, -5f), new Vector2(37f, 4f), StunColor);
            return new EnemyPanel { Background = background, Label = label, Segments = segments, Stun = stun,
                StunFill = stunFill };
        }

        private void UpdateHud()
        {
            hud.SetActive(runner.enabled);
            if (!runner.enabled)
                return;

            RenderHealth(playerSegments, runner.PlayerHealth, PlayerColor);
            SetLabel(playerLabel, $"Вы  {runner.PlayerHealth}/{playerSegments.Length}");
            var state = runner.CurrentState;
            bool dashLocked = state.DashCooldownRemaining > 0f;
            SetLabel(dashLabel, dashLocked ? $"РЫВОК  {state.DashCooldownRemaining:F1} с" : "РЫВОК");
            RenderDashSlot(firstDashFill, state.DashFirstRechargeRemaining, dashLocked);
            RenderDashSlot(secondDashFill, state.DashSecondRechargeRemaining, dashLocked);

            foreach (var panel in enemyPanels)
                panel.PlacedBounds = default;
            int locked = runner.LockedTargetIndex;
            if (locked >= 0)
                RenderEnemy(locked, true);
            for (int index = 0; index < enemyPanels.Length; index++)
                if (index != locked)
                    RenderEnemy(index, false);
        }

        private void RenderDashSlot(Image fill, float remaining, bool dashLocked)
        {
            float fraction = dashRechargeSeconds > 0f ? 1f - remaining / dashRechargeSeconds : 1f;
            fill.color = remaining > 0f ? new Color(0.24f, 0.48f, 0.58f)
                : dashLocked ? new Color(0.32f, 0.63f, 0.71f) : PlayerColor;
            SetFill(fill, fraction);
        }

        private void RenderEnemy(int index, bool locked)
        {
            var panel = enemyPanels[index];
            int health = runner.GetEnemyHealth(index);
            float stun = runner.GetEnemyStunRemaining(index);
            var rect = panel.Background.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, stun > 0f ? 47f : 32f);
            bool visible = health > 0 && runner.CanSeeEnemy(index) && TryPositionEnemyPanel(index, panel);
            panel.Background.gameObject.SetActive(visible);
            if (!visible)
                return;

            panel.Background.color = locked ? LockedPanelColor : PanelColor;
            SetLabel(panel.Label, $"{runner.GetEnemyModel(index).name}  {health}/{panel.Segments.Length}");
            RenderHealth(panel.Segments, health, EnemyColor);
            panel.Stun.gameObject.SetActive(stun > 0f);
            if (stun > 0f)
                SetFill(panel.StunFill, stun / FighterSimulationRunner.EnemyStunSeconds);
        }

        private bool TryPositionEnemyPanel(int index, EnemyPanel panel)
        {
            Vector3 core = runner.GetEnemyModel(index).position;
            Vector3 viewport = viewCamera.WorldToViewportPoint(core);
            if (viewport.z < viewCamera.nearClipPlane || viewport.z > viewCamera.farClipPlane)
                return false;

            var rect = panel.Background.rectTransform;
            Vector2 size = rect.sizeDelta;
            Rect bounds = hudRect.rect;
            Vector2 position = Vector2.Scale(new Vector2(viewport.x - 0.5f, viewport.y - 0.5f), bounds.size);
            position.x = Mathf.Clamp(position.x, bounds.xMin + size.x * 0.5f, bounds.xMax - size.x * 0.5f);
            position.y = Mathf.Clamp(position.y + 32f, bounds.yMin, bounds.yMax - size.y);
            var candidate = new Rect(position.x - size.x * 0.5f, position.y, size.x, size.y);
            for (int attempt = 0; attempt < enemyPanels.Length; attempt++)
            {
                float nextY = candidate.y;
                foreach (var other in enemyPanels)
                    if (other.PlacedBounds.Overlaps(candidate))
                        nextY = Mathf.Max(nextY, other.PlacedBounds.yMax + 3f);
                if (nextY == candidate.y)
                {
                    panel.PlacedBounds = candidate;
                    rect.anchoredPosition = new Vector2(position.x, candidate.y);
                    return true;
                }
                candidate.y = nextY;
                if (candidate.yMax > bounds.yMax)
                    return false;
            }
            return false;
        }

        private static Image CreateMeter(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
        {
            var background = CreateImage(name, parent, position, size, DepletedColor).rectTransform;
            var fill = CreateImage("Fill", background, Vector2.zero, Vector2.zero, color);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            return fill;
        }

        private static void SetFill(Image fill, float value)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        private static void CreateSegments(RectTransform parent, Image[] segments, Vector2 position, float width,
            float height)
        {
            const float gap = 3f;
            float segmentWidth = (width - gap * (segments.Length - 1)) / segments.Length;
            for (int index = 0; index < segments.Length; index++)
                segments[index] = CreateImage("Health segment", parent,
                    position + Vector2.right * index * (segmentWidth + gap), new Vector2(segmentWidth, height),
                    DepletedColor);
        }

        private static Text CreateLabel(string name, RectTransform parent, Font font, int size, Vector2 position,
            Vector2 dimensions)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            Place(label.rectTransform, parent, position, dimensions);
            return label;
        }

        private static Image CreateImage(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, parent, position, size);
            return image;
        }

        private static void SetLabel(Text label, string value)
        {
            if (label.text != value)
                label.text = value;
        }

        private static void RenderHealth(Image[] segments, int health, Color color)
        {
            for (int index = 0; index < segments.Length; index++)
                segments[index].color = index < health ? color : DepletedColor;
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