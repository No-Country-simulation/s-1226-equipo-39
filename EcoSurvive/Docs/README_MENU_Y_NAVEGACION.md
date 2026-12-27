# EcoSurvive — Menú principal y navegación entre niveles

Este parche agrega la escena `Menu_principal` y los botones de navegación al popup de nivel completado.

## Qué incluye

- `Assets/EcoSurvive/Art/UI/Menu_principal_background.png`
  - Imagen visual de referencia incluida en `Doc. Extras/Implementar cosas de UX_UI.docx`.
- `Assets/EcoSurvive/Scripts/Runtime/MenuPrincipalController.cs`
  - Acción funcional del botón **Nueva partida**.
- `Assets/EcoSurvive/Scripts/Editor/EcoSurviveMenuSceneCreator.cs`
  - Generador de la escena `Menu_principal`, su Canvas, EventSystem y zonas interactivas.
  - Añade `Menu_principal` como primera escena de Build Settings y conserva las escenas existentes.
- `Assets/EcoSurvive/Scripts/Runtime/LevelObjectiveController.cs`
  - Popup de nivel completado con botones de navegación.
  - Pausa el nivel al completarlo y restaura el tiempo antes de cambiar de escena.

No reemplaza ni regenera `EcoSurvive_Prototipo` ni las escenas `Level_1` a `Level_4`.

## Instalación

1. Hacé una copia de seguridad del proyecto.
2. Descomprimí este ZIP en la **raíz del proyecto Unity** y aceptá combinar la carpeta `Assets`.
3. El archivo `LevelObjectiveController.cs` reemplaza la versión existente. Su `.meta` conserva el GUID original.
4. Esperá que Unity importe los archivos y termine de compilar.
5. En el menú superior de Unity, ejecutá:
   `EcoSurvive > UX-UI > Crear Menu_principal`
6. Unity generará `Assets/EcoSurvive/Scenes/Menu_principal.unity`, la abrirá y la agregará como primera escena de Build Settings.
7. Presioná Play.

> Si Unity pregunta si querés guardar cambios de la escena abierta antes de crear el menú, guardá los cambios que quieras conservar o cancelá y hacé una copia de seguridad antes de continuar.

## Funcionamiento

### Menú principal

- **Nueva partida**: carga `Level_1`.
- **Continuar partida**: visible, pero desactivado hasta implementar el guardado/cargado de partidas.
- **Configuración**, **Cómo jugar** y **Créditos**: quedan como elementos visuales de la referencia, sin acciones todavía.

La referencia visual contiene el panel, los textos y los botones dibujados en la imagen. El generador crea un Canvas y botones transparentes independientes sobre esas zonas para que la interacción sea real y editable. El arte se mantiene con su proporción original y se adapta a la pantalla.

El EventSystem usa `InputSystemUIInputModule`, porque este proyecto tiene activo el nuevo Input System.

### Popup de nivel completado

Los botones aparecen en una fila:

- **Menú principal** (izquierda): carga `Menu_principal`.
- **Continuar** (derecha):
  - `Level_1` → `Level_2`
  - `Level_2` → `Level_3`
  - `Level_3` → `Level_4`
- En `Level_4`, el botón derecho dice **Repetir nivel** porque todavía no existe un quinto nivel.

Al completarse un nivel, el tiempo del juego se pausa para que los enemigos y otros sistemas no sigan actuando detrás del popup. Al elegir un destino, el tiempo vuelve a la normalidad antes de cargar la escena.

## Pruebas recomendadas

1. Abrir `Menu_principal` y pulsar Play.
2. Pulsar **Nueva partida** y comprobar que carga `Level_1`.
3. Completar el objetivo de Level 1 y comprobar que:
   - **Menú principal** vuelve a `Menu_principal`.
   - **Continuar** carga `Level_2`.
4. Repetir la prueba de navegación desde Level 2 y Level 3.
5. Verificar que la primera escena de Build Settings sea `Menu_principal`.

## Fuera de alcance por ahora

No se implementa la continuación de una partida guardada, JSON, recuperación de inventario/posición, configuración de opciones, tutorial ni créditos. El botón de continuar partida queda reservado para esa próxima tarea.
