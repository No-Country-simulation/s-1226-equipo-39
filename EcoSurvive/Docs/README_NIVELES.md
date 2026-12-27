# EcoSurvive - Generador de escenas Level_1 a Level_4

Este parche agrega un generador de escenas para el proyecto Unity 6.0.7f1. No reemplaza ni modifica `EcoSurvive_Prototipo.unity`.

## Instalacion

1. Hacer una copia de seguridad del proyecto.
2. Copiar la carpeta `Assets/EcoSurvive/Scripts` de este paquete dentro de `Assets/EcoSurvive/Scripts` del proyecto, combinando las carpetas.
3. El unico archivo existente que se reemplaza es `Runtime/EcoSurviveHUD.cs`. El cambio solo activa el HUD de objetivos cuando encuentra `LevelObjectiveController`; sin ese componente mantiene el comportamiento y los textos del prototipo.
4. Los archivos nuevos son `Runtime/LevelObjectiveController.cs` y `Editor/EcoSurviveLevelSceneCreator.cs`.
5. Cuando Unity termine de compilar, abrir el menu **EcoSurvive > Niveles > Crear las 4 escenas**.
6. Confirmar la regeneracion si Unity avisa que ya existen escenas Level_1 a Level_4.
7. El generador crea `Assets/EcoSurvive/Scenes/Level_1.unity` hasta `Level_4.unity` y las agrega a Build Settings.
8. `Level_1` queda seleccionada en la ventana Project. Abrila con doble clic para probarla.

El generador crea escenas nuevas desde cero utilizando los sprites y componentes que ya existen. Las crea en modo aditivo y nunca abre, modifica, cierra ni guarda encima de `EcoSurvive_Prototipo`, aunque esa escena permanezca abierta. Tampoco deja Level_1 cargada al mismo tiempo que Prototipo, para evitar que se ejecuten dos jugadores y dos cámaras al pulsar Play.

## Contenido de los niveles

- **Level_1**: mapa de 29 x 29 celdas, todo el suelo usa `tile_grass`; campamento con refugio ya construido; sin aldeanos ni enemigos; seis nodos de madera y seis de piedra/minerales; objetivo de reunir 5 de cada uno y regresar al edificio.
- **Level_2**: mapa de 31 x 31 con la paleta seca/tierra disponible; cuatro animales salvajes; al derrotarlos dejan 4 alimentos; objetivo de recoger 10 alimentos. Se reutilizan `PlayerCombat`, `EnemyEntity` y `ResourcePickup`.
- **Level_3**: mapa de 33 x 33 con predominio de tierra y ruinas; campamento; oleadas de enemigos y contador de defensa de 3 minutos. El reloj avanza mientras el jugador permanece dentro del radio del asentamiento.
- **Level_4**: mapa de 31 x 31, sitio de construcción, nodos de madera y piedra y sistema `SettlementSite`; se pueden construir Refugio, Granero y Taller usando B/1, 2 y 3.

## Aclaraciones del documento

`Niveles.txt` especifica literalmente "Ambiente 2" para el nivel 2, "Ambiente distinto" para el 3 y solamente "Construcción" para el 4. No define más detalles de esos biomas ni una condición de victoria para el nivel 4. Por eso esos tres escenarios son una primera propuesta con los sprites y las mecánicas que ya hay en `Assets/EcoSurvive/Art`; el nivel 4 queda como escenario abierto de construcción, sin inventar una condición de victoria.

## Sistemas reutilizados

- `IsoPlayerController`, `CameraFollow2D`, `SortByY`
- `ResourceInventory`, `HarvestableNode`, `ResourcePickup`
- `PlayerCombat`, `EnemyEntity`
- `SettlementSite`
- `EcoSurviveHUD`

`LevelObjectiveController.cs` agrega la lógica y el HUD de objetivos específico de cada nivel.

## Notas

- Los cuatro niveles se agregan al principio de Build Settings y quedan habilitados. La escena prototipo permanece en Build Settings, sin cambios de contenido.
- La corrección de `HarvestableNode` libera también las celdas de las minas agotadas, igual que ya hacía con los árboles, para evitar que el mapa lógico las siga considerando bloqueadas.
- No pude ejecutar Unity dentro de este entorno. El generador está preparado para ejecutarse desde el Editor de Unity; después de importarlo conviene revisar la Console y probar cada nivel.
