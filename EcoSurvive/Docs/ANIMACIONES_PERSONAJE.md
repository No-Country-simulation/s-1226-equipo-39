# EcoSurvive - Animaciones del superviviente

## Que se incorporo

El proyecto original contiene un unico sprite estatico `survivor_idle.png` (64x96 px). No hay spritesheets, rig, Animator Controller ni clips previos. Para no inventar cuadros completos que no existen, esta primera entrega usa animacion 2D mixta: un ciclo de cuatro cuadros para caminar, movimiento procedural del cuerpo y overlays pixel-art de herramientas/objetos para los gestos.

`SurvivorAnimationController.cs` se agrega automaticamente al jugador desde `IsoPlayerController`, tanto en `EcoSurvive_Prototipo` como en `Level_1` a `Level_4`. No hace falta modificar manualmente cada escena. Las imagenes auxiliares estan en `Assets/EcoSurvive/Art/Resources/` y usan Point filtering / 64 PPU.

## Las diez animaciones

| # | Estado | Activacion | Comportamiento actual |
|---|---|---|---|
| 1 | Movimiento | WASD / flechas | Ciclo pixel-art de cuatro cuadros (piernas), rebote vertical corto y compresion alternada. La direccion horizontal conserva el flip actual. |
| 2 | Talar | E cerca de un arbol | Hacha en mano, inclinacion del cuerpo y golpe descendente. |
| 3 | Minar | E cerca de una mina | Pico en mano y golpe mas amplio/pesado. |
| 4 | Combate | Espacio o click izquierdo | Arma en mano y barrido de ataque. Se reproduce tambien cuando el ataque no conecta. |
| 5 | Recoger | E cerca de un pickup | Gesto de agacharse con bolsa; sirve para cualquier `ResourcePickup`, incluidas piedras sueltas. |
| 6 | Beber | T (prueba visual) | Cantimplora hacia la boca y leve inclinacion. No consume agua: el proyecto todavia no tiene sed/hidratacion. |
| 7 | Curarse | Q cuando hay medicina y salud faltante | Botiquin visible y gesto de curacion. Solo se reproduce si el consumo se realiza. |
| 8 | Construir | B/1, 2 o 3 al construir correctamente | Martillo y golpes breves despues de confirmar/instanciar el edificio. |
| 9 | Mejorar | U (prueba visual) | Llave/herramienta y pulso de trabajo. La mejora real de edificios aun no existe; U solo prueba la animacion. |
| 10 | Idle | Personaje quieto | Respiracion sutil y parpadeo aleatorio. Evita el aspecto de estatua sin llamar demasiado la atencion. |

## Decision para construir

La animacion se dispara al confirmar y colocar el edificio, no durante una previsualizacion. El sistema actual `SettlementSite.TryBuild()` construye de forma inmediata y no tiene fantasma/preview de colocacion. Cuando se implemente un `BuildingGhost`, conviene reservar otra animacion para el modo de colocacion (por ejemplo, sostener plano/herramienta) y mantener `Build` para el momento de confirmar.

## Arquitectura para ampliar

- `SurvivorAnimationController` expone metodos `PlayChop()`, `PlayMine()`, `PlayAttack()`, `PlayPickup()`, `PlayDrink()`, `PlayHeal()`, `PlayBuild()` y `PlayUpgrade()`. Los sistemas de juego solo avisan la accion; no conocen detalles de sprites, tiempos ni poses.
- `EcoSpriteMotion` es un componente generico para sprites ambientales: sway, flotacion, respiracion, pulsos e impactos. Para objetos con collider, asignar `visual` a un hijo que contenga el SpriteRenderer, asi se mueve el arte sin desplazar la colision o la celda logica.
- `SortByY` ahora puede ordenar un SpriteRenderer hijo cuando el renderer original del jugador queda deshabilitado por la jerarquia visual.
- Las futuras animaciones completas pueden sustituir el render procedural por un Animator Controller/spritesheets conservando los mismos puntos de entrada. Para 4/8 direcciones reales se necesitaran frames por direccion; hoy el sprite solo permite espejar horizontalmente.

## Prueba manual

1. Abrir `EcoSurvive_Prototipo` o uno de los niveles y presionar Play.
2. Caminar con WASD/flechas y detenerse: verificar rebote y respiracion; esperar el parpadeo.
3. Acercarse a un arbol/mina/pickup y presionar E.
4. Atacar con Espacio o click.
5. Con salud incompleta y medicina en inventario, presionar Q.
6. En Level_4, construir con B/1, 2 o 3 despues de reunir recursos.
7. Presionar T y U para probar beber y mejorar sin depender de mecanicas aun inexistentes.

## Limites conocidos

Unity no esta disponible en este entorno, por lo que no se pudo ejecutar Play Mode ni compilar una build. La animacion de cuerpo es procedural sobre el sprite original, no una animacion cuadro a cuadro de brazos/piernas. T y U son entradas temporales de prueba; la primera no modifica el inventario y la segunda no sube niveles de edificios.
