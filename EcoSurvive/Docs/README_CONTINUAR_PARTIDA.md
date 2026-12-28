# EcoSurvive — Guardar y continuar partida

## Qué incorpora

- Guardado de una partida en JSON y lectura desde el menú principal.
- El botón **Continuar partida** solo queda habilitado si existe un guardado válido.
- Volver al menú desde la pausa guarda el nivel actual y su progreso.
- Volver al menú después de completar un nivel guarda el siguiente nivel como destino. Por ejemplo, completar `Level_1` y volver al menú hace que Continuar cargue `Level_2`.
- Se conserva el inventario completo, nombres, avatar, nivel actual, niveles completados, salud y posición del jugador, dirección, zoom de cámara, tiempos del nivel 3, nodos de extracción, recursos sueltos, enemigos, edificios, aldeanos y temporizador/secuencia de encuentros dinámicos del nivel 2.
- También se realiza un guardado automático al salir de la aplicación o al suspenderla mientras se está jugando.
- Se crea una copia de respaldo `.bak` del guardado anterior y se intenta recuperar si el JSON principal no se puede leer.

## Instalación

1. Hacé una copia de seguridad del proyecto.
2. Descomprimí este ZIP en la raíz del proyecto Unity.
3. Aceptá combinar la carpeta `Assets` y reemplazar los scripts existentes.
4. Esperá a que Unity termine de compilar.
5. No es necesario regenerar escenas ni modificar Build Settings.

## Archivos incluidos

- `GameSession.cs`
- `ResourceInventory.cs`
- `Resources/HarvestableNode.cs`
- `ResourcePickup.cs`
- `Combat/PlayerCombat.cs`
- `Combat/EnemyEntity.cs`
- `Combat/ResourceEncounterSpawner.cs`
- `Building/SettlementSite.cs`
- `LevelObjectiveController.cs`
- `IsoPlayerController.cs`
- `CameraFollow2D.cs`
- `MenuPrincipalController.cs`

## Dónde se guarda el JSON

Se utiliza `Application.persistentDataPath/Saves/EcoSurvive_Save.json`. Es la ubicación persistente de Unity para datos de usuario y evita escribir dentro de la carpeta de instalación del juego.

La ruta completa se imprime en la consola de Unity cada vez que se guarda correctamente. En Windows suele estar dentro de `AppData/LocalLow/<Empresa>/<Producto>/Saves/`. La ruta exacta depende de la configuración de la aplicación y de cada PC.

El archivo `.json` es portable: para mover la partida a otra PC, copiá `EcoSurvive_Save.json` a la carpeta `Saves` correspondiente de esa instalación. La otra PC debe ejecutar una versión del juego compatible con la versión del guardado. No se debe copiar a `Assets` ni a `StreamingAssets`.

## Pruebas recomendadas

### 1. Guardar progreso incompleto

1. Iniciá una partida nueva y entrá a `Level_1`.
2. Recolectá, por ejemplo, 4 maderas y 3 piedras.
3. Presioná `P` y elegí volver al menú principal, confirmando el guardado.
4. En el menú principal, **Continuar partida** debe estar habilitado.
5. Continuá: debe cargar `Level_1`, con los mismos nombres, inventario, posición y estado de nodos/recursos.

### 2. Guardar al completar un nivel

1. Completá `Level_1`.
2. En el popup de nivel completado, elegí volver al menú y confirmar.
3. En el menú, seleccioná **Continuar partida**.
4. Debe iniciar `Level_2`, conservando los recursos acumulados.

### 3. Otros niveles

- En `Level_2`, probá guardar con encuentros activos y comprobar que no aparezcan encuentros duplicados al continuar.
- En `Level_3`, guardá fuera del menú de pausa y comprobá que el temporizador/oleadas retomen el progreso guardado.
- En `Level_4`, construí uno o más edificios, guardá y comprobá sus posiciones y cantidades al continuar.

## Alcance y consideraciones

- Esta versión guarda los estados y sistemas que ya existen en el proyecto. Los sistemas futuros (mejoras, nuevas misiones, tecnologías o estados adicionales de edificios) deberán agregarse al modelo de guardado cuando se implementen.
- La IA reconstruye sus rutas después de cargar; no se guardan los waypoints internos de navegación ni los estados transitorios de animación/ataque.
- El sistema usa un único archivo de partida. Iniciar una **Nueva partida** reemplaza el guardado anterior.
- Si un JSON está dañado o tiene una versión de esquema incompatible, Continuar se deshabilita en lugar de cargar datos incompletos. Si existe una copia `.bak` válida, se intenta recuperar automáticamente.
