# EcoSurvive - Checklist QA del primer prototipo

> **Estado de revision (pre-Play Mode):** Se revisaron scripts, escena YAML y `EditorBuildSettings.asset`. Las casillas `[ ]` permanecen pendientes de ejecucion manual dentro de Unity Editor (Play Mode) y en una Build compilada.

## Inicio

- [ ] La escena `EcoSurvive_Prototipo` abre sin errores. *(Revisada en YAML; `EcoSurvive_Prototipo.unity` configurada como indice `0` en `ProjectSettings/EditorBuildSettings.asset` y `SampleScene` deshabilitada).*
- [ ] Al presionar Play se ve el escenario, el personaje y el HUD.
- [ ] No aparecen errores rojos en la consola.

## Movimiento y camara

- [ ] W, A, S, D mueven al personaje en las cuatro direcciones isometricas. *(Verificado en codigo: `IsoPlayerController.ReadMovementInput()`).*
- [ ] Las flechas producen el mismo resultado. *(Verificado en codigo: `leftArrowKey`, `rightArrowKey`, `downArrowKey`, `upArrowKey`).*
- [ ] Mantener dos teclas no hace que el movimiento diagonal sea mas rapido. *(Verificado en codigo: normalizacion `if (movement.sqrMagnitude > 1f) movement.Normalize();`).*
- [ ] La camara sigue al personaje sin saltos bruscos. *(Bug corregido: `CameraFollow2D.target` asignado al `Transform` del jugador en `EcoSurvive_Prototipo.unity` y `EcoSurviveSceneCreator.cs`, mas respaldo automatico por tag `Player` en `Start()`).*
- [ ] El personaje se dibuja delante o detras de los elementos del entorno segun su posicion vertical. *(Verificado en codigo: `SortByY` en jugador, obstaculos, decoraciones y pickups).*
- [ ] El personaje no puede salirse de los bordes del mapa isometrico. *(Agregado: `ClampToIsometricBounds` en `IsoPlayerController.cs` y `EdgeCollider2D` perimetral en `EcoSurviveSceneCreator.cs`).*

## Recoleccion e inventario

- [ ] El jugador puede acercarse a un recurso de agua y recogerlo con E.
- [ ] El contador de Agua aumenta por la cantidad indicada.
- [ ] El jugador puede recoger alimentos y materiales.
- [ ] El recurso desaparece despues de recogerlo.
- [ ] Presionar E lejos de un recurso no cambia el inventario.
- [ ] Presionar E una segunda vez no vuelve a sumar un recurso ya recogido. *(Reforzado en codigo: bandera `collected` y desactivacion inmediata del `Collider2D` en `ResourcePickup.Collect()`).*

## Regresion basica

- [ ] Los colliders de rocas y arboles bloquean el paso.
- [ ] La consola sigue limpia luego de caminar y recolectar varios recursos.
- [ ] La escena tambien funciona desde una build de prueba, no solamente desde Play Mode. *(Build Settings corregido: `EcoSurvive_Prototipo.unity` es ahora la escena inicial).*
