# EcoSurvive - Starter Kit para Unity 2D URP

Este paquete agrega una escena de prototipo isometrico a un proyecto Unity 2D (URP). No reemplaza ni modifica los archivos de `ProjectSettings` o `Packages` del proyecto.

## Que incluye

- Mapa de prueba isometrico 2:1 con terreno de pasto seco, tierra y zonas deterioradas.
- Personaje placeholder con movimiento en cuatro direcciones isometricas.
- Camara ortografica que sigue al personaje.
- Decoracion ambiental: arboles secos, rocas y escombros.
- Recursos recolectables: agua, alimentos y materiales.
- Inventario de prueba y HUD temporal.
- Generador de escena desde el menu del Editor.

La base toma como referencia el concepto de EcoSurvive: supervivencia, exploracion y administracion de recursos en un entorno ambiental deteriorado. El documento del juego enumera siete recursos; este primer prototipo solo implementa tres para probar el ciclo inicial de exploracion y recoleccion.

## Instalacion

1. Descomprime este paquete.
2. Copia la carpeta `Assets/EcoSurvive` dentro de la carpeta `Assets` de tu proyecto Unity.
3. Vuelve a Unity y espera a que termine de importar los archivos.
4. En la barra superior, abre **EcoSurvive > Crear escena base**.
5. Unity va a crear `Assets/EcoSurvive/Scenes/EcoSurvive_Prototipo.unity` y agregarla a Build Settings.
6. Abre esa escena y presiona **Play**.

No copies la carpeta `Assets` completa encima de la tuya: copia solamente `Assets/EcoSurvive` dentro de tu `Assets` existente.

## Controles

| Accion | Teclas |
|---|---|
| Moverse | W, A, S, D o flechas |
| Recoger recurso / talar / minar | E |
| Atacar | Espacio o clic izquierdo |
| Usar medicina / curarse | Q |
| Construir en el asentamiento | B/1 Refugio, 2 Granero, 3 Taller |
| Probar animacion de beber (visual) | T |
| Probar animacion de mejora (visual) | U |

Acercate a un recurso y presiona `E`. El contador del HUD deberia aumentar y el objeto desaparecer. Las teclas `T` y `U` prueban las animaciones de beber y mejorar; son pruebas visuales, no consumen recursos ni mejoran edificios.

## Estructura

```text
Assets/
└── EcoSurvive/
    ├── Art/                 # Sprites placeholder editables
    ├── Scenes/              # La escena se genera aqui
    └── Scripts/
        ├── Runtime/         # Movimiento, camara, inventario, pickups y HUD
        └── Editor/          # Comando para crear la escena
```

## Decisiones tecnicas

- La escena se construye con `SpriteRenderer` y objetos simples, sin depender de un paquete de assets externo.
- El movimiento transforma las entradas WASD/flechas a los ejes de la grilla isometrica.
- El codigo soporta el Input System nuevo cuando esta disponible; si no, usa el Input Manager clasico.
- El HUD usa `OnGUI` solo como interfaz provisional para probar la mecanica. La UX/UI final puede reemplazarlo por Canvas, prefabs y componentes visuales propios.
- Los sprites son placeholders de prototipo. La diseñadora puede reemplazarlos manteniendo, si le sirve, los nombres de archivo y los pivotes.

## Limites de esta primera entrega

Esto no es todavia el MVP completo descrito en el documento: no incluye construccion (o es muy básica), habitantes, misiones, eventos, tecnologias, guardado ni gestion avanzada. La idea es validar primero una base tecnica pequena: caminar por el mapa, acercarse a recursos, recolectarlos y ver el inventario actualizarse.

## Animaciones del superviviente

La implementacion inicial y sus diez estados se documentan en [`Docs/ANIMACIONES_PERSONAJE.md`](Docs/ANIMACIONES_PERSONAJE.md). El controlador se agrega automaticamente al jugador; no hace falta editar las escenas.
