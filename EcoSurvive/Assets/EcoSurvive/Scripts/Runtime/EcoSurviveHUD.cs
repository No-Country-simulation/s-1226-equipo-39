using UnityEngine;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Population;
using EcoSurvive.Resources;

namespace EcoSurvive
{
    /// <summary>
    /// HUD provisional con barra de salud sobre el personaje principal, estado de los 25 aldeanos,
    /// inventario completo (7 recursos + Madera/Minerales/Cereales) y controles de asentamiento.
    /// </summary>
    public class EcoSurviveHUD : MonoBehaviour
    {
        public IsoPlayerController player;
        public PlayerCombat combat;

        private VillageManager villageManager;
        private SettlementSite settlementSite;
        private LevelObjectiveController levelObjective;

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle hintStyle;
        private GUIStyle worldLabelStyle;
        private Texture2D barTexture;
        private EnemyEntity[] cachedEnemies = new EnemyEntity[0];
        private float enemyRefreshTimer;

        private void Start()
        {
            if (player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null)
                    player = p.GetComponent<IsoPlayerController>();
            }

            if (combat == null && player != null)
                combat = player.GetComponent<PlayerCombat>();

            villageManager = FindAnyObjectByType<VillageManager>();
            settlementSite = FindAnyObjectByType<SettlementSite>();
            levelObjective = FindAnyObjectByType<LevelObjectiveController>();
        }

        private void Update()
        {
            enemyRefreshTimer -= Time.deltaTime;
            if (enemyRefreshTimer <= 0f)
            {
                enemyRefreshTimer = 0.25f;
                cachedEnemies = FindObjectsByType<EnemyEntity>();
            }
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 15;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.92f, 0.95f, 0.84f);

            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.fontSize = 12;
            bodyStyle.normal.textColor = new Color(0.84f, 0.91f, 0.83f);

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.fontSize = 12;
            hintStyle.normal.textColor = new Color(0.71f, 0.84f, 0.74f);
            hintStyle.wordWrap = true;

            worldLabelStyle = new GUIStyle(GUI.skin.label);
            worldLabelStyle.fontSize = 11;
            worldLabelStyle.fontStyle = FontStyle.Bold;
            worldLabelStyle.alignment = TextAnchor.MiddleCenter;
            worldLabelStyle.normal.textColor = new Color(1f, 0.95f, 0.82f);

            barTexture = Texture2D.whiteTexture;
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawPlayerWorldHealthBar();
            DrawEnemyHealthBars();

            float width = Mathf.Min(650f, Screen.width - 24f);
            Rect panel = new Rect(12f, 12f, width, 206f);

            Color prev = GUI.color;
            GUI.color = new Color(0.06f, 0.10f, 0.09f, 0.93f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = prev;

            string popInfo = villageManager != null
                ? "Aldea: " + villageManager.TotalPopulationWithLeader + " (" + villageManager.VillagerCount + " + Lider)"
                : "Superviviente";
            string kills = combat != null ? "  |  Enemigos derrotados: " + combat.EnemiesDefeated : string.Empty;
            string hudTitle = levelObjective != null ? levelObjective.HudTitle : "ECOSURVIVE";
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, 22f),
                hudTitle + "  |  " + popInfo + kills, titleStyle);

            if (combat != null)
            {
                float hpRatio = Mathf.Clamp01((float)combat.CurrentHealth / combat.maxHealth);
                Rect hpBg = new Rect(panel.x + 14f, panel.y + 34f, 180f, 13f);
                DrawRect(hpBg, new Color(0.22f, 0.08f, 0.08f, 1f));
                DrawRect(new Rect(hpBg.x, hpBg.y, hpBg.width * hpRatio, hpBg.height), GetHealthColor(hpRatio));
                GUI.Label(new Rect(hpBg.xMax + 10f, panel.y + 30f, 140f, 20f),
                    "Salud: " + combat.CurrentHealth + "/" + combat.maxHealth, bodyStyle);

                if (settlementSite != null)
                {
                    string siteState = settlementSite.IsFounded
                        ? "Asentamiento FUNDADO (Edificios: " + settlementSite.BuildingsCount + ")"
                        : "Asentamiento: Sin fundar (usa G para llegar)";
                    GUI.Label(new Rect(hpBg.xMax + 145f, panel.y + 30f, 290f, 20f), siteState, bodyStyle);
                }
            }

            if (player != null && player.Inventory != null)
            {
                ResourceInventory inv = player.Inventory;
                string row1 =
                    "Madera: " + inv.Wood +
                    "  |  Minerales: " + inv.Minerals +
                    "  |  Cereales: " + inv.Cereals +
                    "  |  Agua: " + inv.Water +
                    "  |  Alimentos: " + inv.Food;
                string row2 =
                    "Materiales: " + inv.Materials +
                    "  |  Energia: " + inv.Energy +
                    "  |  Herramientas: " + inv.Tools +
                    "  |  Medicamentos: " + inv.Medicine +
                    "  |  Combustible: " + inv.Fuel;

                GUI.Label(new Rect(panel.x + 14f, panel.y + 54f, panel.width - 28f, 20f), row1, bodyStyle);
                GUI.Label(new Rect(panel.x + 14f, panel.y + 74f, panel.width - 28f, 20f), row2, bodyStyle);

                GUI.Label(new Rect(panel.x + 14f, panel.y + 100f, panel.width - 28f, 36f), BuildContextualStatus(), hintStyle);
            }

            string controls1 = levelObjective != null
                ? levelObjective.ControlsLine1
                : "WASD/Flechas: Mover  |  Espacio/Click: Atacar  |  E: Recoger / Talar / Minar / Cosechar";
            string controls2 = levelObjective != null
                ? levelObjective.ControlsLine2
                : "F: Buscar recurso (BFS/A*)  |  G: Guia al Asentamiento (A*)  |  1/B: Refugio  2: Granero  3: Taller  |  Q/R: Curar";
            GUI.Label(new Rect(panel.x + 14f, panel.y + 144f, panel.width - 28f, 24f), controls1, hintStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 168f, panel.width - 28f, 28f), controls2, hintStyle);
        }

        private string BuildContextualStatus()
        {
            if (levelObjective != null)
                return levelObjective.GetContextualStatus();

            if (combat == null)
                return "Escena antigua cargada: deten Play y haz clic en EcoSurvive > Crear escena base.";

            if (combat.CombatMessageTimer > 0f && !string.IsNullOrEmpty(combat.CombatMessage))
                return combat.CombatMessage;

            if (player.HasRecentMessage)
                return player.LastMessage;

            if (player.NearbyPickup != null)
            {
                ResourcePickup pickup = player.NearbyPickup;
                if (pickup.IsLocked)
                {
                    string enemyName = pickup.guardian != null ? pickup.guardian.DisplayName : "Enemigo";
                    return pickup.DisplayName + " custodiado por " + enemyName + " -> Derrotalo con Espacio/Click";
                }
                return "Presiona E para recoger " + pickup.DisplayName + " (+" + pickup.amount + ")";
            }

            if (player.NearbyNode != null && !player.NearbyNode.IsDepleted)
            {
                HarvestableNode node = player.NearbyNode;
                return "Presiona E para " + node.ActionVerb + " -> +" + node.DisplayName +
                       " (" + node.RemainingCharges + "/" + node.maxCharges + ")";
            }

            if (settlementSite != null && settlementSite.IsPlayerInside(player.transform.position))
            {
                if (settlementSite.HasHostilesNearby(out int hostiles))
                    return "Sitio de Asentamiento amenazado por " + hostiles + " enemigo(s): despeja la zona antes de construir.";

                return "En Sitio de Asentamiento! Construye: [1/B] Refugio (4 Mad, 2 Min) | [2] Granero (3 Mad, 1 Min) | [3] Taller (3 Mad, 3 Min)";
            }

            return "Guia a tus 25 aldeanos: tala arboles, pica minas, cosecha cereales y funda el Asentamiento (tecla G).";
        }

        private void DrawPlayerWorldHealthBar()
        {
            Camera cam = Camera.main;
            if (cam == null || player == null || combat == null)
                return;

            Vector3 worldTop = player.transform.position + new Vector3(0f, 1.72f, 0f);
            Vector3 screen = cam.WorldToScreenPoint(worldTop);
            if (screen.z <= 0f)
                return;

            float guiY = Screen.height - screen.y;
            float barW = 78f;
            float barH = 8f;
            float x = screen.x - barW * 0.5f;

            GUI.Label(new Rect(x - 24f, guiY - 19f, barW + 48f, 18f),
                "Lider (" + combat.CurrentHealth + "/" + combat.maxHealth + ")", worldLabelStyle);
            DrawRect(new Rect(x - 1f, guiY - 1f, barW + 2f, barH + 2f), new Color(0.05f, 0.08f, 0.06f, 0.95f));

            float ratio = Mathf.Clamp01((float)combat.CurrentHealth / combat.maxHealth);
            DrawRect(new Rect(x, guiY, barW * ratio, barH), GetHealthColor(ratio));
        }

        private void DrawEnemyHealthBars()
        {
            Camera cam = Camera.main;
            if (cam == null || cachedEnemies == null)
                return;

            for (int i = 0; i < cachedEnemies.Length; i++)
            {
                EnemyEntity enemy = cachedEnemies[i];
                if (enemy == null || !enemy.IsAlive)
                    continue;

                Vector3 worldTop = enemy.transform.position + new Vector3(0f, 1.45f, 0f);
                Vector3 screen = cam.WorldToScreenPoint(worldTop);
                if (screen.z <= 0f)
                    continue;

                float guiY = Screen.height - screen.y;
                if (screen.x < -60f || screen.x > Screen.width + 60f || guiY < -40f || guiY > Screen.height + 40f)
                    continue;

                float barW = 68f;
                float barH = 7f;
                float x = screen.x - barW * 0.5f;

                GUI.Label(new Rect(x - 22f, guiY - 19f, barW + 44f, 18f), enemy.DisplayName, worldLabelStyle);
                DrawRect(new Rect(x, guiY, barW, barH), new Color(0.12f, 0.08f, 0.08f, 0.9f));

                float ratio = Mathf.Clamp01((float)enemy.CurrentHealth / enemy.maxHealth);
                Color barColor = enemy.faction == EnemyFaction.WildAnimal
                    ? new Color(0.90f, 0.55f, 0.22f, 1f)
                    : new Color(0.86f, 0.24f, 0.24f, 1f);
                DrawRect(new Rect(x, guiY, barW * ratio, barH), barColor);
            }
        }

        private static Color GetHealthColor(float ratio)
        {
            if (ratio > 0.55f)
                return new Color(0.25f, 0.82f, 0.42f, 1f);
            if (ratio > 0.28f)
                return new Color(0.94f, 0.74f, 0.22f, 1f);
            return new Color(0.88f, 0.24f, 0.22f, 1f);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, barTexture);
            GUI.color = prev;
        }
    }
}
