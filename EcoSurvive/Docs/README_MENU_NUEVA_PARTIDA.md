# EcoSurvive - Menu_nueva_partida

## Que incorpora

- La opcion **Nueva partida** de `Menu_principal` ahora abre `Menu_nueva_partida`.
- La nueva escena tiene un Canvas adaptable, fondo del menu principal, formulario para nombre del jugador y nombre de la aldea, vista previa del avatar actual y botones Volver / Comenzar.
- Los nombres son obligatorios y admiten hasta 24 caracteres.
- Al comenzar se crea una `GameSession` persistente y se carga `Level_1`.
- Los datos de sesion se mantienen entre cambios de escena y ya incluyen `playerName`, `villageName`, `avatarId`, `currentLevel` y una instantanea serializable de los diez recursos.
- `currentLevel` se actualiza al cargar `Level_1` a `Level_4`; la instantanea de recursos se actualiza cuando cambia `ResourceInventory`.
- Los datos se pueden convertir a JSON en memoria con `GameSession.GetJsonSnapshot()`, pero **todavia no se escribe ningun archivo JSON en disco**.

## Instalacion

1. Hace una copia de seguridad del proyecto.
2. Descomprime este ZIP en la raiz del proyecto Unity y acepta combinar `Assets`.
3. Espera a que Unity termine de compilar.
4. En Unity, ejecuta **EcoSurvive > UX-UI > Crear Menu_nueva_partida**.
5. Se genera `Assets/EcoSurvive/Scenes/Menu_nueva_partida.unity` y se agrega a Build Settings despues de `Menu_principal`.
6. Ejecuta el juego desde `Menu_principal` y prueba **Nueva partida**.

El generador no reemplaza `Menu_principal` ni `Level_1` a `Level_4`. Solo crea una escena nueva. Tambien actualiza `MenuPrincipalController.cs` para que el boton existente navegue a la nueva pantalla.

## Sobre el avatar

El proyecto actualmente contiene un unico personaje con su conjunto de animaciones. Por eso esta pantalla muestra el avatar disponible, pero no inventa opciones hombre/mujer que usarian el mismo sprite. El identificador guardado es `survivor_default`; cuando existan otros avatares con sprites y animaciones completos, se podra incorporar un selector sin cambiar el modelo general de sesion.

## Notas

- `GameSession` utiliza `DontDestroyOnLoad`, por lo que los nombres y los recursos viven en memoria mientras dura la partida abierta.
- Volver al menu principal no crea un guardado permanente.
- La funcionalidad **Continuar partida**, la escritura/carga del JSON y la restauracion de objetivos/posicion quedan expresamente para la etapa posterior.
- Si Unity muestra errores de compilacion, no ejecutes el generador hasta corregirlos.
