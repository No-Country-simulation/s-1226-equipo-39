using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSurvive
{
    /// <summary>
    /// Acciones del menu principal. La continuacion de partidas guardadas
    /// queda reservada para una futura implementacion.
    /// </summary>
    public class MenuPrincipalController : MonoBehaviour
    {
        public void StartNewGame()
        {
            Time.timeScale = 1f;

            if (!Application.CanStreamedLevelBeLoaded("Level_1"))
            {
                Debug.LogError("No se encuentra Level_1 en Build Settings. " +
                    "Ejecuta EcoSurvive > UX-UI > Crear Menu_principal.");
                return;
            }

            SceneManager.LoadScene("Level_1");
        }
    }
}
