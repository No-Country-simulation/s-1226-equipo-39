using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSurvive
{
    /// <summary>
    /// Acciones del menú principal: nueva partida y reanudacion desde el JSON local.
    /// </summary>
    public class MenuPrincipalController : MonoBehaviour
    {
        private Button continueButton;

        private void Start()
        {
            GameObject continueObject = GameObject.Find("BTN - Continuar partida");
            if (continueObject != null)
            {
                continueButton = continueObject.GetComponent<Button>();
                if (continueButton != null)
                {
                    continueButton.onClick.RemoveListener(ContinueGame);
                    continueButton.onClick.AddListener(ContinueGame);
                    continueButton.interactable = GameSession.HasValidSaveFile();
                }
            }
            else
            {
                Debug.LogWarning("EcoSurvive: no se encontro el boton 'BTN - Continuar partida' en Menu_principal.");
            }
        }

        public void StartNewGame()
        {
            Time.timeScale = 1f;

            if (!Application.CanStreamedLevelBeLoaded("Menu_nueva_partida"))
            {
                Debug.LogError("No se encuentra Menu_nueva_partida en Build Settings. " +
                    "Ejecuta EcoSurvive > UX-UI > Crear Menu_nueva_partida.");
                return;
            }

            SceneManager.LoadScene("Menu_nueva_partida");
        }

        public void ContinueGame()
        {
            GameSession session;
            string error;
            if (!GameSession.TryLoadSavedGame(out session, out error))
            {
                Debug.LogError("EcoSurvive: " + error);
                if (continueButton != null)
                    continueButton.interactable = false;
                return;
            }

            string destination = "Level_" + session.Data.currentLevel;
            if (!Application.CanStreamedLevelBeLoaded(destination))
            {
                Debug.LogError("EcoSurvive: el nivel guardado '" + destination +
                    "' no esta incluido en Build Settings.");
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(destination);
        }
    }
}
