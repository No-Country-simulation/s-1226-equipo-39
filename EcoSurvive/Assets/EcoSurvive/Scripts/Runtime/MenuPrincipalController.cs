using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSurvive
{
    /// <summary>
    /// Acciones del menu principal. Una nueva partida primero pasa por
    /// Menu_nueva_partida para recoger los datos iniciales del jugador.
    /// </summary>
    public class MenuPrincipalController : MonoBehaviour
    {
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
    }
}
