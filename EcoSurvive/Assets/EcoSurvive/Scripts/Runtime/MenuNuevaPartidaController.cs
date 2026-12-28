using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSurvive
{
    /// <summary>
    /// Recoge los datos iniciales y comienza una sesion nueva en Level_1.
    /// </summary>
    public class MenuNuevaPartidaController : MonoBehaviour
    {
        [Header("Campos del menu")]
        public InputField playerNameInput;
        public InputField villageNameInput;
        public Text validationMessage;

        [Header("Avatar disponible")]
        public string selectedAvatarId = GameSession.DefaultAvatarId;

        private const int MaxNameLength = 24;

        private void Start()
        {
            ShowMessage(string.Empty);
        }

        public void StartNewGame()
        {
            string playerName = NormalizeName(playerNameInput != null ? playerNameInput.text : null);
            string villageName = NormalizeName(villageNameInput != null ? villageNameInput.text : null);

            if (playerName.Length == 0)
            {
                ShowMessage("Ingresá el nombre de tu personaje.");
                FocusInput(playerNameInput);
                return;
            }

            if (villageName.Length == 0)
            {
                ShowMessage("Ingresá el nombre de tu aldea.");
                FocusInput(villageNameInput);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded("Level_1"))
            {
                ShowMessage("No se encuentra Level_1 en Build Settings. Revisá la configuración de escenas.");
                Debug.LogError("EcoSurvive: Level_1 no esta agregado a Build Settings.");
                return;
            }

            GameSession.BeginNewGame(playerName, villageName, selectedAvatarId);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level_1");
        }

        public void GoBackToMainMenu()
        {
            Time.timeScale = 1f;

            if (!Application.CanStreamedLevelBeLoaded("Menu_principal"))
            {
                Debug.LogError("EcoSurvive: Menu_principal no esta agregado a Build Settings.");
                ShowMessage("No se pudo volver al menú principal.");
                return;
            }

            SceneManager.LoadScene("Menu_principal");
        }

        private void ShowMessage(string message)
        {
            if (validationMessage == null)
                return;

            validationMessage.text = message;
            validationMessage.enabled = !string.IsNullOrEmpty(message);
        }

        private static string NormalizeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            string result = value.Trim();
            if (result.Length > MaxNameLength)
                result = result.Substring(0, MaxNameLength).Trim();

            return result;
        }

        private static void FocusInput(InputField input)
        {
            if (input == null || UnityEngine.EventSystems.EventSystem.current == null)
                return;

            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(input.gameObject);
            input.ActivateInputField();
        }
    }
}
