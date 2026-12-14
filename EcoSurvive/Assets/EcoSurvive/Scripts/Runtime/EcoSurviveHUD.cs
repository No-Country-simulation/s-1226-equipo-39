using UnityEngine;

namespace EcoSurvive
{
    /// <summary>
    /// HUD temporal para probar el loop de exploracion/recoleccion.
    /// La UX/UI final puede reemplazar este componente por Canvas y prefabs propios.
    /// </summary>
    public class EcoSurviveHUD : MonoBehaviour
    {
        public IsoPlayerController player;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle hintStyle;

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 18;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.91f, 0.93f, 0.83f);

            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.fontSize = 15;
            bodyStyle.normal.textColor = new Color(0.79f, 0.86f, 0.78f);

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.fontSize = 13;
            hintStyle.normal.textColor = new Color(0.66f, 0.76f, 0.67f);
            hintStyle.wordWrap = true;
        }

        private void OnGUI()
        {
            EnsureStyles();

            Rect panel = new Rect(16f, 16f, Mathf.Min(390f, Screen.width - 32f), 132f);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.07f, 0.11f, 0.10f, 0.94f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = previousColor;

            GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, panel.width - 36f, 26f), "ECOSURVIVE  /  PROTOTIPO", titleStyle);

            if (player != null && player.Inventory != null)
            {
                ResourceInventory inventory = player.Inventory;
                string resources = "Agua: " + inventory.Water + "     Alimentos: " + inventory.Food + "     Materiales: " + inventory.Materials;
                GUI.Label(new Rect(panel.x + 18f, panel.y + 48f, panel.width - 36f, 24f), resources, bodyStyle);

                string hint = "WASD / Flechas: mover    |    E: recoger recurso cercano";
                ResourcePickup nearby = player.GetNearbyPickup();
                if (player.HasRecentMessage)
                    hint = "Recolectado: " + player.LastMessage;
                else if (nearby != null)
                    hint = "E: recoger " + nearby.DisplayName + " ( +" + nearby.amount + " )";

                GUI.Label(new Rect(panel.x + 18f, panel.y + 82f, panel.width - 36f, 40f), hint, hintStyle);
            }
            else
            {
                GUI.Label(new Rect(panel.x + 18f, panel.y + 48f, panel.width - 36f, 24f), "WASD / Flechas: mover    |    E: recoger", bodyStyle);
            }
        }
    }
}
