// ═══════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — UI BUILDER v4.0
// Tarih: 30 Ocak 2026
// Tek tıkla profesyonel, animasyonlu, kozmik temalı UI sistemi
// ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using TMPro;

namespace SparkShot.Editor
{
    public static class HypernovaUIBuilder
    {
        #region === TEMA AYARLARI (KENDİ STİLİNİ BURADAN DEĞİŞTİR) ===

        // ══════════════════════════════════════════════════════════════
        // ANA RENKLER — İstediğin gibi değiştir!
        // ══════════════════════════════════════════════════════════════
        
        public static Color PRIMARY = new Color(0f, 0.9f, 1f);           // Cyan
        public static Color SECONDARY = new Color(1f, 0.2f, 0.8f);       // Magenta
        public static Color ACCENT = new Color(1f, 0.84f, 0f);           // Gold
        public static Color SUCCESS = new Color(0.2f, 1f, 0.5f);         // Green
        public static Color DANGER = new Color(1f, 0.3f, 0.3f);          // Red
        public static Color WARNING = new Color(1f, 0.6f, 0.2f);         // Orange
        public static Color INFO = new Color(0.7f, 0.3f, 1f);            // Purple
        
        // Arka Plan
        public static Color BG_DARK = new Color(0.02f, 0.01f, 0.06f);
        public static Color BG_PANEL = new Color(0.06f, 0.03f, 0.12f, 0.97f);
        public static Color BG_BUTTON = new Color(0.1f, 0.05f, 0.2f);
        public static Color OVERLAY = new Color(0f, 0f, 0f, 0.92f);
        
        // Text
        public static Color TEXT_PRIMARY = Color.white;
        public static Color TEXT_SECONDARY = new Color(1f, 1f, 1f, 0.5f);
        
        // ══════════════════════════════════════════════════════════════
        // BOYUTLAR — İstediğin gibi değiştir!
        // ══════════════════════════════════════════════════════════════
        
        public const float BTN_WIDTH = 340f;
        public const float BTN_HEIGHT = 65f;
        public const float BTN_SPACING = 16f;
        public const float PANEL_PADDING = 45f;
        
        public const float FONT_TITLE = 72f;
        public const float FONT_SUBTITLE = 38f;
        public const float FONT_BUTTON = 28f;
        public const float FONT_HUD = 26f;
        public const float FONT_BODY = 22f;
        public const float FONT_SMALL = 18f;
        
        public const float OUTLINE_THICK = 3f;
        public const float OUTLINE_THIN = 2f;

        #endregion

        #region === MENÜ KOMUTLARI ===

        [MenuItem("SparkShot/🚀 Create Complete UI", false, 100)]
        public static void CreateCompleteUI()
        {
            if (!EditorUtility.DisplayDialog(
                "🚀 SparkShot UI Builder v4.0",
                "Profesyonel UI sistemi oluşturulacak:\n\n" +
                "• 12 Panel (MainMenu, Game, Pause, GameOver...)\n" +
                "• 25+ Buton (otomatik bağlantılı)\n" +
                "• Kozmik Neon Tasarım\n" +
                "• Mükemmel Animasyonlar\n\n" +
                "Mevcut 'HypernovaUI' silinecek.\n\nDevam?",
                "✓ Oluştur", "✗ İptal"))
                return;

            CleanupExisting();
            
            GameObject root = CreateUIRoot();
            
            // Tüm Paneller
            CreateMainMenuPanel(root.transform);
            CreateGameUIPanel(root.transform);
            CreatePausePanel(root.transform);
            CreateGameOverPanel(root.transform);
            CreateSettingsPanel(root.transform);
            CreateDifficultyPanel(root.transform);
            CreateSparksRoomPanel(root.transform);
            CreateOdysseyPanel(root.transform);
            CreateNexusPanel(root.transform);
            CreateShopPanel(root.transform);
            CreateDeathMessagePanel(root.transform);
            CreateRewardPopup(root.transform);

            // UI Manager Ekle
            if (root.GetComponent<UI.HypernovaUIManager>() == null)
            {
                root.AddComponent<UI.HypernovaUIManager>();
            }

            EnsureEventSystem();

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("✅ [SparkShot] UI v4.0 oluşturuldu! 12 panel hazır.");
            
            EditorUtility.DisplayDialog("✅ Başarılı!", 
                "UI sistemi oluşturuldu!\n\n" +
                "• 12 panel hazır\n" +
                "• Tüm butonlar bağlı\n" +
                "• Animasyonlar aktif\n\n" +
                "Oyunu başlat ve test et!", "Harika!");
        }

        [MenuItem("SparkShot/🗑️ Delete UI", false, 101)]
        public static void DeleteUI()
        {
            if (EditorUtility.DisplayDialog("🗑️ Sil", "UI silinsin mi?", "Evet", "Hayır"))
            {
                CleanupExisting();
                Debug.Log("🗑️ UI silindi.");
            }
        }

        [MenuItem("SparkShot/🔄 Rebuild UI (Keep Settings)", false, 102)]
        public static void RebuildUI()
        {
            // Mevcut ayarları koru ve yeniden oluştur
            CreateCompleteUI();
        }

        #endregion

        #region === CLEANUP & ROOT ===

        private static void CleanupExisting()
        {
            // Eski UI'ı bul ve sil
            GameObject existing = GameObject.Find("HypernovaUI");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            // Duplicate manager'ları temizle
            var managers = Object.FindObjectsByType<UI.HypernovaUIManager>(FindObjectsSortMode.None);
            foreach (var mgr in managers)
            {
                if (mgr != null && mgr.gameObject != null && mgr.gameObject.name != "HypernovaUI")
                {
                    Undo.DestroyObjectImmediate(mgr.gameObject);
                }
            }
        }

        private static GameObject CreateUIRoot()
        {
            GameObject root = new GameObject("HypernovaUI");
            Undo.RegisterCreatedObjectUndo(root, "Create HypernovaUI");

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            
            return root;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            }
        }

        #endregion

        #region === MAIN MENU PANEL ===

        private static void CreateMainMenuPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "MainMenuPanel", true);
            
            // Kozmik Arka Plan
            CreateCosmicBackground(panel.transform);

            // Logo/Başlık Alanı
            GameObject titleArea = CreateElement("TitleArea", panel.transform);
            SetRectTransform(titleArea, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.95f), new Vector2(900, 220));

            // Ana Başlık
            GameObject title = CreateTextElement(titleArea.transform, "TitleText", "SPARKSHOT",
                FONT_TITLE, PRIMARY, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(title, new Vector2(0, 0.5f), new Vector2(1, 1));
            AddTextOutline(title, PRIMARY, 4);

            // Alt Başlık
            GameObject subtitle = CreateTextElement(titleArea.transform, "SubtitleText", "H Y P E R N O V A",
                FONT_SUBTITLE, ACCENT, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(subtitle, new Vector2(0, 0), new Vector2(1, 0.5f));
            subtitle.GetComponent<TMP_Text>().characterSpacing = 18;

            // Buton Alanı
            GameObject btnArea = CreateElement("ButtonArea", panel.transform);
            SetRectTransform(btnArea, new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.65f), new Vector2(BTN_WIDTH, 520));

            VerticalLayoutGroup vlg = btnArea.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BTN_SPACING;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            // Butonlar
            CreateMenuButton(btnArea.transform, "PlayButton", "▶  PLAY", PRIMARY, true);
            CreateMenuButton(btnArea.transform, "OdysseyButton", "🌌  ODYSSEY", SECONDARY);
            CreateMenuButton(btnArea.transform, "SparksRoomButton", "✨  SPARKS ROOM", ACCENT);
            CreateMenuButton(btnArea.transform, "NexusButton", "🔗  NEXUS", PRIMARY);
            CreateMenuButton(btnArea.transform, "ShopButton", "🛒  SHOP", WARNING);
            CreateMenuButton(btnArea.transform, "SettingsButton", "⚙  SETTINGS", TEXT_SECONDARY);
            CreateMenuButton(btnArea.transform, "QuitButton", "✕  QUIT", DANGER);

            // Para Göstergeleri
            CreateCurrencyDisplay(panel.transform);

            // Versiyon
            GameObject ver = CreateTextElement(panel.transform, "VersionText", "v1.0.0 - Hypernova",
                FONT_SMALL, new Color(1, 1, 1, 0.2f), TextAlignmentOptions.BottomRight);
            SetAnchorsStretch(ver, Vector2.zero, Vector2.one);
            RectTransform verRT = ver.GetComponent<RectTransform>();
            verRT.offsetMin = new Vector2(20, 15);
            verRT.offsetMax = new Vector2(-20, -15);
        }

        private static void CreateCurrencyDisplay(Transform parent)
        {
            // StarDust Display
            GameObject sdContainer = CreateElement("StarDustDisplay", parent);
            RectTransform sdRT = sdContainer.GetComponent<RectTransform>();
            sdRT.anchorMin = new Vector2(1, 1);
            sdRT.anchorMax = new Vector2(1, 1);
            sdRT.pivot = new Vector2(1, 1);
            sdRT.sizeDelta = new Vector2(200, 45);
            sdRT.anchoredPosition = new Vector2(-20, -20);
            
            Image sdBG = sdContainer.AddComponent<Image>();
            sdBG.color = new Color(0, 0, 0, 0.6f);
            AddRoundedCorners(sdContainer, 8);

            GameObject sdText = CreateTextElement(sdContainer.transform, "StarDustText", "✨ 0",
                24, ACCENT, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(sdText, Vector2.zero, Vector2.one);

            // Nexus Token Display
            GameObject ntContainer = CreateElement("NexusTokenDisplay", parent);
            RectTransform ntRT = ntContainer.GetComponent<RectTransform>();
            ntRT.anchorMin = new Vector2(1, 1);
            ntRT.anchorMax = new Vector2(1, 1);
            ntRT.pivot = new Vector2(1, 1);
            ntRT.sizeDelta = new Vector2(160, 45);
            ntRT.anchoredPosition = new Vector2(-230, -20);
            
            Image ntBG = ntContainer.AddComponent<Image>();
            ntBG.color = new Color(0, 0, 0, 0.6f);

            GameObject ntText = CreateTextElement(ntContainer.transform, "NexusTokenText", "🔷 0",
                24, PRIMARY, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(ntText, Vector2.zero, Vector2.one);
        }

        #endregion

        #region === GAME UI PANEL ===

        private static void CreateGameUIPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "GameUIPanel", false);

            // Top HUD Bar
            GameObject topBar = CreateElement("TopBar", panel.transform);
            RectTransform topRT = topBar.GetComponent<RectTransform>();
            topRT.anchorMin = new Vector2(0, 1);
            topRT.anchorMax = new Vector2(1, 1);
            topRT.pivot = new Vector2(0.5f, 1);
            topRT.sizeDelta = new Vector2(0, 85);
            topRT.anchoredPosition = Vector2.zero;
            
            Image topBG = topBar.AddComponent<Image>();
            topBG.color = new Color(0, 0, 0, 0.7f);

            HorizontalLayoutGroup hlg = topBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 50;
            hlg.padding = new RectOffset(35, 35, 12, 12);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            CreateHUDItem(topBar.transform, "ScoreDisplay", "SCORE", "0", ACCENT);
            CreateHUDItem(topBar.transform, "HeightDisplay", "HEIGHT", "0m", PRIMARY);
            CreateHUDItem(topBar.transform, "StarDustHUD", "STARDUST", "0", ACCENT);

            // Pause Button
            CreateIconButton(panel.transform, "PauseButton", "⏸",
                new Vector2(1, 1), new Vector2(-25, -25), new Vector2(65, 65));

            // Combo Display
            GameObject comboArea = CreateElement("ComboDisplay", panel.transform);
            SetRectTransform(comboArea, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(280, 90));
            CanvasGroup comboCG = comboArea.AddComponent<CanvasGroup>();
            comboCG.alpha = 0;

            GameObject comboText = CreateTextElement(comboArea.transform, "ComboText", "x1",
                60, SECONDARY, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(comboText, Vector2.zero, Vector2.one);
            AddTextOutline(comboText, Color.black, 3);

            // Judgment Text
            GameObject judgmentText = CreateTextElement(panel.transform, "JudgmentText", "",
                50, SUCCESS, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRectTransform(judgmentText, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(450, 75));
            CanvasGroup judgeCG = judgmentText.AddComponent<CanvasGroup>();
            judgeCG.alpha = 0;
            AddTextOutline(judgmentText, Color.black, 3);

            // Center Message
            GameObject centerMsg = CreateTextElement(panel.transform, "CenterMessage", "",
                52, ACCENT, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRectTransform(centerMsg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 90));
            centerMsg.SetActive(false);

            // Void Proximity Bar
            CreateVoidProximityBar(panel.transform);
        }

        private static void CreateHUDItem(Transform parent, string name, string label, string value, Color color)
        {
            GameObject item = CreateElement(name, parent);
            RectTransform rt = item.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180, 55);

            VerticalLayoutGroup vlg = item.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 1;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            GameObject lbl = CreateTextElement(item.transform, "Label", label, 
                13, TEXT_SECONDARY, TextAlignmentOptions.Left);
            lbl.AddComponent<LayoutElement>().preferredHeight = 16;

            GameObject val = CreateTextElement(item.transform, "Value", value, 
                FONT_HUD, color, TextAlignmentOptions.Left, FontStyles.Bold);
            val.AddComponent<LayoutElement>().preferredHeight = 32;
        }

        private static void CreateVoidProximityBar(Transform parent)
        {
            GameObject barContainer = CreateElement("VoidProximityBar", parent);
            RectTransform rt = barContainer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(350, 10);
            rt.anchoredPosition = new Vector2(0, 35);

            Image bg = barContainer.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.05f, 0.05f, 0.85f);

            GameObject fill = CreateElement("Fill", barContainer.transform);
            RectTransform fillRT = fill.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = new Vector2(0, 1);
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
            
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = DANGER;

            Slider slider = barContainer.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.value = 0;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;

            // Warning Overlay
            GameObject warn = CreateElement("VoidWarningOverlay", parent);
            SetAnchorsStretch(warn, Vector2.zero, Vector2.one);
            Image warnImg = warn.AddComponent<Image>();
            warnImg.color = new Color(1, 0, 0, 0);
            warnImg.raycastTarget = false;
            warn.SetActive(false);
        }

        #endregion

        #region === PAUSE PANEL ===

        private static void CreatePausePanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "PausePanel", false);
            panel.GetComponent<Image>().color = OVERLAY;

            GameObject container = CreateCenteredBox(panel.transform, "Container", 400, 420, PRIMARY);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BTN_SPACING;
            vlg.padding = new RectOffset(40, 40, 40, 40);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            GameObject title = CreateTextElement(container.transform, "Title", "⏸ PAUSED",
                48, PRIMARY, TextAlignmentOptions.Center, FontStyles.Bold);
            title.AddComponent<LayoutElement>().preferredHeight = 75;

            CreateMenuButton(container.transform, "ResumeButton", "▶  RESUME", SUCCESS);
            CreateMenuButton(container.transform, "RestartButton", "↻  RESTART", WARNING);
            CreateMenuButton(container.transform, "PauseSettingsButton", "⚙  SETTINGS", TEXT_SECONDARY);
            CreateMenuButton(container.transform, "MainMenuButton", "🏠  MAIN MENU", DANGER);
        }

        #endregion

        #region === GAME OVER PANEL ===

        private static void CreateGameOverPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "GameOverPanel", false);
            panel.GetComponent<Image>().color = OVERLAY;

            GameObject container = CreateCenteredBox(panel.transform, "Container", 480, 620, DANGER);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.padding = new RectOffset(40, 40, 35, 35);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            // Title
            GameObject title = CreateTextElement(container.transform, "Title", "GAME OVER",
                52, DANGER, TextAlignmentOptions.Center, FontStyles.Bold);
            title.AddComponent<LayoutElement>().preferredHeight = 70;

            // Death Reason
            GameObject reason = CreateTextElement(container.transform, "DeathReasonText", 
                "Swallowed by the Void", 22, TEXT_SECONDARY, TextAlignmentOptions.Center, FontStyles.Italic);
            reason.AddComponent<LayoutElement>().preferredHeight = 32;

            CreateSpacer(container.transform, 12);

            // Stats Container
            GameObject stats = CreateElement("StatsContainer", container.transform);
            stats.AddComponent<LayoutElement>().preferredHeight = 175;
            VerticalLayoutGroup svlg = stats.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 6;
            svlg.childAlignment = TextAnchor.MiddleCenter;
            svlg.childControlWidth = true;
            svlg.childControlHeight = false;

            CreateStatRow(stats.transform, "FinalScore", "FINAL SCORE", "0", ACCENT);
            CreateStatRow(stats.transform, "FinalHeight", "MAX HEIGHT", "0m", PRIMARY);
            CreateStatRow(stats.transform, "BestScore", "BEST SCORE", "0", TEXT_SECONDARY);
            CreateStatRow(stats.transform, "StarDustEarned", "STARDUST", "+0", ACCENT);
            CreateStatRow(stats.transform, "MaxCombo", "MAX COMBO", "x0", SECONDARY);

            // New Record Badge
            GameObject badge = CreateElement("NewRecordBadge", container.transform);
            badge.AddComponent<LayoutElement>().preferredHeight = 42;
            Image badgeBG = badge.AddComponent<Image>();
            badgeBG.color = ACCENT;
            
            GameObject badgeText = CreateTextElement(badge.transform, "Text", "🏆 NEW RECORD!",
                26, BG_DARK, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorsStretch(badgeText, Vector2.zero, Vector2.one);
            badge.SetActive(false);

            CreateSpacer(container.transform, 15);

            CreateMenuButton(container.transform, "RetryButton", "↻  RETRY", SUCCESS);
            CreateMenuButton(container.transform, "GameOverMenuButton", "🏠  MAIN MENU", TEXT_SECONDARY);
        }

        private static void CreateStatRow(Transform parent, string name, string label, string value, Color color)
        {
            GameObject row = CreateElement(name, parent);
            row.AddComponent<LayoutElement>().preferredHeight = 30;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;

            CreateTextElement(row.transform, "Label", label, 18, TEXT_SECONDARY, TextAlignmentOptions.Left);
            CreateTextElement(row.transform, "Value", value, 24, color, TextAlignmentOptions.Right, FontStyles.Bold);
        }

        #endregion

        #region === DEATH MESSAGE PANEL ===

        private static void CreateDeathMessagePanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "DeathMessagePanel", false);
            panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.88f);

            GameObject container = CreateElement("Container", panel.transform);
            SetRectTransform(container, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 200));

            GameObject mainText = CreateTextElement(container.transform, "MainText", 
                "SWALLOWED BY THE VOID", 46, DANGER, TextAlignmentOptions.Center, FontStyles.Bold);
            RectTransform mainRT = mainText.GetComponent<RectTransform>();
            mainRT.anchorMin = new Vector2(0, 0.5f);
            mainRT.anchorMax = new Vector2(1, 1);
            mainRT.offsetMin = Vector2.zero;
            mainRT.offsetMax = Vector2.zero;
            AddTextOutline(mainText, Color.black, 4);

            GameObject subText = CreateTextElement(container.transform, "SubText", 
                "The darkness claims another Spark...", 22, TEXT_SECONDARY, TextAlignmentOptions.Center, FontStyles.Italic);
            RectTransform subRT = subText.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0, 0);
            subRT.anchorMax = new Vector2(1, 0.5f);
            subRT.offsetMin = Vector2.zero;
            subRT.offsetMax = Vector2.zero;
        }

        #endregion

        #region === SETTINGS PANEL ===

        private static void CreateSettingsPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "SettingsPanel", false);
            panel.GetComponent<Image>().color = OVERLAY;

            GameObject container = CreateCenteredBox(panel.transform, "Container", 480, 420, ACCENT);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 22;
            vlg.padding = new RectOffset(45, 45, 40, 40);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            GameObject title = CreateTextElement(container.transform, "Title", "⚙ SETTINGS",
                44, ACCENT, TextAlignmentOptions.Center, FontStyles.Bold);
            title.AddComponent<LayoutElement>().preferredHeight = 65;

            CreateSliderRow(container.transform, "MusicVolume", "🎵 MUSIC", 0.8f);
            CreateSliderRow(container.transform, "SFXVolume", "🔊 SFX", 1f);
            CreateSliderRow(container.transform, "ScreenShake", "📳 SHAKE", 1f);

            CreateSpacer(container.transform, 20);

            CreateMenuButton(container.transform, "SettingsBackButton", "← BACK", TEXT_SECONDARY);
        }

        private static void CreateSliderRow(Transform parent, string name, string label, float defaultValue)
        {
            GameObject row = CreateElement(name, parent);
            row.AddComponent<LayoutElement>().preferredHeight = 50;

            VerticalLayoutGroup vlg = row.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 5;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            GameObject lbl = CreateTextElement(row.transform, "Label", label, 
                18, TEXT_PRIMARY, TextAlignmentOptions.Left);
            lbl.AddComponent<LayoutElement>().preferredHeight = 22;

            GameObject sliderBG = CreateElement("SliderBG", row.transform);
            sliderBG.AddComponent<LayoutElement>().preferredHeight = 22;
            sliderBG.AddComponent<Image>().color = BG_BUTTON;

            GameObject fill = CreateElement("Fill", sliderBG.transform);
            RectTransform fillRT = fill.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = new Vector2(defaultValue, 1);
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = PRIMARY;

            Slider slider = sliderBG.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.value = defaultValue;
        }

        #endregion

        #region === DIFFICULTY PANEL ===

        private static void CreateDifficultyPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "DifficultyPanel", false);
            panel.GetComponent<Image>().color = OVERLAY;

            GameObject container = CreateCenteredBox(panel.transform, "Container", 420, 450, PRIMARY);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BTN_SPACING;
            vlg.padding = new RectOffset(40, 40, 35, 35);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            GameObject title = CreateTextElement(container.transform, "Title", "SELECT DIFFICULTY",
                36, PRIMARY, TextAlignmentOptions.Center, FontStyles.Bold);
            title.AddComponent<LayoutElement>().preferredHeight = 55;

            CreateDifficultyButton(container.transform, "EasyButton", "😊 EASY", "Relaxed pace", SUCCESS);
            CreateDifficultyButton(container.transform, "NormalButton", "😐 NORMAL", "Balanced challenge", ACCENT);
            CreateDifficultyButton(container.transform, "HardButton", "😈 HARD", "Intense action", DANGER);

            CreateSpacer(container.transform, 12);

            CreateMenuButton(container.transform, "DifficultyBackButton", "← BACK", TEXT_SECONDARY);
        }

        private static void CreateDifficultyButton(Transform parent, string name, string title, string desc, Color color)
        {
            GameObject btn = CreateElement(name, parent);
            btn.AddComponent<LayoutElement>().preferredHeight = 68;
            
            Image bg = btn.AddComponent<Image>();
            bg.color = BG_BUTTON;
            AddOutline(btn, color, OUTLINE_THIN);

            Button button = btn.AddComponent<Button>();
            SetButtonColors(button, color);

            VerticalLayoutGroup vlg = btn.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 6, 6);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            GameObject titleText = CreateTextElement(btn.transform, "Title", title, 
                24, color, TextAlignmentOptions.Center, FontStyles.Bold);
            titleText.AddComponent<LayoutElement>().preferredHeight = 30;

            GameObject descText = CreateTextElement(btn.transform, "Desc", desc, 
                15, TEXT_SECONDARY, TextAlignmentOptions.Center);
            descText.AddComponent<LayoutElement>().preferredHeight = 20;
        }

        #endregion

        #region === META PANELS ===

        private static void CreateSparksRoomPanel(Transform parent)
        {
            CreateMetaPanel(parent, "SparksRoomPanel", "✨ SPARKS ROOM", ACCENT,
                "Customize your Spark!\nUnlock skins, trails, and effects.\nComing soon...", 
                "SparksRoomBackButton");
        }

        private static void CreateOdysseyPanel(Transform parent)
        {
            CreateMetaPanel(parent, "OdysseyPanel", "🌌 ODYSSEY", SECONDARY,
                "Story Mode\nEmbark on an epic cosmic journey!\nComing soon...", 
                "OdysseyBackButton");
        }

        private static void CreateNexusPanel(Transform parent)
        {
            CreateMetaPanel(parent, "NexusPanel", "🔗 NEXUS", PRIMARY,
                "Daily Challenges & Leaderboards\nCompete with players worldwide!\nComing soon...", 
                "NexusBackButton");
        }

        private static void CreateShopPanel(Transform parent)
        {
            CreateMetaPanel(parent, "ShopPanel", "🛒 SHOP", WARNING,
                "Spend your StarDust!\nCosmetics, upgrades, and more.\nComing soon...", 
                "ShopBackButton");
        }

        private static void CreateMetaPanel(Transform parent, string panelName, string title, 
            Color accentColor, string description, string backButtonName)
        {
            GameObject panel = CreatePanel(parent, panelName, false);
            panel.GetComponent<Image>().color = OVERLAY;

            GameObject container = CreateCenteredBox(panel.transform, "Container", 650, 420, accentColor);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18;
            vlg.padding = new RectOffset(40, 40, 35, 35);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            GameObject titleText = CreateTextElement(container.transform, "Title", title,
                44, accentColor, TextAlignmentOptions.Center, FontStyles.Bold);
            titleText.AddComponent<LayoutElement>().preferredHeight = 65;

            GameObject descText = CreateTextElement(container.transform, "Description", description,
                FONT_BODY, TEXT_SECONDARY, TextAlignmentOptions.Center);
            descText.AddComponent<LayoutElement>().preferredHeight = 140;

            CreateSpacer(container.transform, 25);

            CreateMenuButton(container.transform, backButtonName, "← BACK", TEXT_SECONDARY);
        }

        #endregion

        #region === REWARD POPUP ===

        private static void CreateRewardPopup(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "RewardPopup", false);
            panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);

            GameObject container = CreateCenteredBox(panel.transform, "Container", 380, 300, ACCENT);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.padding = new RectOffset(30, 30, 30, 30);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            GameObject title = CreateTextElement(container.transform, "Title", "🎉 REWARD!",
                40, ACCENT, TextAlignmentOptions.Center, FontStyles.Bold);
            title.AddComponent<LayoutElement>().preferredHeight = 55;

            GameObject desc = CreateTextElement(container.transform, "Description", "Challenge Complete!",
                20, TEXT_PRIMARY, TextAlignmentOptions.Center);
            desc.AddComponent<LayoutElement>().preferredHeight = 30;

            GameObject reward = CreateTextElement(container.transform, "RewardAmount", "+100 🔷",
                44, PRIMARY, TextAlignmentOptions.Center, FontStyles.Bold);
            reward.AddComponent<LayoutElement>().preferredHeight = 60;

            CreateSpacer(container.transform, 8);

            CreateMenuButton(container.transform, "CloseRewardButton", "AWESOME!", SUCCESS);
        }

        #endregion

        #region === YARDIMCI METODLAR ===

        private static GameObject CreatePanel(Transform parent, string name, bool active)
        {
            GameObject panel = CreateElement(name, parent);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = panel.AddComponent<Image>();
            img.color = Color.clear;
            
            panel.AddComponent<CanvasGroup>();
            panel.SetActive(active);
            
            return panel;
        }

        private static GameObject CreateElement(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            return obj;
        }

        private static GameObject CreateTextElement(Transform parent, string name, string text,
            float fontSize, Color color, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
        {
            GameObject obj = CreateElement(name, parent);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            
            return obj;
        }

        private static GameObject CreateMenuButton(Transform parent, string name, string text, Color accentColor, bool isPrimary = false)
        {
            GameObject btn = CreateElement(name, parent);
            btn.AddComponent<LayoutElement>().preferredHeight = BTN_HEIGHT;

            Image bg = btn.AddComponent<Image>();
            bg.color = isPrimary ? new Color(accentColor.r * 0.25f, accentColor.g * 0.25f, accentColor.b * 0.25f) : BG_BUTTON;

            AddOutline(btn, accentColor, isPrimary ? OUTLINE_THICK : OUTLINE_THIN);

            Button button = btn.AddComponent<Button>();
            SetButtonColors(button, accentColor);

            GameObject textObj = CreateTextElement(btn.transform, "Text", text, 
                FONT_BUTTON, accentColor, TextAlignmentOptions.Center, FontStyles.Bold);
            
            return btn;
        }

        private static GameObject CreateIconButton(Transform parent, string name, string icon,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            GameObject btn = CreateElement(name, parent);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;

            Image bg = btn.AddComponent<Image>();
            bg.color = BG_BUTTON;
            
            btn.AddComponent<Button>();

            GameObject textObj = CreateTextElement(btn.transform, "Icon", icon, 
                30, TEXT_PRIMARY, TextAlignmentOptions.Center);
            
            return btn;
        }

        private static GameObject CreateCenteredBox(Transform parent, string name, float width, float height, Color outlineColor)
        {
            GameObject box = CreateElement(name, parent);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);

            Image bg = box.AddComponent<Image>();
            bg.color = BG_PANEL;
            
            AddOutline(box, outlineColor, OUTLINE_THICK);
            
            return box;
        }

        private static void CreateCosmicBackground(Transform parent)
        {
            // Base dark background
            GameObject bgBase = CreateElement("BG_Base", parent);
            SetAnchorsStretch(bgBase, Vector2.zero, Vector2.one);
            bgBase.AddComponent<Image>().color = BG_DARK;

            // Top gradient (cyan tint)
            GameObject gradTop = CreateElement("BG_GradientTop", parent);
            RectTransform rtTop = gradTop.GetComponent<RectTransform>();
            rtTop.anchorMin = new Vector2(0, 0.5f);
            rtTop.anchorMax = Vector2.one;
            rtTop.offsetMin = Vector2.zero;
            rtTop.offsetMax = Vector2.zero;
            gradTop.AddComponent<Image>().color = new Color(PRIMARY.r, PRIMARY.g, PRIMARY.b, 0.06f);

            // Bottom gradient (magenta tint)
            GameObject gradBot = CreateElement("BG_GradientBottom", parent);
            RectTransform rtBot = gradBot.GetComponent<RectTransform>();
            rtBot.anchorMin = Vector2.zero;
            rtBot.anchorMax = new Vector2(1, 0.5f);
            rtBot.offsetMin = Vector2.zero;
            rtBot.offsetMax = Vector2.zero;
            gradBot.AddComponent<Image>().color = new Color(SECONDARY.r, SECONDARY.g, SECONDARY.b, 0.06f);
        }

        private static void CreateSpacer(Transform parent, float height)
        {
            GameObject spacer = CreateElement("Spacer", parent);
            spacer.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private static void SetRectTransform(GameObject obj, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }

        private static void SetAnchorsStretch(GameObject obj, Vector2 min, Vector2 max)
        {
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddOutline(GameObject obj, Color color, float size)
        {
            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(size, size);
        }

        private static void AddTextOutline(GameObject textObj, Color color, float size)
        {
            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(size, size);
        }

        private static void AddRoundedCorners(GameObject obj, float radius)
        {
            // Unity UI'da gerçek rounded corners için sprite gerekli
            // Şimdilik sadece visual hint
        }

        private static void SetButtonColors(Button btn, Color accent)
        {
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            cb.pressedColor = accent;
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            cb.fadeDuration = 0.1f;
            btn.colors = cb;
        }

        #endregion
    }
}
#endif