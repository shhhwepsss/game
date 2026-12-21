using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(100)]
    public sealed class TargetLockView : MonoBehaviour
    {
        private static readonly Color MarkerColor = new Color(0.25f, 0.84f, 1f);
        private FighterSimulationRunner runner;
        private Camera viewCamera;
        private RectTransform overlay;
        private RectTransform marker;
        private RectTransform brackets;
        private RectTransform caption;
        private Text label;
        private int displayedIndex = -1;

        internal void Initialize(FighterSimulationRunner simulation, Camera camera)
        {
            runner = simulation;
            viewCamera = camera;

            var hud = new GameObject("Target lock", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(hud, gameObject.scene);
            overlay = hud.GetComponent<RectTransform>();
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            marker = CreateRect("Marker", overlay, Vector2.zero, Vector2.zero);
            brackets = CreateRect("Brackets", marker, Vector2.zero, Vector2.zero);
            for (int horizontalSide = -1; horizontalSide <= 1; horizontalSide += 2)
            {
                for (int verticalSide = -1; verticalSide <= 1; verticalSide += 2)
                {
                    CreateStroke(brackets, new Vector2(horizontalSide * 17f, verticalSide * 24f),
                        new Vector2(16f, 3f));
                    CreateStroke(brackets, new Vector2(horizontalSide * 24f, verticalSide * 17f),
                        new Vector2(3f, 16f));
                }
            }

            caption = CreateRect("Target label", marker, new Vector2(0f, -31f), new Vector2(104f, 20f));
            var background = caption.gameObject.AddComponent<Image>();
            background.color = new Color(0.025f, 0.045f, 0.075f, 0.92f);
            background.raycastTarget = false;
            label = CreateRect("Text", caption, Vector2.zero, caption.sizeDelta).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 13;
            label.fontStyle = FontStyle.Bold;
            label.color = MarkerColor;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            marker.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (overlay == null)
                return;

            var target = runner == null ? null : runner.LockedTarget;
            int index = runner == null ? -1 : runner.LockedTargetIndex;
            bool showMarker = target != null && index >= 0 && runner.enabled && viewCamera != null;
            marker.gameObject.SetActive(showMarker);
            if (!showMarker)
                return;

            if (displayedIndex != index)
            {
                displayedIndex = index;
                label.text = target.name;
            }

            Vector3 projected = viewCamera.WorldToViewportPoint(target.position);
            Vector2 position = Vector2.Scale(new Vector2(projected.x - 0.5f, projected.y - 0.5f),
                overlay.rect.size);
            bool offscreen = projected.z < viewCamera.nearClipPlane || projected.x < 0f || projected.x > 1f
                || projected.y < 0f || projected.y > 1f;
            if (projected.z < 0f)
                position = -position;
            caption.gameObject.SetActive(offscreen);
            Vector2 bounds = Vector2.Max(overlay.rect.size * 0.5f - new Vector2(62f, 57f), Vector2.one);
            marker.anchoredPosition = offscreen ? Vector2.Max(-bounds, Vector2.Min(bounds, position)) : position;
        }

        private void OnDisable()
        {
            if (marker != null)
                marker.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (overlay != null)
                Destroy(overlay.gameObject);
        }

        private static RectTransform CreateStroke(Transform parent, Vector2 position, Vector2 size)
        {
            var rect = CreateRect("Stroke", parent, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = MarkerColor;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
