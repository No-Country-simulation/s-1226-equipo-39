# EcoSurvive – HUD y sistema de interfaces UX/UI

Este paquete aplica la nueva línea visual de la carpeta UX-UI al HUD y a las interfaces principales de EcoSurvive.

## Instalación

1. Hacé una copia de seguridad del proyecto.
2. Descomprimí el ZIP en la raíz del proyecto Unity.
3. Aceptá combinar la carpeta `Assets` y reemplazar los cuatro scripts incluidos.
4. Esperá que Unity termine de importar y compilar.
5. Para actualizar la pantalla de nueva partida, ejecutá desde Unity:

   `EcoSurvive → UX-UI → Aplicar diseño nuevo de Menu_nueva_partida`

   El Editor pedirá confirmación porque reemplaza únicamente `Menu_nueva_partida.unity`.

No ejecutes los generadores de niveles. No hace falta regenerar `Level_1` a `Level_5`, ni modificar `EcoSurvive_Prototipo`. El HUD se construye automáticamente al entrar a cada uno de los cinco niveles, ya que esas escenas ya contienen el componente `EcoSurviveHUD`.

## Qué incluye

### HUD de juego

- Cinco recursos principales arriba a la izquierda: alimentos, minerales, agua, madera y herramientas.
- Los iconos nuevos sustituyen los sprites visibles de alimentos/minerales y se aplican también a los pickups correspondientes.
- Agua se muestra aunque los niveles todavía no tengan una mecánica para obtenerla.
- Herramientas se muestran con el contador real del inventario; la producción pasiva de los talleres sigue funcionando con la lógica existente.
- Panel de misiones a la derecha con pestañas M1–M5, pestañas bloqueadas, activas y completadas, progreso y botón `Ver todas`.
- Modal con el estado y la descripción de los cinco niveles.
- Perfil inferior izquierdo con avatar predeterminado, nombres de jugador/aldea y barra de salud.
- Accesos inferiores a Mochila y Construir.
- Elementos principales fijados a las esquinas/borde inferior para adaptarse mejor a distintas relaciones de aspecto.

### Mochila

- Cuadrícula de 12 espacios: diez tipos de recursos que existen actualmente en `ResourceInventory` y dos espacios vacíos.
- Muestra la cantidad real de cada recurso.
- `Retirar 1` y `Retirar todo` descuentan el recurso del inventario y generan un pickup en el mundo para poder volver a recogerlo.

**Limitación actual:** `ResourceInventory` almacena cantidades agregadas por tipo; todavía no existe un sistema de objetos individuales con pilas independientes. Por eso la mochila presenta una pila consolidada por tipo de recurso. Los botones de retirar funcionan sobre esa cantidad.

### Construcción

- El botón Construir abre las opciones disponibles según el nivel.
- Los botones llaman a los métodos existentes de `IsoPlayerController` y `SettlementSite`.
- En niveles que permiten mejoras, muestra la acción de mejorar edificios y el contador de edificios mejorados.

### Pausa

- Diseño actualizado con Reanudar, Guardar, Cómo jugar, Reintentar nivel y Menú principal.
- `Guardar` realiza un guardado manual inmediato. El guardado automático al volver al menú principal continúa funcionando como antes.
- `Cómo jugar` muestra los controles del juego.
- Volver al menú conserva la confirmación y el guardado actual.

**Pendiente:** `Reintentar nivel` está visible, pero por ahora muestra un aviso. No reinicia la escena todavía porque falta definir formalmente si reintentar debe conservar recursos, volver al último guardado o reiniciar todo el nivel.

### Menú principal

- Iconos nuevos para Configuración, Cómo jugar y Créditos.
- Modal de ayuda compartiendo las teclas del juego.
- Modal de créditos con los roles del equipo (sin nombres inventados).
- Modal de configuración con interruptores de música y efectos.
- Continuar partida se habilita cuando existe un guardado válido. Su zona se tiñe de amarillo cuando está disponible y de gris cuando no hay partida válida.

**Limitación actual:** todavía no hay sistema de audio; los interruptores de música y efectos guardan las preferencias en `PlayerPrefs` para poder conectarlas a un sistema de audio más adelante.

### Nueva partida

- El generador del menú utiliza la nueva referencia visual `nueva_partida.png`.
- Mantiene el avatar predeterminado como selección activa.
- Muestra los avatares adicionales como próximos, sin permitir seleccionarlos todavía.
- Conserva los campos de nombre de jugador y nombre de aldea y el inicio de `Level_1`.

## Archivos incluidos

- `EcoSurviveHUD.cs`
- `EcoSurviveUIFactory.cs`
- `MenuPrincipalController.cs`
- `EcoSurviveNewGameUXCreator.cs`
- Recursos gráficos y sus `.meta` dentro de `Assets/EcoSurvive/Resources/UI/`

No se reemplazan `GameSession.cs`, `LevelObjectiveController.cs`, los controladores de movimiento/combate/construcción ni ninguna escena de nivel. Tampoco se modifican los archivos de guardado.

## Pruebas sugeridas en Unity

1. Abrí `Menu_principal` y comprobá que Continuar esté gris sin un guardado válido y amarillo al existir uno.
2. Abrí Configuración, Cómo jugar y Créditos; cerrá cada modal.
3. Ejecutá Nueva partida y comprobá los dos campos de nombre y el avatar predeterminado.
4. Entrá en cada uno de `Level_1` a `Level_5` y comprobá HUD, contadores y panel de objetivos.
5. Abrí Mochila, seleccioná un recurso y probá retirar una unidad y retirar todo; comprobá que los pickups aparezcan cerca del personaje.
6. Abrí Construir en el nivel que permita construcción y probá las acciones disponibles.
7. Presioná P; comprobá pausa, guardado manual, ayuda y confirmación para volver al menú.
8. En Nivel 5, verificá que el HUD refleje las mejoras y los enemigos derrotados.

El paquete se revisó estáticamente (referencias de sprites, archivos `.meta`, GUID y estructura de scripts). No se pudo ejecutar Unity Editor en el entorno de preparación, por lo que la compilación y las pruebas de interacción deben confirmarse en el Editor local.
