using System;
using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PowerFantasy.Runtime
{
    public sealed class FlightMenuView : MonoBehaviour
    {
        private readonly Color background = new Color(0.025f, 0.045f, 0.075f, 0.88f);
        private readonly Color cardColor = new Color(0.055f, 0.09f, 0.135f, 0.98f);
        private readonly Color accent = new Color(0.12f, 0.72f, 0.9f);
        private Font font;
        private GameObject mainPage;
        private GameObject settingsPage;
        private GameObject resultPage;
        private Text resultHeading;
        private Button rematchButton;
        private Button playButton;
        private Button followButton;
        private Button freeButton;
        private Button easyButton;
        private Button normalButton;
        private Button hardButton;

        internal void Initialize(
            Action play, Action openSettings, Action<bool> selectFollow,
            Action<CombatDifficulty> selectDifficulty, Action back, Action rematch,
            bool wardenDuel, Action switchEncounter)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            var overlay = Panel(transform, "Overlay", background);
            Stretch(overlay.rectTransform);
            string encounterButton = wardenDuel ? "SentinelArena" : "WardenDuel";
            string encounterCaption = wardenDuel ? "Арена дозорных" : "Бой со Стражем";
            mainPage = CreatePage(overlay.transform, "MainPage", wardenDuel ? "СТРАЖ БУРИ" : "ПОЛЁТ", 308f);
            playButton = MakeButton(mainPage.transform, "Play", "Играть", true, play);
            MakeButton(mainPage.transform, "Settings", "Настройки", false, openSettings);
            MakeButton(mainPage.transform, encounterButton, encounterCaption, false, switchEncounter);
            settingsPage = CreatePage(overlay.transform, "SettingsPage", "РЕЖИМ КАМЕРЫ", 558f);
            followButton = MakeButton(settingsPage.transform, "FollowTarget", "Следить за целью", false, () => selectFollow(true));
            freeButton = MakeButton(settingsPage.transform, "FreeCamera", "Свободная камера", false, () => selectFollow(false));
            Label(settingsPage.transform, "Сложность следующего боя", 20, Color.white, 32);
            easyButton = MakeButton(settingsPage.transform, "DifficultyEasy", "Легко", false, () => selectDifficulty(CombatDifficulty.Easy));
            normalButton = MakeButton(settingsPage.transform, "DifficultyNormal", "Нормально", false, () => selectDifficulty(CombatDifficulty.Normal));
            hardButton = MakeButton(settingsPage.transform, "DifficultyHard", "Сложно", false, () => selectDifficulty(CombatDifficulty.Hard));
            MakeButton(settingsPage.transform, "Back", "Назад", false, back);
            resultPage = CreatePage(overlay.transform, "ResultPage", "", 244f);
            resultHeading = resultPage.GetComponentInChildren<Text>();
            rematchButton = MakeButton(resultPage.transform, "Rematch", "Реванш", true, rematch);
            MakeButton(resultPage.transform, encounterButton, encounterCaption, false, switchEncounter);
        }

        internal void ShowMain()
        {
            gameObject.SetActive(true);
            mainPage.SetActive(true);
            settingsPage.SetActive(false);
            resultPage.SetActive(false);
            Select(playButton);
        }

        internal void ShowSettings(bool follow, CombatDifficulty difficulty)
        {
            mainPage.SetActive(false);
            settingsPage.SetActive(true);
            UpdateSettings(follow, difficulty);
            Select(follow ? followButton : freeButton);
        }

        internal void UpdateSettings(bool follow, CombatDifficulty difficulty)
        {
            SetSelected(followButton, follow);
            SetSelected(freeButton, !follow);
            SetSelected(easyButton, difficulty == CombatDifficulty.Easy);
            SetSelected(normalButton, difficulty == CombatDifficulty.Normal);
            SetSelected(hardButton, difficulty == CombatDifficulty.Hard);
        }

        internal void ShowResult(bool won)
        {
            gameObject.SetActive(true);
            mainPage.SetActive(false);
            settingsPage.SetActive(false);
            resultPage.SetActive(true);
            resultHeading.text = won ? "ПОБЕДА" : "ПОРАЖЕНИЕ";
            Select(rematchButton);
        }

        internal void Hide() => gameObject.SetActive(false);

        private GameObject CreatePage(Transform parent, string name, string heading, float height)
        {
            var panel = Panel(parent, name, cardColor);
            var rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420f, height);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 30, 30);
            layout.spacing = 14;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Label(panel.transform, heading, 26, Color.white, 44);
            return panel.gameObject;
        }

        private Button MakeButton(Transform parent, string name, string caption, bool primary, Action action)
        {
            var panel = Panel(parent, name, primary ? accent : new Color(.1f, .16f, .22f));
            panel.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            button.onClick.AddListener(() => action?.Invoke());
            var colors = button.colors;
            colors.highlightedColor = new Color(.2f, .82f, 1f);
            colors.pressedColor = new Color(.07f, .48f, .65f);
            button.colors = colors;
            var label = Label(panel.transform, caption, 17, primary ? background : Color.white, 54);
            Stretch(label.rectTransform);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private void SetSelected(Button button, bool selected)
        {
            var image = (Image)button.targetGraphic;
            image.color = selected ? accent : new Color(.1f, .16f, .22f);
            button.GetComponentInChildren<Text>().color = selected ? background : Color.white;
        }

        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        private Image Panel(Transform parent, string name, Color color)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            var image = item.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text Label(Transform parent, string value, int size, Color color, float height)
        {
            var item = new GameObject(value, typeof(RectTransform), typeof(Text));
            item.transform.SetParent(parent, false);
            var label = item.GetComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            item.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
