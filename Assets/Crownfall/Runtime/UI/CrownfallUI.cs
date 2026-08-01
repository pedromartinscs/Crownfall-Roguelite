using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Crownfall
{
    public sealed class CrownfallUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.07f, 0.09f, 0.12f, 0.96f);
        private static readonly Color Blue = new Color(0.12f, 0.35f, 0.68f, 1f);
        private static readonly Color Red = new Color(0.68f, 0.18f, 0.14f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.72f, 0.22f, 1f);
        private static readonly Color Paper = new Color(0.92f, 0.86f, 0.7f, 1f);

        private readonly List<GameObject> screens = new List<GameObject>();
        private GameBootstrap bootstrap;
        private TinySwordsCatalog catalog;
        private CrownfallSaveData saveData;
        private Font font;
        private Canvas canvas;
        private GameObject hudScreen;
        private Image healthFill;
        private Image staminaFill;
        private Image experienceFill;
        private Text healthText;
        private Text staminaText;
        private Text objectiveText;
        private Text waveText;
        private Text seedText;
        private Text hintText;
        private GameObject bossGroup;
        private Image bossFill;
        private Text bossName;
        private Text bossHealthText;
        private GameObject toast;
        private Text toastText;

        public string ActiveScreenName { get; private set; } = string.Empty;
        public float BossFillAmount => bossFill != null ? bossFill.fillAmount : 0f;
        public string BossHealthLabel => bossHealthText != null ? bossHealthText.text : string.Empty;

        public void Initialize(GameBootstrap owner, TinySwordsCatalog tinySwordsCatalog, CrownfallSaveData data)
        {
            bootstrap = owner;
            catalog = tinySwordsCatalog;
            saveData = data;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CreateEventSystem();
            CreateCanvas();
            BuildHud();
        }

        public void ShowSetupError()
        {
            GameObject panel = BeginScreen("SetupError", Ink);
            VerticalLayoutGroup layout = AddVerticalLayout(panel, 24f, new RectOffset(260, 260, 180, 180));
            CreateText(panel.transform, "CROWNFALL", 72, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 110f);
            CreateText(panel.transform, "Tiny Swords resources are not installed", 38, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, 70f);
            CreateText(
                panel.transform,
                "Open the Unity Editor and run:\nTools > Crownfall > Tiny Swords > Install or Repair\n\nThen launch Crownfall again.",
                28,
                Paper,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                190f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            Activate(panel, null);
        }

        public void ShowTitle()
        {
            GameObject panel = BeginScreen("Title", new Color(0.025f, 0.045f, 0.075f, 1f));
            RectTransform crest = CreateImage(panel.transform, "Crown Crest", GetSprite(TinySwordsSpriteId.UiAvatar), new Vector2(190f, 190f));
            crest.anchorMin = crest.anchorMax = new Vector2(0.5f, 1f);
            crest.pivot = new Vector2(0.5f, 1f);
            crest.anchoredPosition = new Vector2(0f, -70f);

            Text title = CreateText(panel.transform, "CROWNFALL", 88, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 110f);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -250f);
            titleRect.sizeDelta = new Vector2(900f, 110f);
            Text subtitle = CreateText(panel.transform, "A FIVE-WAVE 2D ACTION ROGUELITE", 24, new Color(0.68f, 0.78f, 0.9f), FontStyle.Bold, TextAnchor.MiddleCenter, 45f);
            subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -355f);
            subtitle.rectTransform.sizeDelta = new Vector2(720f, 45f);

            GameObject menu = CreateContainer(panel.transform, "Main Menu", new Vector2(430f, 500f));
            RectTransform menuRect = menu.GetComponent<RectTransform>();
            menuRect.anchorMin = menuRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuRect.anchoredPosition = new Vector2(0f, -130f);
            AddVerticalLayout(menu, 12f, new RectOffset(10, 10, 10, 10));
            Button first = CreateButton(menu.transform, "NEW RUN", () => bootstrap.StartNewRun(null), true);
            CreateButton(menu.transform, "SEEDED RUN", ShowSeededRun, true);
            CreateButton(menu.transform, "CONTROLS", ShowControls, false);
            CreateButton(menu.transform, "SETTINGS", ShowSettings, false);
            if (CrownfallPlatform.ShowsQuitButton(Application.platform))
            {
                CreateButton(menu.transform, "QUIT", ShowQuitConfirmation, false);
            }

            Text footer = CreateText(panel.transform, "A Unity portfolio project by Pedro Martins Costa de Souza", 20, new Color(1f, 1f, 1f, 0.58f), FontStyle.Italic, TextAnchor.MiddleCenter, 35f);
            footer.rectTransform.anchorMin = footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footer.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            footer.rectTransform.sizeDelta = new Vector2(760f, 35f);
            Activate(panel, first.gameObject);
        }

        public void ShowControls()
        {
            GameObject panel = BeginScreen("Controls", Ink);
            GameObject card = CenterCard(panel.transform, "Controls Card", new Vector2(980f, 760f));
            AddVerticalLayout(card, 18f, new RectOffset(80, 80, 55, 55));
            CreateText(card.transform, "CONTROLS", 54, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 70f);
            CreateText(card.transform,
                "MOVE   WASD / LEFT STICK\nAIM   MOUSE / RIGHT STICK\nLIGHT ATTACK   LEFT MOUSE / WEST BUTTON\nGUARD   RIGHT MOUSE / LEFT TRIGGER\nDASH   SPACE / SOUTH BUTTON\nCROWN BURST   Q / NORTH BUTTON\nPAUSE   ESCAPE / START",
                28, Paper, FontStyle.Bold, TextAnchor.MiddleLeft, 430f);
            CreateText(card.transform, "Attacks chain when the second input is buffered near the end of the first swing.", 21, Color.white, FontStyle.Italic, TextAnchor.MiddleCenter, 70f);
            Button back = CreateButton(card.transform, "BACK", ShowTitle, false);
            Activate(panel, back.gameObject);
        }

        public void ShowSettings()
        {
            GameObject panel = BeginScreen("Settings", Ink);
            GameObject card = CenterCard(panel.transform, "Settings Card", new Vector2(900f, 790f));
            AddVerticalLayout(card, 20f, new RectOffset(90, 90, 60, 60));
            CreateText(card.transform, "SETTINGS", 54, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 72f);
            Slider master = CreateSlider(card.transform, "MASTER VOLUME", saveData.settings.masterVolume, value =>
            {
                saveData.settings.masterVolume = value;
                bootstrap.ApplySettings();
            });
            CreateSlider(card.transform, "MUSIC VOLUME", saveData.settings.musicVolume, value =>
            {
                saveData.settings.musicVolume = value;
                bootstrap.ApplySettings();
            });
            CreateSlider(card.transform, "SFX VOLUME", saveData.settings.sfxVolume, value =>
            {
                saveData.settings.sfxVolume = value;
                bootstrap.ApplySettings();
            });
            CreateSlider(card.transform, "SCREEN SHAKE", saveData.settings.screenShake, value => saveData.settings.screenShake = value);
            Button fullscreen = CreateButton(card.transform, FullscreenLabel(), () =>
            {
                saveData.settings.fullscreen = !saveData.settings.fullscreen;
                Screen.fullScreen = saveData.settings.fullscreen;
                GameObject selected = EnsureEventSystem().currentSelectedGameObject;
                if (selected != null && selected.TryGetComponent(out Button selectedButton))
                {
                    Text label = selectedButton.GetComponentInChildren<Text>();
                    if (label != null) label.text = FullscreenLabel();
                }
            }, false);
            Button back = CreateButton(card.transform, "SAVE & BACK", () =>
            {
                bootstrap.SaveNow();
                if (bootstrap.State == GameState.Paused) ShowPause(); else ShowTitle();
            }, false);
            _ = fullscreen;
            Activate(panel, master.gameObject);
        }

        public void ShowHud(int seed, bool showTutorial)
        {
            HideAll();
            hudScreen.SetActive(true);
            ActiveScreenName = "Gameplay";
            seedText.text = "SEED  " + seed;
            hintText.gameObject.SetActive(showTutorial);
            if (showTutorial)
            {
                hintText.text = "WASD / LEFT STICK TO MOVE     •     AIM AND ATTACK     •     SPACE / SOUTH BUTTON TO DASH";
            }
            bossGroup.SetActive(false);
            EnsureEventSystem().SetSelectedGameObject(null);
        }

        public void UpdateHud(PlayerController player, string objective, string wave)
        {
            if (player == null)
            {
                return;
            }
            healthFill.fillAmount = player.HealthRatio;
            staminaFill.fillAmount = player.StaminaRatio;
            experienceFill.fillAmount = player.ExperienceRatio;
            healthText.text = $"{Mathf.CeilToInt(player.Health)} / {Mathf.CeilToInt(player.MaxHealth)}";
            staminaText.text = $"STAMINA  {Mathf.CeilToInt(player.Stamina)}";
            objectiveText.text = objective ?? string.Empty;
            waveText.text = wave ?? string.Empty;
        }

        public void DismissHint()
        {
            if (hintText != null)
            {
                hintText.gameObject.SetActive(false);
            }
        }

        public void ShowBoss(string name)
        {
            bossGroup.SetActive(true);
            bossName.text = name;
            bossHealthText.text = string.Empty;
            bossFill.fillAmount = 1f;
        }

        public void UpdateBoss(float ratio, int phase, float currentHealth, float maximumHealth)
        {
            bossFill.fillAmount = Mathf.Clamp01(ratio);
            bossName.text = $"THE USURPER    PHASE {Mathf.Clamp(phase, 1, 2)}";
            bossHealthText.text = FormatBossHealth(currentHealth, maximumHealth);
        }

        public static string FormatBossHealth(float currentHealth, float maximumHealth)
        {
            int maximum = Mathf.Max(1, Mathf.CeilToInt(maximumHealth));
            int current = Mathf.Clamp(Mathf.CeilToInt(currentHealth), 0, maximum);
            return $"{current} / {maximum}";
        }

        public void HideBoss() => bossGroup.SetActive(false);

        public void ShowUpgrade(IReadOnlyList<UpgradeDefinition> offers)
        {
            GameObject panel = BeginScreen("Upgrade", new Color(0.02f, 0.025f, 0.04f, 0.97f));
            CreateTextAt(panel.transform, "CHOOSE YOUR BOON", 56, Gold, new Vector2(0f, 380f), new Vector2(900f, 80f));
            CreateTextAt(panel.transform, "Combat is paused", 22, Paper, new Vector2(0f, 322f), new Vector2(500f, 40f));
            GameObject row = CreateContainer(panel.transform, "Upgrade Choices", new Vector2(1460f, 520f));
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(0f, -30f);
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            Button first = null;
            foreach (UpgradeDefinition offer in offers)
            {
                UpgradeDefinition captured = offer;
                Button button = CreateUpgradeCard(row.transform, captured, () => bootstrap.SelectUpgrade(captured.Id));
                first ??= button;
            }
            Activate(panel, first != null ? first.gameObject : null);
        }

        public void ShowRouteChoice(RunStep step)
        {
            GameObject panel = BeginScreen("RouteChoice", new Color(0.025f, 0.035f, 0.055f, 0.97f));
            CreateTextAt(panel.transform, "CHOOSE THE NEXT MARCH", 52, Gold, new Vector2(0f, 370f), new Vector2(1000f, 80f));
            GameObject row = CreateContainer(panel.transform, "Routes", new Vector2(1180f, 430f));
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -20f);
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 50f;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            Button primary = CreateRouteCard(row.transform, step.Primary, 0);
            if (step.HasChoice)
            {
                CreateRouteCard(row.transform, step.Alternate, 1);
            }
            Activate(panel, primary.gameObject);
        }

        public void ShowPause()
        {
            GameObject panel = BeginScreen("Pause", new Color(0.02f, 0.025f, 0.04f, 0.94f));
            GameObject card = CenterCard(panel.transform, "Pause Card", new Vector2(1050f, 800f));
            AddVerticalLayout(card, 13f, new RectOffset(90, 90, 50, 50));
            CreateText(card.transform, "PAUSED", 58, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 72f);
            CreateText(card.transform, "RUN SEED  " + bootstrap.CurrentSeed, 21, Paper, FontStyle.Bold, TextAnchor.MiddleCenter, 38f);
            string owned = bootstrap.PlayerBuild == null || bootstrap.PlayerBuild.GetOwned().Count == 0
                ? "No boons yet"
                : string.Join("   •   ", bootstrap.PlayerBuild.GetOwned().Select(pair => $"{UpgradeCatalog.Get(pair.Key).Name} {ToRoman(pair.Value)}"));
            CreateText(card.transform, "CURRENT BOONS\n" + owned, 20, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter, 160f);
            Button resume = CreateButton(card.transform, "RESUME", bootstrap.Resume, true);
            CreateButton(card.transform, "CONTROLS", ShowControlsFromPause, false);
            CreateButton(card.transform, "SETTINGS", ShowSettings, false);
            CreateButton(card.transform, "ABANDON RUN", () => bootstrap.EndRun(false, "The loyal blade withdrew."), false);
            Activate(panel, resume.gameObject);
        }

        public void ShowResults(bool victory, RunResult result)
        {
            GameObject panel = BeginScreen(victory ? "Victory" : "Defeat", victory ? new Color(0.025f, 0.09f, 0.1f, 1f) : new Color(0.12f, 0.025f, 0.025f, 1f));
            GameObject card = CenterCard(panel.transform, "Results Card", new Vector2(1040f, 930f));
            AddVerticalLayout(card, 12f, new RectOffset(90, 90, 42, 42));
            CreateText(card.transform, victory ? "THE CROWN ENDURES" : "THE CROWN HAS FALLEN", 54, victory ? Gold : new Color(1f, 0.45f, 0.4f), FontStyle.Bold, TextAnchor.MiddleCenter, 80f);
            CreateText(card.transform, result.Message, 25, Paper, FontStyle.Italic, TextAnchor.MiddleCenter, 70f);
            CreateText(card.transform,
                $"SEED  {result.Seed}\nTIME  {FormatTime(result.DurationSeconds)}\nENEMIES DEFEATED  {result.EnemiesDefeated}\nWAVES CLEARED  {result.EncountersCleared}\nSCORE  {result.Score}",
                27, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, 220f);
            Button retry = CreateButton(card.transform, "PLAY AGAIN", bootstrap.PlayAgain, true);
            CreateButton(card.transform, "RUN THIS SEED AGAIN", () => bootstrap.StartNewRun(result.Seed), true);
            CreateButton(card.transform, "RETURN TO TITLE", bootstrap.ReturnToTitle, false);
            CreateButton(card.transform, "VIEW SOURCE ON GITHUB", bootstrap.OpenSourceRepository, false);
            CreateText(card.transform, "A Unity portfolio project by Pedro Martins Costa de Souza", 18,
                new Color(1f, 1f, 1f, 0.55f), FontStyle.Italic, TextAnchor.MiddleCenter, 32f);
            Activate(panel, retry.gameObject);
        }

        public void Toast(string message, float duration = 2f)
        {
            toastText.text = message;
            toast.SetActive(true);
            CancelInvoke(nameof(HideToast));
            Invoke(nameof(HideToast), duration);
        }

        private void ShowSeededRun()
        {
            GameObject panel = BeginScreen("SeededRun", Ink);
            GameObject card = CenterCard(panel.transform, "Seed Card", new Vector2(780f, 520f));
            AddVerticalLayout(card, 22f, new RectOffset(90, 90, 60, 60));
            CreateText(card.transform, "SEEDED RUN", 52, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 70f);
            CreateText(card.transform, "Enter any whole number. The same seed recreates the arena, five waves, elite variation, and boon offers.", 22, Paper, FontStyle.Normal, TextAnchor.MiddleCenter, 100f);
            InputField input = CreateInputField(card.transform, saveData.lastSeed == 0 ? DateTime.UtcNow.Ticks.GetHashCode().ToString() : saveData.lastSeed.ToString());
            Button start = CreateButton(card.transform, "BEGIN", () =>
            {
                if (!int.TryParse(input.text, out int seed))
                {
                    seed = input.text.GetHashCode();
                }
                bootstrap.StartNewRun(seed);
            }, true);
            CreateButton(card.transform, "BACK", ShowTitle, false);
            Activate(panel, input.gameObject);
            _ = start;
        }

        private void ShowQuitConfirmation()
        {
            GameObject panel = BeginScreen("QuitConfirmation", Ink);
            GameObject card = CenterCard(panel.transform, "Quit Card", new Vector2(700f, 390f));
            AddVerticalLayout(card, 24f, new RectOffset(90, 90, 60, 60));
            CreateText(card.transform, "LEAVE CROWNFALL?", 46, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 70f);
            Button no = CreateButton(card.transform, "NO — RETURN", ShowTitle, true);
            CreateButton(card.transform, "YES — QUIT", bootstrap.Quit, false);
            Activate(panel, no.gameObject);
        }

        private void ShowControlsFromPause()
        {
            GameObject panel = BeginScreen("PauseControls", Ink);
            GameObject card = CenterCard(panel.transform, "Pause Controls Card", new Vector2(980f, 760f));
            AddVerticalLayout(card, 18f, new RectOffset(80, 80, 55, 55));
            CreateText(card.transform, "CONTROLS", 54, Gold, FontStyle.Bold, TextAnchor.MiddleCenter, 70f);
            CreateText(card.transform,
                "MOVE   WASD / LEFT STICK\nAIM   MOUSE / RIGHT STICK\nATTACK   LEFT MOUSE / WEST BUTTON\nGUARD   RIGHT MOUSE / LEFT TRIGGER\nDASH   SPACE / SOUTH BUTTON\nCROWN BURST   Q / NORTH BUTTON\nPAUSE   ESCAPE / START",
                28, Paper, FontStyle.Bold, TextAnchor.MiddleLeft, 430f);
            Button back = CreateButton(card.transform, "BACK", ShowPause, false);
            Activate(panel, back.gameObject);
        }

        private void BuildHud()
        {
            hudScreen = BeginScreen("HUD", new Color(0f, 0f, 0f, 0f), false);
            healthFill = CreateBar(hudScreen.transform, "Health", new Vector2(38f, -38f), new Vector2(410f, 34f), new Color(0.72f, 0.12f, 0.12f), out healthText);
            staminaFill = CreateBar(hudScreen.transform, "Stamina", new Vector2(38f, -82f), new Vector2(330f, 24f), new Color(0.18f, 0.68f, 0.8f), out staminaText);
            experienceFill = CreateBar(hudScreen.transform, "Experience", new Vector2(38f, -116f), new Vector2(280f, 14f), Gold, out _);
            objectiveText = CreateTextAt(hudScreen.transform, string.Empty, 28, Color.white, new Vector2(0f, -32f), new Vector2(900f, 45f), new Vector2(0.5f, 1f));
            waveText = CreateTextAt(hudScreen.transform, string.Empty, 21, Paper, new Vector2(0f, -76f), new Vector2(700f, 36f), new Vector2(0.5f, 1f));
            seedText = CreateTextAt(hudScreen.transform, string.Empty, 18, new Color(1f, 1f, 1f, 0.65f), new Vector2(-35f, -28f), new Vector2(420f, 32f), new Vector2(1f, 1f), TextAnchor.MiddleRight);
            hintText = CreateTextAt(hudScreen.transform, string.Empty, 19, Paper, new Vector2(0f, 42f), new Vector2(1450f, 42f), new Vector2(0.5f, 0f));

            bossGroup = CreateContainer(hudScreen.transform, "Boss Health", new Vector2(900f, 104f));
            RectTransform bossRect = bossGroup.GetComponent<RectTransform>();
            bossRect.anchorMin = bossRect.anchorMax = new Vector2(0.5f, 1f);
            bossRect.anchoredPosition = new Vector2(0f, -125f);
            bossName = CreateTextAt(bossGroup.transform, "THE USURPER", 24, Gold, new Vector2(0f, 28f), new Vector2(700f, 34f));
            bossFill = CreateSimpleFill(bossGroup.transform, new Vector2(0f, -4f), new Vector2(760f, 24f), new Color(0.64f, 0.06f, 0.08f));
            bossHealthText = CreateTextAt(bossGroup.transform, string.Empty, 18, Color.white, new Vector2(0f, -30f), new Vector2(320f, 28f));
            bossGroup.SetActive(false);

            toast = CreateContainer(hudScreen.transform, "Toast", new Vector2(760f, 90f));
            Image toastBackground = toast.AddComponent<Image>();
            toastBackground.color = new Color(0.02f, 0.025f, 0.04f, 0.9f);
            RectTransform toastRect = toast.GetComponent<RectTransform>();
            toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0.18f);
            toastText = CreateTextAt(toast.transform, string.Empty, 24, Gold, Vector2.zero, new Vector2(700f, 70f));
            toast.SetActive(false);
            hudScreen.SetActive(false);
        }

        private GameObject BeginScreen(string name, Color background, bool track = true)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = background;
            if (track)
            {
                screens.Add(panel);
            }
            return panel;
        }

        private void Activate(GameObject panel, GameObject selected)
        {
            HideAll();
            panel.SetActive(true);
            ActiveScreenName = panel.name;
            EnsureEventSystem().SetSelectedGameObject(selected);
            StartCoroutine(FadeIn(panel.GetComponent<CanvasGroup>()));
        }

        private System.Collections.IEnumerator FadeIn(CanvasGroup group)
        {
            if (group == null)
            {
                yield break;
            }
            group.alpha = 0f;
            float elapsed = 0f;
            const float duration = 0.16f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                yield return null;
            }
            group.alpha = 1f;
        }

        private void HideAll()
        {
            foreach (GameObject screen in screens)
            {
                if (screen != null)
                {
                    screen.SetActive(false);
                }
            }
            if (hudScreen != null)
            {
                hudScreen.SetActive(false);
            }
        }

        private void HideToast() => toast.SetActive(false);

        private void CreateCanvas()
        {
            var canvasObject = new GameObject("Crownfall UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static void CreateEventSystem()
        {
            _ = EnsureEventSystem();
        }

        private static EventSystem EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return EventSystem.current;
            }
            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return eventSystemObject.GetComponent<EventSystem>();
        }

        private Button CreateUpgradeCard(Transform parent, UpgradeDefinition definition, Action action)
        {
            Button button = CreateButton(parent, string.Empty, action, true, new Vector2(420f, 480f));
            Text label = button.GetComponentInChildren<Text>();
            int currentRank = bootstrap.PlayerBuild.GetRank(definition.Id);
            int nextRank = Mathf.Min(currentRank + 1, definition.MaximumRank);
            bool owned = currentRank > 0;
            string rank = owned
                ? $"RANK {ToRoman(currentRank)} \u2192 {ToRoman(nextRank)}"
                : definition.MaximumRank == 1
                    ? "RANK I \u2014 MAX"
                    : $"RANK I / {ToRoman(definition.MaximumRank)}";
            label.text = $"{(owned ? "UPGRADE BOON" : "NEW BOON")}\n\n{definition.Name.ToUpperInvariant()}\n\n" +
                         $"{(owned ? definition.UpgradeDescription : definition.Description)}\n\n{rank}";
            label.fontSize = 24;
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Button CreateRouteCard(Transform parent, RunNode node, int choice)
        {
            string region = node.Region switch
            {
                CrownfallRegion.OccupiedMeadows => "OCCUPIED MEADOWS",
                CrownfallRegion.RiverFortifications => "RIVER FORTIFICATIONS",
                _ => "THE BLACK KEEP"
            };
            string text = $"{region}\n\n{(node.Elite ? "ELITE " : string.Empty)}{node.Encounter.ToString().ToUpperInvariant()}\n\nREWARD: {node.Reward.ToString().ToUpperInvariant()}";
            return CreateButton(parent, text, () => bootstrap.BeginSelectedNode(choice), node.Elite, new Vector2(520f, 390f));
        }

        private Button CreateButton(Transform parent, string label, Action action, bool highlighted, Vector2? size = null)
        {
            var gameObject = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            gameObject.transform.SetParent(parent, false);
            LayoutElement element = gameObject.GetComponent<LayoutElement>();
            element.preferredHeight = size?.y ?? 72f;
            element.preferredWidth = size?.x ?? 390f;
            Image image = gameObject.GetComponent<Image>();
            image.sprite = null;
            image.color = highlighted ? Blue : new Color(0.35f, 0.12f, 0.13f, 1f);
            image.type = Image.Type.Simple;
            Outline outline = gameObject.AddComponent<Outline>();
            outline.effectColor = highlighted ? new Color(0.42f, 0.72f, 0.96f, 0.8f) : new Color(0.88f, 0.42f, 0.3f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            Button button = gameObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.72f, 0.78f, 0.9f);
            colors.selectedColor = new Color(1.18f, 1.08f, 0.72f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                bootstrap.Audio.Play(CrownfallSound.Confirm);
                action?.Invoke();
            });
            Text text = CreateTextAt(gameObject.transform, label, size.HasValue && size.Value.y > 150f ? 25 : 24, Color.white, Vector2.zero, size ?? new Vector2(360f, 68f));
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            return button;
        }

        private Slider CreateSlider(Transform parent, string label, float value, Action<float> onChanged)
        {
            GameObject row = CreateContainer(parent, label, new Vector2(650f, 86f));
            LayoutElement rowElement = row.AddComponent<LayoutElement>();
            rowElement.preferredHeight = 86f;
            Text text = CreateTextAt(row.transform, label, 22, Color.white, new Vector2(-210f, 16f), new Vector2(220f, 42f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            var sliderObject = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(row.transform, false);
            RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.anchoredPosition = new Vector2(100f, 0f);
            sliderRect.sizeDelta = new Vector2(380f, 32f);
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(sliderObject.transform, false);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.18f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObject.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            fill.GetComponent<Image>().color = Gold;
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(sliderObject.transform, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(34f, 44f);
            handle.GetComponent<Image>().color = Color.white;
            Slider slider = sliderObject.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(newValue =>
            {
                onChanged?.Invoke(newValue);
                text.text = $"{label}  {Mathf.RoundToInt(newValue * 100f)}%";
            });
            text.text = $"{label}  {Mathf.RoundToInt(value * 100f)}%";
            return slider;
        }

        private InputField CreateInputField(Transform parent, string value)
        {
            var fieldObject = new GameObject("Seed Input", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            fieldObject.transform.SetParent(parent, false);
            fieldObject.GetComponent<LayoutElement>().preferredHeight = 76f;
            fieldObject.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f);
            Text text = CreateTextAt(fieldObject.transform, value, 30, Color.white, Vector2.zero, new Vector2(540f, 70f));
            text.alignment = TextAnchor.MiddleCenter;
            InputField field = fieldObject.GetComponent<InputField>();
            field.textComponent = text;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.text = value;
            return field;
        }

        private Image CreateBar(Transform parent, string name, Vector2 position, Vector2 size, Color color, out Text valueText)
        {
            Image fill = CreateSimpleFill(parent, position, size, color, new Vector2(0f, 1f));
            fill.gameObject.name = name + " Fill";
            valueText = CreateTextAt(parent, string.Empty, name == "Health" ? 20 : 16, Color.white, position + new Vector2(size.x * 0.5f, 0f), size, new Vector2(0f, 1f));
            return fill;
        }

        private Image CreateSimpleFill(Transform parent, Vector2 position, Vector2 size, Color color, Vector2? anchor = null)
        {
            Vector2 anchorValue = anchor ?? new Vector2(0.5f, 0.5f);
            var background = new GameObject("Bar Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent, false);
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = backgroundRect.anchorMax = anchorValue;
            backgroundRect.pivot = anchorValue.x == 0f ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
            backgroundRect.anchoredPosition = position;
            backgroundRect.sizeDelta = size;
            background.GetComponent<Image>().color = new Color(0.025f, 0.03f, 0.04f, 0.92f);
            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(background.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            Image fill = fillObject.GetComponent<Image>();
            fill.color = color;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            return fill;
        }

        private GameObject CenterCard(Transform parent, string name, Vector2 size)
        {
            GameObject card = CreateContainer(parent, name, size);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            Image image = card.AddComponent<Image>();
            Sprite paper = GetSprite(TinySwordsSpriteId.UiPaper);
            image.sprite = paper;
            image.color = paper == null ? new Color(0.08f, 0.1f, 0.14f, 0.98f) : new Color(0.16f, 0.17f, 0.18f, 0.96f);
            return card;
        }

        private static GameObject CreateContainer(Transform parent, string name, Vector2 size)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            gameObject.GetComponent<RectTransform>().sizeDelta = size;
            return gameObject;
        }

        private VerticalLayoutGroup AddVerticalLayout(GameObject gameObject, float spacing, RectOffset padding)
        {
            VerticalLayoutGroup layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            return layout;
        }

        private Text CreateText(Transform parent, string value, int size, Color color, FontStyle style, TextAnchor alignment, float preferredHeight)
        {
            Text text = CreateTextAt(parent, value, size, color, Vector2.zero, new Vector2(700f, preferredHeight));
            text.fontStyle = style;
            text.alignment = alignment;
            LayoutElement element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = preferredHeight;
            element.preferredWidth = 760f;
            return text;
        }

        private Text CreateTextAt(
            Transform parent,
            string value,
            int size,
            Color color,
            Vector2 position,
            Vector2 dimensions,
            Vector2? anchor = null,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var gameObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            Vector2 anchorValue = anchor ?? new Vector2(0.5f, 0.5f);
            rect.anchorMin = rect.anchorMax = anchorValue;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            Text text = gameObject.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private RectTransform CreateImage(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = sprite == null ? new Color(0f, 0f, 0f, 0f) : Color.white;
            return rect;
        }

        private Sprite GetSprite(TinySwordsSpriteId id)
        {
            return catalog != null && catalog.TryGetSprite(id, out Sprite sprite) ? sprite : null;
        }

        private string FullscreenLabel() => saveData.settings.fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF";

        private static string ToRoman(int value) => value switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => value.ToString() };
        private static string FormatTime(float seconds) => $"{Mathf.FloorToInt(seconds / 60f):00}:{Mathf.FloorToInt(seconds % 60f):00}";

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
