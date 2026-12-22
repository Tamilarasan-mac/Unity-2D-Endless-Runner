using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Everything the scene builder needs to wire <see cref="UIManager"/>.
    /// </summary>
    public sealed class UIResult
    {
        public Canvas canvas;

        public UIScreen mainMenuScreen;
        public UIScreen hudScreen;
        public UIScreen pauseScreen;
        public UIScreen gameOverScreen;
        public UIScreen settingsScreen;

        public HUDView hudView;
        public SettingsView settingsView;

        public Button pauseButton;
        public Button playButton;
        public Button menuSettingsButton;
        public Button resumeButton;
        public Button pauseRestartButton;
        public Button pauseSettingsButton;
        public Button pauseMainMenuButton;
        public Button gameOverRestartButton;
        public Button gameOverMainMenuButton;
        public Button settingsCloseButton;

        public Text menuHighScoreText;
        public Text menuTotalCoinsText;
        public Text pauseScoreText;
        public Text gameOverScoreText;
        public Text gameOverCoinsText;
        public Text gameOverBestText;

        public GameObject newBestBadge;
        public GameObject touchControlsRoot;
    }

    /// <summary>
    /// Builds the complete Canvas hierarchy (Main Menu, HUD, Touch Controls, Pause,
    /// Game Over and Settings) from code using legacy UGUI Text and sliced sprites.
    /// The layout targets a 1920x1080 reference resolution and scales with the
    /// screen; the SafeArea root keeps everything clear of notches on phones.
    /// </summary>
    public static class UIBuilder
    {
        // ------------------------------------------------------------ Palette

        private static readonly Color PanelColor = new Color(0.105f, 0.09f, 0.25f, 0.95f);
        private static readonly Color HudChipColor = new Color(0.09f, 0.08f, 0.22f, 0.82f);
        private static readonly Color InsetColor = new Color(0.055f, 0.045f, 0.15f, 0.65f);
        private static readonly Color Cream = new Color(1f, 0.96f, 0.86f, 1f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.27f, 1f);
        private static readonly Color Sky = new Color(0.58f, 0.86f, 1f, 1f);
        private static readonly Color DimText = new Color(0.66f, 0.63f, 0.84f, 1f);
        private static readonly Color DarkText = new Color(0.1f, 0.08f, 0.22f, 1f);
        private static readonly Color GreenButton = new Color(0.31f, 0.78f, 0.42f, 1f);
        private static readonly Color BlueButton = new Color(0.27f, 0.48f, 0.9f, 1f);
        private static readonly Color PurpleButton = new Color(0.5f, 0.34f, 0.68f, 1f);
        private static readonly Color PauseButtonColor = new Color(0.24f, 0.24f, 0.42f, 0.95f);
        private static readonly Color GameOverTitle = new Color(1f, 0.52f, 0.46f, 1f);
        private static readonly Color DangerButton = new Color(0.68f, 0.34f, 0.44f, 1f);

        // ----------------------------------------------------------- Anchors

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
        private static readonly Vector2 MiddleRight = new Vector2(1f, 0.5f);

        // ------------------------------------------------------- Build assets

        private static Font _font;
        private static Sprite _panelSprite;
        private static Sprite _buttonSprite;
        private static Sprite _coinIcon;
        private static Sprite _pauseIcon;
        private static Sprite _playIcon;
        private static Sprite _homeIcon;
        private static Sprite _restartIcon;
        private static Sprite _jumpIcon;

        /// <summary>Creates the Canvas, EventSystem and every screen.</summary>
        public static UIResult Build()
        {
            LoadResources();

            UIResult result = new UIResult();

            // --- Canvas ---------------------------------------------------------
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            result.canvas = canvas;

            // --- EventSystem (new Input System UI module) -----------------------
            // The module is left unassigned: on enable it automatically installs
            // DefaultInputActions (UI/Point, Click, Submit, Cancel, Navigate...).
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.transform.SetParent(canvasGo.transform.parent, false);
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            // --- Safe area ------------------------------------------------------
            RectTransform safeArea = Stretch(NewRect("SafeArea", canvasGo.transform));
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            // Screens are added in draw order (later siblings draw on top).
            BuildMainMenu(safeArea, result);
            BuildHud(safeArea, result);
            BuildTouchControls(safeArea, result);
            BuildPause(safeArea, result);
            BuildGameOver(safeArea, result);
            BuildSettings(safeArea, result);

            return result;
        }

        private static void LoadResources()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
            {
                Debug.LogError("[EndlessRunner] Built-in font 'LegacyRuntime.ttf' not found.");
            }

            _panelSprite = RequireSprite(SetupPaths.PanelPath);
            _buttonSprite = RequireSprite(SetupPaths.ButtonPath);
            _coinIcon = RequireSprite(SetupPaths.CoinIconPath);
            _pauseIcon = RequireSprite(SetupPaths.PauseIconPath);
            _playIcon = RequireSprite(SetupPaths.PlayIconPath);
            _homeIcon = RequireSprite(SetupPaths.HomeIconPath);
            _restartIcon = RequireSprite(SetupPaths.RestartIconPath);
            _jumpIcon = RequireSprite(SetupPaths.JumpIconPath);
        }

        private static Sprite RequireSprite(string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogError($"[EndlessRunner] UI sprite missing: {assetPath}");
            }
            return sprite;
        }

        // ----------------------------------------------------------- Main Menu

        private static void BuildMainMenu(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("MainMenuScreen", safeArea));
            CreateDim(root, 0.2f);

            RectTransform panel = CreatePanel(root, "Panel", Vector2.zero, new Vector2(860f, 820f), PanelColor);

            CreateText(panel, "Title", "ENDLESS RUNNER", 82, Cream, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 288f), new Vector2(820f, 110f), true);
            CreateText(panel, "Subtitle", "RUN  •  JUMP  •  SURVIVE", 28, Gold, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 216f), new Vector2(760f, 44f));

            // Decorative divider bar.
            Image divider = CreateImage(panel, "Divider", _panelSprite, Gold, Center, Center, new Vector2(0f, 178f), new Vector2(380f, 8f), true);
            divider.raycastTarget = false;

            result.playButton = CreateButton(panel, "PlayButton", "PLAY", GreenButton, _playIcon,
                new Vector2(0f, 76f), new Vector2(440f, 116f), 46, DarkText);

            result.menuSettingsButton = CreateButton(panel, "SettingsButton", "SETTINGS", BlueButton, null,
                new Vector2(0f, -58f), new Vector2(380f, 92f), 34, Cream);

            // Best score pill.
            RectTransform bestPill = CreatePill(panel, "BestPill", new Vector2(0f, -174f), new Vector2(560f, 76f));
            CreateText(bestPill, "Label", "BEST", 26, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                Center, Center, new Vector2(-170f, 0f), new Vector2(160f, 50f));
            result.menuHighScoreText = CreateText(bestPill, "Value", "0", 44, Cream, TextAnchor.MiddleRight, FontStyle.Bold,
                Center, Center, new Vector2(140f, 0f), new Vector2(260f, 58f));

            // Total coins pill.
            RectTransform coinsPill = CreatePill(panel, "CoinsPill", new Vector2(0f, -260f), new Vector2(560f, 76f));
            CreateText(coinsPill, "Label", "TOTAL COINS", 26, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                Center, Center, new Vector2(-154f, 0f), new Vector2(220f, 50f));
            result.menuTotalCoinsText = CreateText(coinsPill, "Value", "0", 44, Cream, TextAnchor.MiddleRight, FontStyle.Bold,
                Center, Center, new Vector2(150f, 0f), new Vector2(220f, 58f));

            CreateText(panel, "Footer", "SPACE / TAP to jump   •   ESC / P to pause", 23, DimText, TextAnchor.MiddleCenter, FontStyle.Normal,
                Center, Center, new Vector2(0f, -350f), new Vector2(760f, 40f));

            result.mainMenuScreen = SetupScreen(root, 1f, panel, 0.94f, 0.2f);
        }

        // ------------------------------------------------------------------ HUD

        private static void BuildHud(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("HUDScreen", safeArea));

            // --- Score chip (top-left) ------------------------------------------
            RectTransform scoreChip = CreateChip(root, "ScoreChip", TopLeft, TopLeft, new Vector2(34f, -26f), new Vector2(380f, 126f));
            CreateText(scoreChip, "Label", "SCORE", 24, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                TopLeft, TopLeft, new Vector2(24f, -12f), new Vector2(200f, 34f));
            Text distanceText = CreateText(scoreChip, "Distance", "0 m", 26, Sky, TextAnchor.MiddleRight, FontStyle.Bold,
                TopRight, TopRight, new Vector2(-22f, -12f), new Vector2(160f, 34f));
            Text scoreText = CreateText(scoreChip, "Score", "0", 58, Cream, TextAnchor.MiddleLeft, FontStyle.Bold,
                BottomLeft, BottomLeft, new Vector2(24f, 12f), new Vector2(330f, 70f));

            // --- Best chip (top-right, left of the pause button) ----------------
            RectTransform bestChip = CreateChip(root, "BestChip", TopRight, TopRight, new Vector2(-162f, -26f), new Vector2(250f, 108f));
            CreateText(bestChip, "Label", "BEST", 22, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                TopLeft, TopLeft, new Vector2(22f, -10f), new Vector2(200f, 32f));
            Text highScoreText = CreateText(bestChip, "Value", "0", 40, Cream, TextAnchor.MiddleLeft, FontStyle.Bold,
                TopLeft, TopLeft, new Vector2(22f, -44f), new Vector2(210f, 52f));

            // --- Coin chip -------------------------------------------------------
            RectTransform coinChip = CreateChip(root, "CoinChip", TopRight, TopRight, new Vector2(-426f, -26f), new Vector2(240f, 108f));
            CreateImage(coinChip, "CoinIcon", _coinIcon, Color.white, MiddleLeft, MiddleLeft, new Vector2(18f, 0f), new Vector2(58f, 58f));
            Text coinsText = CreateText(coinChip, "Coins", "0", 44, Cream, TextAnchor.MiddleLeft, FontStyle.Bold,
                MiddleLeft, MiddleLeft, new Vector2(90f, 0f), new Vector2(140f, 60f));

            // --- Pause button ----------------------------------------------------
            result.pauseButton = CreateIconButton(root, "PauseButton", PauseButtonColor, _pauseIcon,
                TopRight, TopRight, new Vector2(-34f, -26f), new Vector2(112f, 112f), 54f);

            HUDView hudView = root.gameObject.AddComponent<HUDView>();
            SerializedHelper.SetMany(hudView,
                ("scoreText", scoreText),
                ("distanceText", distanceText),
                ("coinsText", coinsText),
                ("highScoreText", highScoreText));
            result.hudView = hudView;

            // The HUD fades/scales as a whole, starting hidden.
            result.hudScreen = SetupScreen(root, 0f, root, 0.96f, 0.16f);
        }

        // ------------------------------------------------------- Touch controls

        private static void BuildTouchControls(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("TouchControls", safeArea));

            // Big, thumb-friendly jump button in the bottom-right corner. It uses the
            // JumpButton pointer-down handler for instant response (not Button.onClick).
            RectTransform jumpRt = Place(NewRect("JumpButton", root), BottomRight, BottomRight, new Vector2(-58f, 48f), new Vector2(196f, 196f));
            Image jumpImage = jumpRt.gameObject.AddComponent<Image>();
            jumpImage.sprite = _buttonSprite;
            jumpImage.type = Image.Type.Sliced;
            jumpImage.color = new Color(1f, 0.82f, 0.27f, 0.88f);
            jumpImage.raycastTarget = true;
            jumpRt.gameObject.AddComponent<ButtonPunch>();
            jumpRt.gameObject.AddComponent<JumpButton>();

            CreateImage(jumpRt, "Icon", _jumpIcon, DarkText, Center, Center, new Vector2(0f, 24f), new Vector2(76f, 76f));
            CreateText(jumpRt, "Label", "JUMP", 28, DarkText, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, -48f), new Vector2(170f, 40f));

            result.touchControlsRoot = root.gameObject;
        }

        // ---------------------------------------------------------------- Pause

        private static void BuildPause(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("PauseScreen", safeArea));
            CreateDim(root, 0.62f);

            RectTransform panel = CreatePanel(root, "Panel", Vector2.zero, new Vector2(740f, 800f), PanelColor);

            CreateText(panel, "Title", "PAUSED", 74, Cream, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 300f), new Vector2(620f, 100f), true);

            result.pauseScoreText = CreateText(panel, "Score", "SCORE  0", 34, Sky, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 212f), new Vector2(520f, 50f));

            result.resumeButton = CreateButton(panel, "ResumeButton", "RESUME", GreenButton, _playIcon,
                new Vector2(0f, 96f), new Vector2(450f, 102f), 38, DarkText);
            result.pauseRestartButton = CreateButton(panel, "RestartButton", "RESTART", BlueButton, _restartIcon,
                new Vector2(0f, -20f), new Vector2(450f, 102f), 38, Cream);
            result.pauseSettingsButton = CreateButton(panel, "SettingsButton", "SETTINGS", PurpleButton, null,
                new Vector2(0f, -128f), new Vector2(450f, 96f), 34, Cream);
            result.pauseMainMenuButton = CreateButton(panel, "MainMenuButton", "MAIN MENU", DangerButton, _homeIcon,
                new Vector2(0f, -236f), new Vector2(450f, 96f), 34, Cream);

            result.pauseScreen = SetupScreen(root, 0f, panel, 0.94f, 0.18f);
        }

        // ------------------------------------------------------------ Game Over

        private static void BuildGameOver(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("GameOverScreen", safeArea));
            CreateDim(root, 0.66f);

            RectTransform panel = CreatePanel(root, "Panel", Vector2.zero, new Vector2(780f, 840f), PanelColor);

            CreateText(panel, "Title", "GAME OVER", 76, GameOverTitle, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 342f), new Vector2(680f, 96f), true);

            // New-best badge (activated by UIManager only when the run set a record).
            RectTransform badge = Place(NewRect("NewBestBadge", panel), Center, Center, new Vector2(0f, 264f), new Vector2(292f, 60f));
            Image badgeImage = badge.gameObject.AddComponent<Image>();
            badgeImage.sprite = _panelSprite;
            badgeImage.type = Image.Type.Sliced;
            badgeImage.color = Gold;
            badgeImage.raycastTarget = false;
            CreateText(badge, "Label", "NEW BEST!", 30, DarkText, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 1f), new Vector2(270f, 50f));
            badge.gameObject.SetActive(false);
            result.newBestBadge = badge.gameObject;

            // Stats box.
            RectTransform stats = CreatePanel(panel, "Stats", new Vector2(0f, 108f), new Vector2(660f, 236f), InsetColor);

            result.gameOverScoreText = CreateStatRow(stats, "FinalScoreRow", "FINAL SCORE", 70f, Cream);
            result.gameOverCoinsText = CreateStatRow(stats, "CoinsRow", "COINS", 0f, Cream);
            result.gameOverBestText = CreateStatRow(stats, "BestScoreRow", "BEST SCORE", -70f, Gold);

            result.gameOverRestartButton = CreateButton(panel, "RestartButton", "RESTART", GreenButton, _restartIcon,
                new Vector2(0f, -78f), new Vector2(460f, 102f), 40, DarkText);
            result.gameOverMainMenuButton = CreateButton(panel, "MainMenuButton", "MAIN MENU", BlueButton, _homeIcon,
                new Vector2(0f, -194f), new Vector2(460f, 96f), 36, Cream);

            CreateText(panel, "Tip", "TIP: TAP AGAIN IN MID-AIR FOR A DOUBLE JUMP", 22, DimText, TextAnchor.MiddleCenter, FontStyle.Normal,
                Center, Center, new Vector2(0f, -296f), new Vector2(700f, 36f));

            result.gameOverScreen = SetupScreen(root, 0f, panel, 0.94f, 0.2f);
        }

        private static Text CreateStatRow(RectTransform statsBox, string name, string label, float y, Color valueColor)
        {
            RectTransform row = NewRect(name, statsBox);
            row.anchorMin = Center;
            row.anchorMax = Center;
            row.pivot = Center;
            row.anchoredPosition = new Vector2(0f, y);
            row.sizeDelta = new Vector2(600f, 58f);

            CreateText(row, "Label", label, 28, DimText, TextAnchor.MiddleLeft, FontStyle.Bold,
                MiddleLeft, MiddleLeft, new Vector2(12f, 0f), new Vector2(330f, 50f));
            return CreateText(row, "Value", "0", 46, valueColor, TextAnchor.MiddleRight, FontStyle.Bold,
                MiddleRight, MiddleRight, new Vector2(-12f, 0f), new Vector2(260f, 60f));
        }

        // ------------------------------------------------------------- Settings

        private static void BuildSettings(Transform safeArea, UIResult result)
        {
            RectTransform root = Stretch(NewRect("SettingsScreen", safeArea));
            CreateDim(root, 0.68f);

            RectTransform panel = CreatePanel(root, "Panel", Vector2.zero, new Vector2(800f, 720f), PanelColor);

            CreateText(panel, "Title", "SETTINGS", 68, Cream, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(0f, 276f), new Vector2(640f, 92f), true);

            // --- Master row ------------------------------------------------------
            CreateText(panel, "MasterLabel", "MASTER", 34, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                Center, Center, new Vector2(-138f, 204f), new Vector2(320f, 48f));
            Text masterValueText = CreateText(panel, "MasterValue", "100%", 30, Cream, TextAnchor.MiddleRight, FontStyle.Bold,
                Center, Center, new Vector2(240f, 204f), new Vector2(140f, 48f));
            Slider masterSlider = CreateSlider(panel, "MasterSlider", new Vector2(0f, 148f), new Vector2(600f, 56f));
            masterSlider.value = 1f;

            // --- Music row -------------------------------------------------------
            CreateText(panel, "MusicLabel", "MUSIC", 34, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                Center, Center, new Vector2(-138f, 106f), new Vector2(320f, 48f));
            Text musicValueText = CreateText(panel, "MusicValue", "75%", 30, Cream, TextAnchor.MiddleRight, FontStyle.Bold,
                Center, Center, new Vector2(240f, 106f), new Vector2(140f, 48f));
            Slider musicSlider = CreateSlider(panel, "MusicSlider", new Vector2(0f, 50f), new Vector2(600f, 56f));
            musicSlider.value = 0.75f;

            // --- SFX row ---------------------------------------------------------
            CreateText(panel, "SfxLabel", "SOUND FX", 34, Gold, TextAnchor.MiddleLeft, FontStyle.Bold,
                Center, Center, new Vector2(-118f, 8f), new Vector2(360f, 48f));
            Text sfxValueText = CreateText(panel, "SfxValue", "80%", 30, Cream, TextAnchor.MiddleRight, FontStyle.Bold,
                Center, Center, new Vector2(240f, 8f), new Vector2(140f, 48f));
            Slider sfxSlider = CreateSlider(panel, "SfxSlider", new Vector2(0f, -48f), new Vector2(600f, 56f));
            sfxSlider.value = 0.8f;

            CreateText(panel, "Hint", "Volumes are saved automatically.", 22, DimText, TextAnchor.MiddleCenter, FontStyle.Normal,
                Center, Center, new Vector2(0f, -136f), new Vector2(600f, 36f));

            result.settingsCloseButton = CreateButton(panel, "CloseButton", "CLOSE", GreenButton, null,
                new Vector2(0f, -244f), new Vector2(380f, 96f), 36, DarkText);

            SettingsView settingsView = root.gameObject.AddComponent<SettingsView>();
            SerializedHelper.SetMany(settingsView,
                ("masterSlider", masterSlider),
                ("masterValueText", masterValueText),
                ("musicSlider", musicSlider),
                ("musicValueText", musicValueText),
                ("sfxSlider", sfxSlider),
                ("sfxValueText", sfxValueText));
            result.settingsView = settingsView;

            result.settingsScreen = SetupScreen(root, 0f, panel, 0.94f, 0.18f);
        }

        // -------------------------------------------------------------- Helpers

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateDim(Transform parent, float alpha)
        {
            RectTransform rect = Stretch(NewRect("Dim", parent));
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.02f, 0.015f, 0.07f, alpha);
            image.raycastTarget = true;
            return image;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = Place(NewRect(name, parent), Center, Center, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = _panelSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = true;
            return rect;
        }

        private static RectTransform CreatePill(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return CreatePanel(parent, name, position, size, InsetColor);
        }

        private static RectTransform CreateChip(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = Place(NewRect(name, parent), anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = _panelSprite;
            image.type = Image.Type.Sliced;
            image.color = HudChipColor;
            image.raycastTarget = false;
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool sliced = false)
        {
            RectTransform rect = Place(NewRect(name, parent), anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced) image.type = Image.Type.Sliced;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment, FontStyle style, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool shadow = false)
        {
            RectTransform rect = Place(NewRect(name, parent), anchor, pivot, position, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (shadow)
            {
                Shadow textShadow = rect.gameObject.AddComponent<Shadow>();
                textShadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
                textShadow.effectDistance = new Vector2(0f, -4f);
                textShadow.useGraphicAlpha = true;
            }

            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Sprite icon,
            Vector2 position, Vector2 size, int fontSize, Color labelColor)
        {
            RectTransform rect = Place(NewRect(name, parent), Center, Center, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = _buttonSprite;
            image.type = Image.Type.Sliced;
            image.color = background;
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ConfigureButtonColors(button);
            rect.gameObject.AddComponent<ButtonPunch>();

            bool hasIcon = icon != null;
            float labelOffset = hasIcon ? 24f : 0f;
            CreateText(rect, "Label", label, fontSize, labelColor, TextAnchor.MiddleCenter, FontStyle.Bold,
                Center, Center, new Vector2(labelOffset, 0f), new Vector2(size.x - (hasIcon ? 140f : 30f), size.y - 10f));

            if (hasIcon)
            {
                float iconSize = size.y * 0.46f;
                CreateImage(rect, "Icon", icon, labelColor, Center, Center,
                    new Vector2(-size.x * 0.5f + 74f, 1f), new Vector2(iconSize, iconSize));
            }

            return button;
        }

        private static Button CreateIconButton(Transform parent, string name, Color background, Sprite icon,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float iconSize)
        {
            RectTransform rect = Place(NewRect(name, parent), anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = _buttonSprite;
            image.type = Image.Type.Sliced;
            image.color = background;
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ConfigureButtonColors(button);
            rect.gameObject.AddComponent<ButtonPunch>();

            CreateImage(rect, "Icon", icon, Cream, Center, Center, Vector2.zero, new Vector2(iconSize, iconSize));
            return button;
        }

        private static void ConfigureButtonColors(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.93f, 0.93f, 1f);
            colors.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 position, Vector2 size)
        {
            RectTransform root = Place(NewRect(name, parent), Center, Center, position, size);
            Slider slider = root.gameObject.AddComponent<Slider>();

            // Track background.
            RectTransform backgroundRt = NewRect("Background", root);
            backgroundRt.anchorMin = new Vector2(0f, 0.5f);
            backgroundRt.anchorMax = new Vector2(1f, 0.5f);
            backgroundRt.pivot = Center;
            backgroundRt.anchoredPosition = Vector2.zero;
            backgroundRt.sizeDelta = new Vector2(0f, 24f);
            Image backgroundImage = backgroundRt.gameObject.AddComponent<Image>();
            backgroundImage.sprite = _panelSprite;
            backgroundImage.type = Image.Type.Sliced;
            backgroundImage.color = new Color(0.06f, 0.05f, 0.16f, 0.95f);
            backgroundImage.raycastTarget = true;

            // Filled part (driven by the Slider component).
            RectTransform fillArea = NewRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = Center;
            fillArea.anchoredPosition = Vector2.zero;
            fillArea.sizeDelta = new Vector2(0f, 24f);

            RectTransform fill = NewRect("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = _panelSprite;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = Gold;
            fillImage.raycastTarget = false;

            // Handle.
            RectTransform handleArea = Stretch(NewRect("Handle Slide Area", root));
            RectTransform handle = NewRect("Handle", handleArea);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.pivot = Center;
            handle.sizeDelta = new Vector2(46f, 0f);
            handle.anchoredPosition = Vector2.zero;
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = _buttonSprite;
            handleImage.type = Image.Type.Sliced;
            handleImage.color = new Color(1f, 0.95f, 0.86f, 1f);
            handleImage.raycastTarget = true;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 0.5f;
            return slider;
        }

        private static UIScreen SetupScreen(RectTransform root, float initialAlpha, RectTransform scaleTarget, float popScale, float duration)
        {
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = initialAlpha;
            group.interactable = initialAlpha > 0.5f;
            group.blocksRaycasts = initialAlpha > 0.5f;

            UIScreen screen = root.gameObject.AddComponent<UIScreen>();
            SerializedHelper.SetMany(screen,
                ("canvasGroup", group),
                ("scaleTarget", scaleTarget),
                ("popScale", popScale),
                ("duration", duration));
            return screen;
        }
    }
}
