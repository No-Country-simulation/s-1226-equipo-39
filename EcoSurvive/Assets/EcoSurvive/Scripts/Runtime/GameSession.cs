using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSurvive
{
    /// <summary>
    /// Datos de la partida actual. Se mantienen entre escenas y están formateados
    /// con campos serializables para poder guardarse luego mediante JsonUtility.
    /// En esta etapa NO se escribe ningun archivo JSON en disco.
    /// </summary>
    [Serializable]
    public class GameSessionData
    {
        public string playerName = "Superviviente";
        public string villageName = "Nueva aldea";
        public string avatarId = GameSession.DefaultAvatarId;
        public int currentLevel = 1;
        public string createdAtUtc;
        public GameResourceSnapshot resources = new GameResourceSnapshot();
    }

    /// <summary>
    /// Instantanea serializable del inventario. Se actualiza en memoria a medida
    /// que cambia ResourceInventory y sera reutilizable por el futuro guardado JSON.
    /// </summary>
    [Serializable]
    public class GameResourceSnapshot
    {
        public int water;
        public int food;
        public int materials;
        public int energy;
        public int tools;
        public int medicine;
        public int fuel;
        public int wood;
        public int minerals;
        public int cereals;

        public void CopyFrom(ResourceInventory inventory)
        {
            if (inventory == null)
                return;

            water = inventory.Water;
            food = inventory.Food;
            materials = inventory.Materials;
            energy = inventory.Energy;
            tools = inventory.Tools;
            medicine = inventory.Medicine;
            fuel = inventory.Fuel;
            wood = inventory.Wood;
            minerals = inventory.Minerals;
            cereals = inventory.Cereals;
        }
    }

    /// <summary>
    /// Sesion persistente entre Menu_nueva_partida y los cuatro niveles.
    /// DontDestroyOnLoad evita perder nombre, aldea, avatar y datos del inventario
    /// al cambiar de escena. El guardado permanente se implementara mas adelante.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public const string DefaultAvatarId = "survivor_default";

        public static GameSession Instance { get; private set; }

        [SerializeField] private GameSessionData data = new GameSessionData();
        public GameSessionData Data { get { return data; } }

        private ResourceInventory subscribedInventory;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (data == null)
                data = new GameSessionData();

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeInventory();
            Instance = null;
        }

        /// <summary>
        /// Crea o reinicia los datos al comenzar una partida nueva.
        /// Si ya habia una sesion en memoria, se reutiliza el mismo objeto.
        /// </summary>
        public static GameSession BeginNewGame(string playerName, string villageName, string avatarId)
        {
            GameSession session = Instance;
            if (session == null)
            {
                GameObject sessionObject = new GameObject("GameSession");
                session = sessionObject.AddComponent<GameSession>();
            }

            session.data = new GameSessionData
            {
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Superviviente" : playerName.Trim(),
                villageName = string.IsNullOrWhiteSpace(villageName) ? "Nueva aldea" : villageName.Trim(),
                avatarId = string.IsNullOrWhiteSpace(avatarId) ? DefaultAvatarId : avatarId,
                currentLevel = 1,
                createdAtUtc = DateTime.UtcNow.ToString("o"),
                resources = new GameResourceSnapshot()
            };

            session.UnsubscribeInventory();
            return session;
        }

        /// <summary>
        /// Devuelve una representacion JSON en memoria para pruebas futuras.
        /// No crea ni escribe archivos.
        /// </summary>
        public string GetJsonSnapshot(bool prettyPrint = true)
        {
            if (data == null)
                data = new GameSessionData();

            CaptureCurrentResources();
            return JsonUtility.ToJson(Data, prettyPrint);
        }

        public void CaptureCurrentResources()
        {
            if (data == null || subscribedInventory == null)
                return;

            if (data.resources == null)
                data.resources = new GameResourceSnapshot();

            data.resources.CopyFrom(subscribedInventory);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            int levelNumber;
            if (TryGetLevelNumber(scene.name, out levelNumber) && data != null)
                data.currentLevel = levelNumber;

            SubscribeToActivePlayerInventory();
        }

        private void SubscribeToActivePlayerInventory()
        {
            UnsubscribeInventory();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            subscribedInventory = player.GetComponent<ResourceInventory>();
            if (subscribedInventory == null)
                return;

            subscribedInventory.Changed += HandleInventoryChanged;
            CaptureCurrentResources();
        }

        private void HandleInventoryChanged()
        {
            CaptureCurrentResources();
        }

        private void UnsubscribeInventory()
        {
            if (subscribedInventory != null)
                subscribedInventory.Changed -= HandleInventoryChanged;

            subscribedInventory = null;
        }

        private static bool TryGetLevelNumber(string sceneName, out int levelNumber)
        {
            levelNumber = 0;
            const string prefix = "Level_";
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            return int.TryParse(sceneName.Substring(prefix.Length), out levelNumber) &&
                   levelNumber >= 1 && levelNumber <= 4;
        }
    }
}
