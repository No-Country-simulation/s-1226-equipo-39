using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSurvive.EditorTools
{
    /// <summary>
    /// Repara las referencias de sprites del LevelObjectiveController de Level_2
    /// sin reemplazar la escena ni tocar el resto de sus objetos.
    /// </summary>
    public static class EcoSurviveFoodRestoreSetup
    {
        private const string ArtPath = "Assets/EcoSurvive/Art/";

        [MenuItem("EcoSurvive/Correcciones/Asignar sprites de restauracion en Level_2", false, 20)]
        public static void AssignLevel2RestoreSprites()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detene Play Mode antes de corregir la escena.", "Aceptar");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.name != "Level_2")
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Primero abre la escena Level_2 y luego ejecuta esta correccion.", "Aceptar");
                return;
            }

            LevelObjectiveController objective = Object.FindAnyObjectByType<LevelObjectiveController>();
            if (objective == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "No se encontro LevelObjectiveController en la escena Level_2.", "Aceptar");
                return;
            }

            Sprite food = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "pickup_food.png");
            Sprite wildAnimal = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "enemy_wild_animal.png");
            Sprite rebelThief = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "enemy_rebel_thief.png");

            if (food == null || wildAnimal == null || rebelThief == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "No se pudieron cargar todos los sprites. Revisa Assets/EcoSurvive/Art y sus importaciones como Sprite.", "Aceptar");
                return;
            }

            Undo.RecordObject(objective, "Asignar sprites de restauracion Level_2");
            objective.foodSprite = food;
            objective.wildAnimalSprite = wildAnimal;
            objective.rebelThiefSprite = rebelThief;
            EditorUtility.SetDirty(objective);
            EditorSceneManager.MarkSceneDirty(activeScene);

            if (!EditorSceneManager.SaveScene(activeScene))
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "No se pudo guardar Level_2. Guarda la escena manualmente y vuelve a intentarlo.", "Aceptar");
                return;
            }

            EditorUtility.DisplayDialog("EcoSurvive",
                "Level_2 corregido. Se asignaron los sprites de comida, animal y ladron. No hace falta regenerar la escena.", "Listo");
        }
    }
}
