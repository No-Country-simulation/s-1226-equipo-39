using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using EcoSurvive.Building;
using EcoSurvive.Combat;

namespace EcoSurvive
{
    /// <summary>
    /// HUD funcional de EcoSurvive. Construye la interfaz UGUI en tiempo de ejecucion
    /// para que las cinco escenas utilicen el mismo diseño sin editar cada escena.
    /// </summary>
    public class EcoSurviveHUD : MonoBehaviour
    {
        public IsoPlayerController player;
        public PlayerCombat combat;

        private ResourceInventory inventory;
        private SettlementSite settlementSite;
        private LevelObjectiveController objective;
        private Canvas canvas;
        private RectTransform canvasRect;
        private Text[] resourceValues = new Text[5];
        private Image healthFill;
        private Text healthLabel;
        private Text playerNameLabel;
        private Text villageNameLabel;
        private Text missionHeader;
        private Text objectiveTitle;
        private Text objectiveFooter;
        private RectTransform objectiveRows;
        private Button[] missionTabs = new Button[5];
        private int selectedMission = 1;
        private float refreshTimer;
        private EnemyEntity[] cachedEnemies = new EnemyEntity[0];
        private float enemyRefreshTimer;
        private bool resourceIconsApplied;

        private GameObject modalRoot;
        private GameObject pauseRoot;
        private Text pauseFeedback;
        private int selectedInventorySlot = 0;
        // La mochila de la demo muestra solamente los cinco recursos principales.
        // Los demás siguen existiendo en ResourceInventory y en el guardado.
        private readonly ResourceType[] inventorySlots =
        {
            ResourceType.Wood, ResourceType.Minerals, ResourceType.Food,
            ResourceType.Tools, ResourceType.Water
        };
        private Text inventoryDetails;
        private Button removeOneButton;
        private Button removeAllButton;
        private readonly List<Button> inventorySlotButtons = new List<Button>();
        private bool modalPausedGameplay;
        private bool previousObjectiveEnabled;
        private bool previousPlayerEnabled;
        private bool previousCombatEnabled;

        private void Start()
        {
            ResolveSceneReferences();
            selectedMission = objective != null ? objective.LevelNumber : 1;
            BuildHud();
            RefreshAll();
        }

        private void Update()
        {
            if (canvas == null) return;

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.55f;
                ResolveSceneReferences();
                RefreshAll();
            }

            if (!resourceIconsApplied) ApplyResourceIconSkin();

            enemyRefreshTimer -= Time.unscaledDeltaTime;
            if (enemyRefreshTimer <= 0f)
            {
                enemyRefreshTimer = 0.30f;
                cachedEnemies = FindObjectsByType<EnemyEntity>();
            }

            bool pauseIsActive = objective != null && objective.IsPaused;
            if (pauseIsActive && pauseRoot == null)
                ShowPauseMenu();
            else if (!pauseIsActive && pauseRoot != null)
                ClosePauseMenuFromStateChange();

            if (objective != null && objective.IsCompleted)
            {
                if (canvas != null) canvas.enabled = false;
            }
            else if (canvas != null && !canvas.enabled)
            {
                canvas.enabled = true;
            }
        }

        private void ResolveSceneReferences()
        {
            if (player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject != null) player = playerObject.GetComponent<IsoPlayerController>();
            }
            if (player != null)
            {
                inventory = player.Inventory;
                if (combat == null) combat = player.GetComponent<PlayerCombat>();
            }
            if (settlementSite == null) settlementSite = FindAnyObjectByType<SettlementSite>();
            if (objective == null) objective = FindAnyObjectByType<LevelObjectiveController>();
        }

        private void ApplyResourceIconSkin()
        {
            bool foundAny = false;
            if (objective != null)
            {
                Sprite food = EcoSurviveUIFactory.ResourceIcon(ResourceType.Food);
                if (food != null)
                {
                    objective.foodSprite = food;
                    foundAny = true;
                }
            }

            ResourceEncounterSpawner spawner = FindAnyObjectByType<ResourceEncounterSpawner>();
            if (spawner != null)
            {
                if (spawner.resourceSprites == null || spawner.resourceSprites.Length < 7)
                    spawner.resourceSprites = new Sprite[7];
                for (int i = 0; i < 7; i++)
                {
                    Sprite icon = EcoSurviveUIFactory.ResourceIcon((ResourceType)i);
                    if (icon != null)
                    {
                        spawner.resourceSprites[i] = icon;
                        foundAny = true;
                    }
                }
            }

            ResourcePickup[] pickups = FindObjectsByType<ResourcePickup>();
            for (int i = 0; i < pickups.Length; i++)
            {
                ResourcePickup pickup = pickups[i];
                if (pickup == null) continue;
                Sprite icon = EcoSurviveUIFactory.ResourceIcon(pickup.resourceType);
                SpriteRenderer renderer = pickup.GetComponent<SpriteRenderer>();
                if (icon != null && renderer != null)
                {
                    renderer.sprite = icon;
                    pickup.RefreshVisualScaleForSprite();
                    foundAny = true;
                }
            }

            EnemyEntity[] enemies = FindObjectsByType<EnemyEntity>();
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyEntity enemy = enemies[i];
                if (enemy == null) continue;
                Sprite icon = EcoSurviveUIFactory.ResourceIcon(enemy.bonusDropType);
                if (icon != null)
                {
                    enemy.bonusDropSprite = icon;
                    foundAny = true;
                }
            }
            resourceIconsApplied = foundAny;
        }

        private void BuildHud()
        {
            if (canvas != null) return;
            canvas = EcoSurviveUIFactory.CreateCanvas("Canvas - EcoSurvive HUD", 40);
            canvasRect = canvas.GetComponent<RectTransform>();
            BuildResourceBar();
            BuildMissionCard();
            BuildPlayerProfile();
            BuildActionButtons();
            ApplyResourceIconSkin();
        }

        private void BuildResourceBar()
        {
            // La referencia UX muestra icono + cantidad, sin etiquetas largas.
            ResourceType[] types =
            {
                ResourceType.Wood, ResourceType.Minerals, ResourceType.Food,
                ResourceType.Tools, ResourceType.Water
            };
            const float chipWidth = 112f;
            const float spacing = 116f;
            for (int i = 0; i < types.Length; i++)
            {
                int index = i;
                GameObject chip = EcoSurviveUIFactory.Panel(canvasRect, "Recurso - " + types[i],
                    Vector2.zero, new Vector2(chipWidth, 62f), Color.white, false);
                PinRect(chip.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f + i * spacing, -24f));
                EcoSurviveUIFactory.CenterImage(chip.transform, "Icono", EcoSurviveUIFactory.ResourceIcon(types[i]),
                    Color.white, new Vector2(-20f, 0f), new Vector2(30f, 30f), false);
                resourceValues[index] = EcoSurviveUIFactory.CenterText(chip.transform, "Cantidad", "0",
                    new Vector2(19f, 0f), new Vector2(72f, 32f), 16, EcoSurviveUIFactory.Ink,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                resourceValues[index].horizontalOverflow = HorizontalWrapMode.Overflow;
                resourceValues[index].verticalOverflow = VerticalWrapMode.Overflow;
                resourceValues[index].resizeTextForBestFit = true;
                resourceValues[index].resizeTextMinSize = 12;
                resourceValues[index].resizeTextMaxSize = 17;
            }
        }

        private void BuildMissionCard()
        {
            GameObject card = EcoSurviveUIFactory.Panel(canvasRect, "Panel - Misiones", new Vector2(575f, 260f),
                new Vector2(360f, 456f), Color.white, true);
            PinRect(card.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -24f));
            missionHeader = EcoSurviveUIFactory.CenterText(card.transform, "Titulo", "MISIONES 0/5", new Vector2(0f, 184f),
                new Vector2(300f, 32f), 21, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            for (int i = 0; i < 5; i++)
            {
                int level = i + 1;
                missionTabs[i] = EcoSurviveUIFactory.Button(card.transform, "Pestana M" + level, "M" + level,
                    new Vector2(-118f + i * 59f, 143f), new Vector2(52f, 38f), EcoSurviveUIFactory.Header,
                    () => SelectMission(level), 14);
            }

            objectiveTitle = EcoSurviveUIFactory.CenterText(card.transform, "Subtitulo", "Nivel 1 · Supervivencia",
                new Vector2(0f, 104f), new Vector2(300f, 35f), 16, EcoSurviveUIFactory.Ink,
                TextAnchor.MiddleCenter, FontStyle.Bold, true);
            objectiveRows = EcoSurviveUIFactory.Rect(card.transform, "Filas de objetivos",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -28f), new Vector2(300f, 220f));
            objectiveFooter = EcoSurviveUIFactory.CenterText(card.transform, "Pie", "Nivel 1 de 5",
                new Vector2(-54f, -183f), new Vector2(150f, 28f), 12, EcoSurviveUIFactory.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Button allMissions = EcoSurviveUIFactory.Button(card.transform, "BTN - Ver todas", "VER TODAS", new Vector2(104f, -183f),
                new Vector2(112f, 34f), EcoSurviveUIFactory.Green, ShowAllObjectives, 11);
            SetButtonTextColor(allMissions, Color.white);
        }

        private void BuildPlayerProfile()
        {
            GameObject profile = EcoSurviveUIFactory.Panel(canvasRect, "Perfil del jugador", new Vector2(-535f, -437f),
                new Vector2(390f, 112f), Color.white, true);
            PinRect(profile.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero, new Vector2(18f, 18f));
            Image avatarFrame = EcoSurviveUIFactory.CenterImage(profile.transform, "Marco avatar",
                EcoSurviveUIFactory.Sprite("Skins/circle_mask"), Color.white, new Vector2(-153f, 0f), new Vector2(88f, 88f), false);
            Mask avatarMask = avatarFrame.gameObject.AddComponent<Mask>();
            avatarMask.showMaskGraphic = false;
            GameObject avatarObject = new GameObject("Avatar jugador", typeof(RectTransform), typeof(Image));
            RectTransform avatarRect = avatarObject.GetComponent<RectTransform>();
            avatarRect.SetParent(avatarFrame.transform, false);
            avatarRect.anchorMin = Vector2.zero;
            avatarRect.anchorMax = Vector2.one;
            avatarRect.offsetMin = new Vector2(5f, 5f);
            avatarRect.offsetMax = new Vector2(-5f, -5f);
            Image avatar = avatarObject.GetComponent<Image>();
            avatar.sprite = EcoSurviveUIFactory.Sprite("Avatars/survivor_default_portrait");
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;

            playerNameLabel = EcoSurviveUIFactory.Text(profile.transform, "Nombre jugador", "Superviviente",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-96f, 25f), new Vector2(255f, 25f), 17, EcoSurviveUIFactory.Ink,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            playerNameLabel.resizeTextForBestFit = true;
            playerNameLabel.resizeTextMinSize = 11;
            playerNameLabel.resizeTextMaxSize = 17;
            playerNameLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            villageNameLabel = EcoSurviveUIFactory.Text(profile.transform, "Nombre aldea", "Nueva aldea",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-96f, 1f), new Vector2(255f, 22f), 12, EcoSurviveUIFactory.Muted,
                TextAnchor.MiddleLeft);
            villageNameLabel.resizeTextForBestFit = true;
            villageNameLabel.resizeTextMinSize = 10;
            villageNameLabel.resizeTextMaxSize = 13;
            villageNameLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Image healthBack = EcoSurviveUIFactory.CenterImage(profile.transform, "Fondo salud",
                EcoSurviveUIFactory.Sprite("Skins/progress_bg"), Color.white, new Vector2(17f, -31f), new Vector2(245f, 15f));
            healthFill = EcoSurviveUIFactory.Image(healthBack.transform, "Relleno salud",
                EcoSurviveUIFactory.Sprite("Skins/progress_green"), Color.white,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            healthLabel = EcoSurviveUIFactory.CenterText(profile.transform, "Texto salud", "100/100",
                new Vector2(18f, -31f), new Vector2(245f, 18f), 10, EcoSurviveUIFactory.Ink,
                TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildActionButtons()
        {
            Sprite backpack = EcoSurviveUIFactory.Sprite("Buttons/hud_boton_mochila");
            Sprite build = EcoSurviveUIFactory.Sprite("Buttons/hud_boton_construir");
            Button backpackButton = CreateImageButton(canvasRect, "BTN - Mochila", backpack,
                new Vector2(-56f, -435f), new Vector2(94f, 94f), OpenInventory);
            Button buildButton = CreateImageButton(canvasRect, "BTN - Construir", build,
                new Vector2(60f, -435f), new Vector2(94f, 94f), OpenBuildMenu);
            PinRect(backpackButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-56f, 18f));
            PinRect(buildButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(60f, 18f));
        }

        private static void PinRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition)
        {
            if (rect == null) return;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
        }

        private Button CreateImageButton(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Action action)
        {
            Image image = EcoSurviveUIFactory.CenterImage(parent, name, sprite, Color.white, pos, size, true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => action());
            return button;
        }

        private void RefreshAll()
        {
            if (resourceValues[0] == null) return;
            if (inventory != null)
            {
                resourceValues[0].text = inventory.Wood.ToString();
                resourceValues[1].text = inventory.Minerals.ToString();
                resourceValues[2].text = inventory.Food.ToString();
                resourceValues[3].text = inventory.Tools.ToString();
                resourceValues[4].text = inventory.Water.ToString();
            }
            if (combat != null)
            {
                float ratio = combat.maxHealth > 0 ? (float)combat.CurrentHealth / combat.maxHealth : 0f;
                EcoSurviveUIFactory.SetBar(healthFill, ratio);
                healthLabel.text = combat.CurrentHealth + "/" + combat.maxHealth;
            }
            GameSession session = GameSession.Instance;
            string playerName = session != null && session.Data != null ? session.Data.playerName : string.Empty;
            string villageName = session != null && session.Data != null ? session.Data.villageName : string.Empty;
            if (playerNameLabel != null)
                playerNameLabel.text = string.IsNullOrWhiteSpace(playerName) ? "Superviviente" : playerName.Trim();
            if (villageNameLabel != null)
                villageNameLabel.text = string.IsNullOrWhiteSpace(villageName) ? "Nueva aldea" : villageName.Trim();
            RefreshMissionCard();
            RefreshInventoryModal();
        }

        private void SelectMission(int level)
        {
            if (!IsMissionUnlocked(level)) return;
            selectedMission = level;
            RefreshMissionCard();
        }

        private bool IsMissionUnlocked(int level)
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.Data == null) return objective != null && level <= objective.LevelNumber;
            if (level <= session.Data.currentLevel) return true;
            return session.Data.completedLevels != null && session.Data.completedLevels.Contains(level);
        }

        private bool IsMissionCompleted(int level)
        {
            GameSession session = GameSession.Instance;
            return session != null && session.Data != null && session.Data.completedLevels != null && session.Data.completedLevels.Contains(level);
        }

        private void RefreshMissionCard()
        {
            if (objectiveRows == null || objectiveTitle == null) return;
            for (int i = 0; i < missionTabs.Length; i++)
            {
                if (missionTabs[i] == null) continue;
                bool unlocked = IsMissionUnlocked(i + 1);
                bool complete = IsMissionCompleted(i + 1);
                Color tabTint = !unlocked ? new Color(0.78f, 0.78f, 0.72f, 0.75f) :
                    (complete ? new Color(0.66f, 0.86f, 0.59f) :
                    (selectedMission == i + 1 ? new Color(1f, 0.75f, 0.34f) : EcoSurviveUIFactory.Header));
                Image image = missionTabs[i].targetGraphic as Image;
                if (image != null) image.color = tabTint;
                ColorBlock tabColors = missionTabs[i].colors;
                tabColors.normalColor = tabTint;
                tabColors.highlightedColor = unlocked ? new Color(1f, 0.88f, 0.62f, 1f) : tabTint;
                tabColors.selectedColor = tabTint;
                missionTabs[i].colors = tabColors;
                missionTabs[i].interactable = unlocked;

                Text tabLabel = missionTabs[i].GetComponentInChildren<Text>();
                if (tabLabel != null) tabLabel.text = unlocked ? "M" + (i + 1) : string.Empty;
                Transform lockTransform = missionTabs[i].transform.Find("Icono candado");
                if (!unlocked && lockTransform == null)
                {
                    Sprite lockSprite = EcoSurviveUIFactory.Sprite("Icons/icon_lock");
                    if (lockSprite != null)
                    {
                        GameObject lockObject = new GameObject("Icono candado", typeof(RectTransform), typeof(Image));
                        RectTransform lockRect = lockObject.GetComponent<RectTransform>();
                        lockRect.SetParent(missionTabs[i].transform, false);
                        lockRect.anchorMin = lockRect.anchorMax = lockRect.pivot = new Vector2(0.5f, 0.5f);
                        lockRect.anchoredPosition = Vector2.zero;
                        lockRect.sizeDelta = new Vector2(17f, 20f);
                        Image lockImage = lockObject.GetComponent<Image>();
                        lockImage.sprite = lockSprite;
                        lockImage.color = EcoSurviveUIFactory.Muted;
                        lockImage.preserveAspect = true;
                        lockImage.raycastTarget = false;
                        lockTransform = lockObject.transform;
                    }
                }
                if (lockTransform != null) lockTransform.gameObject.SetActive(!unlocked);
            }

            EcoSurviveUIFactory.ClearChildren(objectiveRows);
            if (!IsMissionUnlocked(selectedMission)) selectedMission = objective != null ? objective.LevelNumber : 1;
            string[] titles = { "Supervivencia", "Alimentación", "Defensa", "Fundación", "Desarrollo" };
            objectiveTitle.text = "Nivel " + selectedMission + " · " + titles[selectedMission - 1];
            bool isComplete = IsMissionCompleted(selectedMission);
            if (isComplete)
            {
                AddObjectiveRow("Misión completada", "COMPLETADO", 1f, 0);
            }
            else if (objective != null && selectedMission == objective.LevelNumber)
            {
                AddCurrentMissionRows();
            }
            else
            {
                AddObjectiveRow("Objetivos de este nivel", "Pendiente", 0f, 0);
            }

            GameSession gameSession = GameSession.Instance;
            int current = gameSession != null && gameSession.Data != null ? gameSession.Data.currentLevel : (objective != null ? objective.LevelNumber : 1);
            objectiveFooter.text = "Nivel " + current + " de 5";
            int completedCount = 0;
            if (gameSession != null && gameSession.Data != null && gameSession.Data.completedLevels != null)
            {
                HashSet<int> unique = new HashSet<int>();
                for (int i = 0; i < gameSession.Data.completedLevels.Count; i++)
                    if (gameSession.Data.completedLevels[i] >= 1 && gameSession.Data.completedLevels[i] <= 5)
                        unique.Add(gameSession.Data.completedLevels[i]);
                completedCount = unique.Count;
            }
            if (missionHeader != null) missionHeader.text = "MISIONES " + completedCount + "/5";
        }

        private void AddCurrentMissionRows()
        {
            if (objective == null) return;
            int level = objective.LevelNumber;
            if (level == 1)
            {
                AddObjectiveRow("Recolectar madera", inventory != null ? inventory.Wood + "/" + objective.requiredWood : "0/" + objective.requiredWood, inventory != null ? (float)inventory.Wood / objective.requiredWood : 0f, 0);
                AddObjectiveRow("Recolectar minerales", inventory != null ? inventory.Minerals + "/" + objective.requiredMinerals : "0/" + objective.requiredMinerals, inventory != null ? (float)inventory.Minerals / objective.requiredMinerals : 0f, 1);
                bool returned = objective.player != null && objective.settlement != null && Vector2.Distance(objective.player.position, objective.settlement.position) <= objective.returnRadius;
                bool resources = inventory != null && inventory.Wood >= objective.requiredWood && inventory.Minerals >= objective.requiredMinerals;
                AddObjectiveRow("Regresar al campamento", resources && returned ? "LISTO" : "Pendiente", resources && returned ? 1f : 0f, 2);
            }
            else if (level == 2)
            {
                int food = inventory != null ? inventory.Food : 0;
                AddObjectiveRow("Conseguir alimentos", food + "/" + objective.requiredFood, (float)food / objective.requiredFood, 0);
            }
            else if (level == 3)
            {
                float duration = Mathf.Max(1f, objective.defenseDurationSeconds);
                float elapsed = duration - objective.DefenseRemaining;
                AddObjectiveRow("Resistir las oleadas", FormatTime(elapsed) + " / " + FormatTime(duration), elapsed / duration, 0);
            }
            else if (level == 4 && settlementSite != null)
            {
                AddObjectiveRow("Construir refugios", settlementSite.ShelterCount + "/" + objective.requiredShelters, (float)settlementSite.ShelterCount / objective.requiredShelters, 0);
                AddObjectiveRow("Construir graneros", settlementSite.GranaryCount + "/" + objective.requiredGranaries, (float)settlementSite.GranaryCount / objective.requiredGranaries, 1);
                AddObjectiveRow("Construir talleres", settlementSite.WorkshopCount + "/" + objective.requiredWorkshops, (float)settlementSite.WorkshopCount / objective.requiredWorkshops, 2);
            }
            else if (level == 5 && settlementSite != null)
            {
                AddObjectiveRow("Mejorar edificios", settlementSite.UpgradedBuildingsCount + "/" + objective.requiredUpgradedBuildings, (float)settlementSite.UpgradedBuildingsCount / objective.requiredUpgradedBuildings, 0);
                AddObjectiveRow("Derrotar enemigos", objective.LevelFiveEnemiesKilled + "/" + objective.requiredLevelFiveKills, (float)objective.LevelFiveEnemiesKilled / objective.requiredLevelFiveKills, 1);
                bool complete = settlementSite.UpgradedBuildingsCount >= objective.requiredUpgradedBuildings && objective.LevelFiveEnemiesKilled >= objective.requiredLevelFiveKills;
                bool atFlag = objective.player != null && objective.settlementSite != null && Vector2.Distance(objective.player.position, objective.settlementSite.transform.position) <= objective.returnRadius;
                AddObjectiveRow("Regresar a la bandera", complete && atFlag ? "LISTO" : "Pendiente", complete && atFlag ? 1f : 0f, 2);
            }
        }

        private void AddObjectiveRow(string label, string value, float progress, int index)
        {
            float y = 78f - index * 67f;
            EcoSurviveUIFactory.Text(objectiveRows, "Objetivo " + index, label,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(2f, y), new Vector2(280f, 22f), 13, EcoSurviveUIFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            EcoSurviveUIFactory.Text(objectiveRows, "Progreso " + index, value,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-2f, y), new Vector2(90f, 22f), 12,
                progress >= 1f ? EcoSurviveUIFactory.Green : EcoSurviveUIFactory.Muted, TextAnchor.MiddleRight, FontStyle.Bold);
            Image back = EcoSurviveUIFactory.Image(objectiveRows, "Barra fondo " + index,
                EcoSurviveUIFactory.Sprite("Skins/progress_bg"), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y - 20f), new Vector2(278f, 13f));
            Image fill = EcoSurviveUIFactory.Image(back.transform, "Relleno", EcoSurviveUIFactory.Sprite("Skins/progress_green"), Color.white,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            EcoSurviveUIFactory.SetBar(fill, progress);
        }

        private void ShowAllObjectives()
        {
            OpenModal("TODAS LAS MISIONES", new Vector2(760f, 700f));
            Transform content = modalRoot.transform.Find("Panel");
            string[] names = { "Supervivencia", "Alimentación", "Defensa", "Fundación de la aldea", "Desarrollo y supervivencia" };
            string[] descriptions = {
                "Reuní madera y minerales y regresá al campamento.",
                "Derrotá animales y reuní alimentos.",
                "Defendé el asentamiento durante tres minutos.",
                "Construí dos refugios, dos graneros y dos talleres.",
                "Mejorá los seis edificios, derrotá cinco enemigos y regresá a la bandera."
            };

            float cardHeight = 104f; // <-- Antes 90f
            float rowSpacing = 110f; // <-- Antes 96f (siempre mayor a cardHeight para dejar espacio)
            float startY = 185f;     // <-- Antes 160f (subimos la primera tarjeta para centrar el bloque)

            for (int i = 0; i < 5; i++)
            {
                int level = i + 1;
                bool unlocked = IsMissionUnlocked(level);
                bool complete = IsMissionCompleted(level);
                Color cardColor = complete ? new Color(0.84f, 0.94f, 0.79f) : (unlocked ? new Color(1f, 0.94f, 0.79f) : new Color(0.86f, 0.86f, 0.81f));
                GameObject row = EcoSurviveUIFactory.Panel(content, "Nivel " + level, new Vector2(0f, startY - i * rowSpacing), new Vector2(670f, cardHeight), cardColor, false);
                string description = unlocked ? descriptions[i] : "Completa el nivel anterior para desbloquearlo.";
                EcoSurviveUIFactory.Text(row.transform, "Titulo", "NIVEL " + level + " · " + names[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-300f, 26f), new Vector2(620f, 22f), 15, EcoSurviveUIFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                EcoSurviveUIFactory.Text(row.transform, "Descripcion", description,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-300f, 0f), new Vector2(620f, 23f), 12, EcoSurviveUIFactory.Muted, TextAnchor.MiddleLeft, FontStyle.Normal, true);
                string progressText = "";
                float progress = 0f;
                if (complete)
                {
                    progressText = "COMPLETADO";
                    progress = 1f;
                }
                else if (unlocked && objective != null && objective.LevelNumber == level)
                {
                    progress = GetCurrentMissionProgressText(out progressText);
                }
                else if (unlocked)
                {
                    progressText = "DESBLOQUEADO";
                }
                else
                {
                    progressText = "BLOQUEADO";
                }
                EcoSurviveUIFactory.Text(row.transform, "Progreso texto", progressText,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-300f, -29f), new Vector2(430f, 22f), 12,
                    complete ? EcoSurviveUIFactory.Green : EcoSurviveUIFactory.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
                Image back = EcoSurviveUIFactory.Image(row.transform, "Progreso fondo", EcoSurviveUIFactory.Sprite("Skins/progress_bg"), Color.white,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, -29f), new Vector2(150f, 12f));
                Image fill = EcoSurviveUIFactory.Image(back.transform, "Relleno", EcoSurviveUIFactory.Sprite("Skins/progress_green"), Color.white,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
                EcoSurviveUIFactory.SetBar(fill, progress);
            }
        }

        private float GetCurrentMissionProgressText(out string text)
        {
            text = "EN CURSO";
            if (objective == null) return 0f;
            switch (objective.LevelNumber)
            {
                case 1:
                    int wood = inventory != null ? inventory.Wood : 0;
                    int minerals = inventory != null ? inventory.Minerals : 0;
                    int total1 = Mathf.Max(1, objective.requiredWood + objective.requiredMinerals + 1);
                    int done1 = Mathf.Min(wood, objective.requiredWood) + Mathf.Min(minerals, objective.requiredMinerals);
                    bool returned = objective.player != null && objective.settlement != null && Vector2.Distance(objective.player.position, objective.settlement.position) <= objective.returnRadius;
                    if (returned && wood >= objective.requiredWood && minerals >= objective.requiredMinerals) done1++;
                    text = "Madera " + wood + "/" + objective.requiredWood + " · Mineral " + minerals + "/" + objective.requiredMinerals;
                    return Mathf.Clamp01((float)done1 / total1);
                case 2:
                    int food = inventory != null ? inventory.Food : 0;
                    text = "Alimentos " + food + "/" + objective.requiredFood;
                    return objective.requiredFood > 0 ? Mathf.Clamp01((float)food / objective.requiredFood) : 0f;
                case 3:
                    float duration = Mathf.Max(1f, objective.defenseDurationSeconds);
                    float elapsed = Mathf.Clamp(duration - objective.DefenseRemaining, 0f, duration);
                    text = "Tiempo " + FormatTime(elapsed) + " / " + FormatTime(duration);
                    return elapsed / duration;
                case 4:
                    if (settlementSite == null) return 0f;
                    int target = Mathf.Max(1, objective.requiredShelters + objective.requiredGranaries + objective.requiredWorkshops);
                    int built = Mathf.Min(settlementSite.ShelterCount, objective.requiredShelters) +
                                Mathf.Min(settlementSite.GranaryCount, objective.requiredGranaries) +
                                Mathf.Min(settlementSite.WorkshopCount, objective.requiredWorkshops);
                    text = "Edificios " + built + "/" + target;
                    return Mathf.Clamp01((float)built / target);
                case 5:
                    int upgrades = settlementSite != null ? settlementSite.UpgradedBuildingsCount : 0;
                    int kills = objective.LevelFiveEnemiesKilled;
                    int goals = Mathf.Max(1, objective.requiredUpgradedBuildings + objective.requiredLevelFiveKills + 1);
                    int done = Mathf.Min(upgrades, objective.requiredUpgradedBuildings) + Mathf.Min(kills, objective.requiredLevelFiveKills);
                    bool atFlag = objective.player != null && objective.settlementSite != null && Vector2.Distance(objective.player.position, objective.settlementSite.transform.position) <= objective.returnRadius;
                    if (atFlag && done >= objective.requiredUpgradedBuildings + objective.requiredLevelFiveKills) done++;
                    text = "Mejoras " + upgrades + "/" + objective.requiredUpgradedBuildings + " · Enemigos " + kills + "/" + objective.requiredLevelFiveKills;
                    return Mathf.Clamp01((float)done / goals);
                default: return 0f;
            }
        }

        private void OpenInventory()
        {
            OpenModal("MOCHILA", new Vector2(620f, 570f));
            inventorySlotButtons.Clear();
            Transform panel = modalRoot.transform.Find("Panel");
            for (int i = 0; i < 12; i++)
            {
                int slot = i;
                Vector2 pos = new Vector2(-190f + (i % 4) * 126f, 150f - (i / 4) * 122f);
                Button btn = EcoSurviveUIFactory.Button(panel, "Slot " + (i + 1), "", pos, new Vector2(112f, 104f), EcoSurviveUIFactory.Header,
                    () => SelectInventorySlot(slot), 10, EcoSurviveUIFactory.Sprite("Skins/slot"));
                inventorySlotButtons.Add(btn);
            }
            inventoryDetails = EcoSurviveUIFactory.CenterText(panel, "Detalle seleccionado", "Seleccioná un recurso",
                new Vector2(0f, -190f), new Vector2(300f, 24f), 14, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            removeOneButton = EcoSurviveUIFactory.Button(panel, "BTN - Retirar 1", "RETIRAR 1", new Vector2(-92f, -242f), new Vector2(150f, 42f), EcoSurviveUIFactory.Header, () => RemoveSelectedResource(false), 12);
            removeAllButton = EcoSurviveUIFactory.Button(panel, "BTN - Retirar todo", "RETIRAR TODO", new Vector2(92f, -242f), new Vector2(150f, 42f), EcoSurviveUIFactory.Orange, () => RemoveSelectedResource(true), 12);
            RefreshInventoryModal();
        }

        private void SelectInventorySlot(int slot)
        {
            selectedInventorySlot = Mathf.Clamp(slot, 0, 11);
            RefreshInventoryModal();
        }

        private void RefreshInventoryModal()
        {
            if (inventorySlotButtons.Count == 0 || inventory == null) return;
            for (int i = 0; i < inventorySlotButtons.Count; i++)
            {
                Button button = inventorySlotButtons[i];
                if (button == null) continue;
                Transform t = button.transform;
                for (int c = t.childCount - 1; c >= 0; c--) Destroy(t.GetChild(c).gameObject);
                Image bg = button.GetComponent<Image>();
                bg.sprite = EcoSurviveUIFactory.Sprite(i == selectedInventorySlot ? "Skins/slot_selected" : "Skins/slot");
                if (i < inventorySlots.Length)
                {
                    ResourceType type = inventorySlots[i];
                    int amount = inventory.Get(type);
                    EcoSurviveUIFactory.CenterImage(t, "Icono", EcoSurviveUIFactory.ResourceIcon(type), Color.white, new Vector2(0f, 12f), new Vector2(54f, 54f));
                    EcoSurviveUIFactory.CenterText(t, "Cantidad", amount.ToString(), new Vector2(0f, -32f), new Vector2(92f, 20f), 14, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                else
                {
                    EcoSurviveUIFactory.CenterText(t, "Vacio", "", Vector2.zero, new Vector2(90f, 24f), 10, EcoSurviveUIFactory.Muted);
                }
            }
            if (selectedInventorySlot < inventorySlots.Length)
            {
                ResourceType selected = inventorySlots[selectedInventorySlot];
                int amount = inventory.Get(selected);
                inventoryDetails.text = ResourceCatalog.GetDisplayName(selected) + " · " + amount + " unidades";
                removeOneButton.interactable = amount > 0;
                removeAllButton.interactable = amount > 0;
            }
            else
            {
                inventoryDetails.text = "Espacio vacío";
                removeOneButton.interactable = false;
                removeAllButton.interactable = false;
            }
        }

        private void RemoveSelectedResource(bool all)
        {
            if (inventory == null || player == null || selectedInventorySlot >= inventorySlots.Length) return;
            ResourceType type = inventorySlots[selectedInventorySlot];
            int amount = all ? inventory.Get(type) : 1;
            if (amount <= 0 || !inventory.TryConsume(type, amount)) return;
            DropResource(type, amount);
            RefreshInventoryModal();
        }

        private void DropResource(ResourceType type, int amount)
        {
            Sprite icon = EcoSurviveUIFactory.ResourceIcon(type);
            if (icon == null)
            {
                Debug.LogWarning("EcoSurvive: no se puede retirar " + type + " porque no hay icono configurado.");
                inventory.Add(type, amount);
                return;
            }
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.7f;
            GameObject go = new GameObject("Pickup_UI_" + type);
            go.transform.position = player.transform.position + new Vector3(offset.x, offset.y, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = icon;
            renderer.sortingOrder = 20;
            go.AddComponent<SortByY>();
            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.42f;
            ResourcePickup pickup = go.AddComponent<ResourcePickup>();
            pickup.resourceType = type;
            pickup.amount = amount;
        }

        private void OpenBuildMenu()
        {
            OpenModal("CONSTRUIR", new Vector2(560f, 440f));
            Transform panel = modalRoot.transform.Find("Panel");
            if (settlementSite == null || player == null || inventory == null)
            {
                EcoSurviveUIFactory.CenterText(panel, "Sin sitio", "No hay un sitio de asentamiento disponible.", new Vector2(0f, 10f), new Vector2(430f, 50f), 15, EcoSurviveUIFactory.Muted);
                return;
            }

            if (settlementSite.allowBuildingConstruction)
            {
                Button shelterButton = EcoSurviveUIFactory.Button(panel, "Construir refugio", "REFUGIO\n4 Madera · 2 Minerales", new Vector2(0f, 115f), new Vector2(390f, 70f), EcoSurviveUIFactory.Green,
                    () => PerformBuild(SettlementBuildingType.Shelter), 14);
                Button granaryButton = EcoSurviveUIFactory.Button(panel, "Construir granero", "GRANERO\n3 Madera · 1 Mineral", new Vector2(0f, 25f), new Vector2(390f, 70f), EcoSurviveUIFactory.Green,
                    () => PerformBuild(SettlementBuildingType.Granary), 14);
                Button workshopButton = EcoSurviveUIFactory.Button(panel, "Construir taller", "TALLER\n3 Madera · 3 Minerales", new Vector2(0f, -65f), new Vector2(390f, 70f), EcoSurviveUIFactory.Green,
                    () => PerformBuild(SettlementBuildingType.Workshop), 14);
                SetButtonTextColor(shelterButton, Color.white);
                SetButtonTextColor(granaryButton, Color.white);
                SetButtonTextColor(workshopButton, Color.white);
            }
            else if (settlementSite.UpgradesEnabled)
            {
                EcoSurviveUIFactory.CenterText(panel, "Mejorar texto", "Acercate al edificio que quieras mejorar.", new Vector2(0f, 90f), new Vector2(420f, 34f), 14, EcoSurviveUIFactory.Muted);
                Button upgradeButton = EcoSurviveUIFactory.Button(panel, "BTN - Mejorar edificio", "MEJORAR EDIFICIO\n2 Madera · 2 Minerales · 1 Herramienta",
                    new Vector2(0f, -5f), new Vector2(400f, 82f), EcoSurviveUIFactory.Orange, PerformUpgrade, 14);
                SetButtonTextColor(upgradeButton, Color.white);
                EcoSurviveUIFactory.CenterText(panel, "Mejorados", "Mejorados: " + settlementSite.UpgradedBuildingsCount + "/6",
                    new Vector2(0f, -90f), new Vector2(300f, 30f), 14, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else
            {
                EcoSurviveUIFactory.CenterText(panel, "No disponible", "La construcción no está disponible en este nivel.", Vector2.zero,
                    new Vector2(430f, 45f), 15, EcoSurviveUIFactory.Muted);
            }
        }

        private void PerformBuild(SettlementBuildingType type)
        {
            if (player == null) return;
            string message;
            bool success = player.TryBuildFromUI(type, out message);
            if (success) RefreshAll();
            ShowModalMessage(message);
        }

        private void PerformUpgrade()
        {
            if (player == null) return;
            string message;
            bool success = player.TryUpgradeFromUI(out message);
            if (success) RefreshAll();
            ShowModalMessage(message);
        }

        private void ShowModalMessage(string message)
        {
            if (modalRoot == null) return;
            Text status = modalRoot.transform.Find("Panel/Estado") != null ? modalRoot.transform.Find("Panel/Estado").GetComponent<Text>() : null;
            if (status == null)
                status = EcoSurviveUIFactory.CenterText(modalRoot.transform.Find("Panel"), "Estado", string.Empty,
                    new Vector2(0f, -155f), new Vector2(460f, 45f), 12, EcoSurviveUIFactory.Muted, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            status.text = message;
        }

        private void OpenModal(string title, Vector2 size)
        {
            CloseModal();
            PauseGameplayForModal();
            modalRoot = EcoSurviveUIFactory.CreateDimmer(canvasRect, "Modal - " + title);
            modalRoot.name = "Modal - " + title;
            GameObject panel = EcoSurviveUIFactory.Panel(modalRoot.transform, "Panel", Vector2.zero, size, Color.white, true);
            EcoSurviveUIFactory.CenterText(panel.transform, "Titulo", title, new Vector2(0f, size.y * 0.5f - 40f),
                new Vector2(size.x - 70f, 42f), 24, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            EcoSurviveUIFactory.Button(panel.transform, "BTN - Cerrar", "X", new Vector2(size.x * 0.5f - 34f, size.y * 0.5f - 34f),
                new Vector2(48f, 42f), EcoSurviveUIFactory.Header, CloseModal, 17);
        }

        private void CloseModal()
        {
            if (modalRoot != null) Destroy(modalRoot);
            modalRoot = null;
            inventorySlotButtons.Clear();
            inventoryDetails = null;
            removeOneButton = null;
            removeAllButton = null;
            ResumeGameplayAfterModal();
        }

        private void PauseGameplayForModal()
        {
            if (objective != null && objective.IsPaused) return;
            if (modalPausedGameplay) return;
            modalPausedGameplay = true;
            Time.timeScale = 0f;
            if (objective != null)
            {
                previousObjectiveEnabled = objective.enabled;
                objective.enabled = false;
            }
            if (player != null)
            {
                previousPlayerEnabled = player.enabled;
                player.ClearMovementInputForPause();
                player.enabled = false;
            }
            if (combat != null)
            {
                previousCombatEnabled = combat.enabled;
                combat.enabled = false;
            }
        }

        private void ResumeGameplayAfterModal()
        {
            if (!modalPausedGameplay) return;
            bool stillPaused = objective != null && objective.IsPaused;
            if (!stillPaused)
            {
                if (objective != null) objective.enabled = previousObjectiveEnabled;
                if (player != null) player.enabled = previousPlayerEnabled;
                if (combat != null) combat.enabled = previousCombatEnabled;
                Time.timeScale = 1f;
            }
            modalPausedGameplay = false;
        }

        private static void SetButtonTextColor(Button button, Color color)
        {
            if (button == null) return;
            Text[] labels = button.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
                labels[i].color = color;
        }

        private void AddModalButtonIcon(Button button, string iconKey, float x, float size, Color? tint = null)
        {
            if (button == null) return;
            Sprite sprite = EcoSurviveUIFactory.Sprite(iconKey);
            if (sprite == null) return;
            GameObject iconObject = new GameObject("UX Icon", typeof(RectTransform), typeof(Image));
            RectTransform rect = iconObject.GetComponent<RectTransform>();
            rect.SetParent(button.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(size, size);
            Image image = iconObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = tint.HasValue ? tint.Value : EcoSurviveUIFactory.Ink;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Transform labelTransform = button.transform.Find("Texto");
            if (labelTransform != null && button.GetComponent<RectTransform>().rect.width < 300f)
            {
                RectTransform labelRect = labelTransform.GetComponent<RectTransform>();
                labelRect.anchoredPosition += new Vector2(22f, 0f);
                labelRect.sizeDelta -= new Vector2(44f, 0f);
            }
        }

        private void ShowPauseMenu()
        {
            if (pauseRoot != null) return;
            pauseRoot = EcoSurviveUIFactory.CreateDimmer(canvasRect, "Menu de pausa");
            GameObject panel = EcoSurviveUIFactory.Panel(pauseRoot.transform, "Panel", Vector2.zero, new Vector2(760f, 540f), Color.white, true);
            EcoSurviveUIFactory.CenterText(panel.transform, "Titulo", "MENÚ DE PAUSA", new Vector2(0f, 220f), new Vector2(650f, 48f), 30,
                EcoSurviveUIFactory.Green, TextAnchor.MiddleCenter, FontStyle.Bold);
            Button resume = EcoSurviveUIFactory.Button(panel.transform, "BTN - Reanudar", "REANUDAR", new Vector2(0f, 135f), new Vector2(650f, 66f), EcoSurviveUIFactory.Green,
                () => { if (objective != null) objective.ResumeFromUI(); }, 20);
            SetButtonTextColor(resume, Color.white);
            AddModalButtonIcon(resume, "Icons/icon_play", -280f, 28f, Color.white);
            EcoSurviveUIFactory.Button(panel.transform, "BTN - Guardar", "GUARDAR", new Vector2(-166f, 48f), new Vector2(312f, 56f), EcoSurviveUIFactory.Header,
                ManualSave, 16);
            Button help = EcoSurviveUIFactory.Button(panel.transform, "BTN - Como jugar", "COMO JUGAR", new Vector2(166f, 48f), new Vector2(312f, 56f), EcoSurviveUIFactory.Header,
                ShowHowToPlayFromPause, 14);
            AddModalButtonIcon(help, "Icons/icon_help", -126f, 24f);
            Button retry = EcoSurviveUIFactory.Button(panel.transform, "BTN - Reintentar", "REINTENTAR NIVEL", new Vector2(-166f, -28f), new Vector2(312f, 56f), EcoSurviveUIFactory.Orange,
                ShowRetryConfirmation, 13);
            AddModalButtonIcon(retry, "Icons/icon_retry", -126f, 24f);
            Button menu = EcoSurviveUIFactory.Button(panel.transform, "BTN - Menu principal", "MENÚ PRINCIPAL", new Vector2(166f, -28f), new Vector2(312f, 56f), EcoSurviveUIFactory.Header,
                ShowPauseMenuConfirmation, 13);
            AddModalButtonIcon(menu, "Icons/icon_home", -126f, 24f);
            pauseFeedback = EcoSurviveUIFactory.CenterText(panel.transform, "Feedback", "P para reanudar", new Vector2(0f, -112f),
                new Vector2(650f, 24f), 13, EcoSurviveUIFactory.Muted, TextAnchor.MiddleCenter);
            EcoSurviveUIFactory.CenterText(panel.transform, "Guardar nota", "Guardar crea un punto de restauración con el estado actual.",
                new Vector2(0f, -157f), new Vector2(650f, 34f), 12, EcoSurviveUIFactory.Muted, TextAnchor.MiddleCenter, FontStyle.Normal, true);
        }

        private void ClosePauseMenuFromStateChange()
        {
            if (pauseRoot != null) Destroy(pauseRoot);
            pauseRoot = null;
            pauseFeedback = null;
        }

        private void ManualSave()
        {
            GameSession session = GameSession.Instance;
            string error = "No hay una sesión activa para guardar.";
            if (session != null && session.SaveCurrentGame(out error))
                pauseFeedback.text = "Partida guardada correctamente.";
            else if (pauseFeedback != null)
                pauseFeedback.text = string.IsNullOrEmpty(error) ? "No se pudo guardar." : error;
        }

        private void ShowPauseMenuConfirmation()
        {
            if (pauseRoot == null) return;
            Transform pausePanel = pauseRoot.transform.Find("Panel");
            if (pausePanel != null) pausePanel.gameObject.SetActive(false);

            GameObject confirm = EcoSurviveUIFactory.Panel(pauseRoot.transform, "Confirmacion - Menu", Vector2.zero,
                new Vector2(510f, 230f), new Color(1f, 0.96f, 0.88f, 1f), true);
            EcoSurviveUIFactory.CenterText(confirm.transform, "Texto", "¿Guardar y volver al menú principal?",
                new Vector2(0f, 52f), new Vector2(450f, 52f), 19, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            EcoSurviveUIFactory.CenterText(confirm.transform, "Subtexto", "Se guardará el nivel actual y todo tu progreso.",
                new Vector2(0f, 5f), new Vector2(450f, 30f), 13, EcoSurviveUIFactory.Muted, TextAnchor.MiddleCenter);
            EcoSurviveUIFactory.Button(confirm.transform, "Cancelar", "CANCELAR", new Vector2(-115f, -68f), new Vector2(190f, 48f), EcoSurviveUIFactory.Header,
                () => { Destroy(confirm); if (pausePanel != null) pausePanel.gameObject.SetActive(true); }, 13);
            EcoSurviveUIFactory.Button(confirm.transform, "Confirmar", "GUARDAR Y SALIR", new Vector2(115f, -68f), new Vector2(210f, 48f), EcoSurviveUIFactory.Orange,
                () => { if (objective != null) objective.ReturnToMainMenuFromUI(); }, 12);
        }

        private void ShowRetryConfirmation()
        {
            if (pauseFeedback != null)
                pauseFeedback.text = "Reintentar reinicia el nivel y conserva los recursos actuales. (Confirmación pendiente)";
            // No recargamos todavía: la semántica de reintento se definirá con el diseño de progresión.
        }

        private void ShowHowToPlayFromPause()
        {
            // Conservamos la referencia al menu de pausa mientras la ayuda esta abierta.
            // Si se pone pauseRoot en null, Update() crea otro menu de pausa encima del modal.
            if (pauseRoot == null) return;
            ShowHelpModal("AYUDA · CONTROLES", null);
        }

        private void ShowHelpModal(string title, Action close)
        {
            GameObject help = EcoSurviveUIFactory.CreateDimmer(canvasRect, "Modal - Como jugar");
            GameObject panel = EcoSurviveUIFactory.Panel(help.transform, "Panel", Vector2.zero, new Vector2(690f, 650f), Color.white, true);
            EcoSurviveUIFactory.CenterText(panel.transform, "Titulo", title, new Vector2(0f, 270f), new Vector2(600f, 42f), 24, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            string[] lines = {
                "W / A / S / D o Flechas — Moverse",
                "E — Recoger / talar / minar / cosechar",
                "Espacio o clic izquierdo — Atacar",
                "F — Buscar el recurso más cercano",
                "G — Guiar hacia el asentamiento",
                "1 o B — Construir refugio",
                "2 — Construir granero",
                "3 — Construir taller",
                "U — Mejorar el edificio cercano (Nivel 5)",
                "Q — Usar botiquín / medicina",
                "R — Consumir alimento o cereales",
                "T — Animación de beber (por ahora visual)",
                "P — Pausar / reanudar",
                "+ / - o rueda del ratón — Zoom de cámara"
            };
            for (int i = 0; i < lines.Length; i++)
                EcoSurviveUIFactory.Text(panel.transform, "Control " + i, lines[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-260f, 205f - i * 34f), new Vector2(520f, 28f), 14, EcoSurviveUIFactory.Ink, TextAnchor.MiddleLeft);
            Button closeButton = EcoSurviveUIFactory.Button(panel.transform, "BTN - Cerrar ayuda", "CERRAR", new Vector2(0f, -275f), new Vector2(220f, 44f),
                EcoSurviveUIFactory.Green, () => { Destroy(help); if (close != null) close(); }, 14);
            SetButtonTextColor(closeButton, Color.white);
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private void OnGUI()
        {
            // Las barras de enemigos permanecen en mundo; el HUD principal ahora es UGUI.
            DrawEnemyHealthBars();
        }

        private void DrawEnemyHealthBars()
        {
            Camera cam = Camera.main;
            if (cam == null || cachedEnemies == null) return;
            for (int i = 0; i < cachedEnemies.Length; i++)
            {
                EnemyEntity enemy = cachedEnemies[i];
                if (enemy == null || !enemy.IsAlive) continue;
                Vector3 screen = cam.WorldToScreenPoint(enemy.transform.position + new Vector3(0f, 1.45f, 0f));
                if (screen.z <= 0f) continue;
                float y = Screen.height - screen.y;
                if (screen.x < -60f || screen.x > Screen.width + 60f || y < -40f || y > Screen.height + 40f) continue;
                Rect bar = new Rect(screen.x - 34f, y, 68f, 7f);
                GUI.color = new Color(0.12f, 0.08f, 0.08f, 0.9f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                float ratio = Mathf.Clamp01((float)enemy.CurrentHealth / enemy.maxHealth);
                GUI.color = enemy.faction == EnemyFaction.WildAnimal ? new Color(0.90f, 0.55f, 0.22f) : new Color(0.86f, 0.24f, 0.24f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
