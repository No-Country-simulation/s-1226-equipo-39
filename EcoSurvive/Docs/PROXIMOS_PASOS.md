# Siguiente alcance sugerido

El documento de concepto propone este ciclo general:

**Explorar -> Recolectar -> Administrar -> Construir -> Mejorar -> Desbloquear -> Enfrentar eventos -> Progresar.**

La escena de este paquete cubre un primer recorte: explorar, recolectar tres recursos y visualizar sus cantidades.

## Orden recomendado para el equipo de desarrollo

1. **Cerrar el control del personaje:** movimiento, colisiones, animaciones y limites del mapa.
2. **Consolidar recursos:** definir datos de cada recurso, cantidades, puntos de recoleccion y reglas de respawn (si se decide que existan).
3. **Primera construccion:** permitir colocar una instalacion sencilla consumiendo materiales.
4. **Persistencia:** guardar y cargar inventario y estado de la partida.
5. **Progresion:** agregar una mision corta que conecte recoleccion y construccion.

## Separacion de responsabilidades

- `IsoPlayerController`: entrada, desplazamiento e interaccion del personaje.
- `ResourceInventory`: estado de cantidades recolectadas.
- `ResourcePickup`: comportamiento de cada recurso del escenario.
- `CameraFollow2D`: seguimiento de camara.
- `EcoSurviveHUD`: HUD provisorio, reemplazable por la interfaz final.

La tester puede empezar con `QA_CHECKLIST.md`. Antes de agregar nuevas mecanicas, conviene que el equipo acuerde el comportamiento esperado y sus criterios de aceptacion.
