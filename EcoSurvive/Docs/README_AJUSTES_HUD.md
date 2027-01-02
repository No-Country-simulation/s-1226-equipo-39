# EcoSurvive — Ajustes HUD y UX/UI

Este parche ajusta la interfaz existente. No crea ni regenera niveles y no modifica `GameSession`, los JSON de guardado, el inventario interno ni las mecánicas de construcción/combate.

## Archivos incluidos

- `MenuPrincipalController.cs`
- `EcoSurviveHUD.cs`
- `LevelObjectiveController.cs`
- `ResourcePickup.cs`
- `EcoSurviveMenuIconSetup.cs` y su `.meta`

## Instalación

1. Hacé una copia de seguridad del proyecto.
2. Descomprimí el ZIP en la raíz del proyecto Unity y aceptá combinar `Assets`.
3. Reemplazá los cuatro scripts de `Runtime`.
4. Copiá el nuevo `EcoSurviveMenuIconSetup.cs` y su `.meta` a `Assets/EcoSurvive/Scripts/Editor/`.
5. Esperá a que Unity termine de compilar.

No ejecutes los generadores de escenas ni vuelvas a crear los niveles.

## Actualizar iconos en la escena del menú principal

Para que los iconos también se vean en la pestaña Scene (no solo al presionar Play):

1. Abrí `Menu_principal` en el Editor.
2. Ejecutá `EcoSurvive → UX-UI → Actualizar iconos secundarios de Menu_principal`.

El comando solamente toca los hotspots de Configuración, Cómo jugar y Créditos. No modifica los botones Nueva partida ni Continuar partida. Coloca los iconos sobre los triángulos del fondo y agrega una pequeña placa clara para ocultarlos.

En runtime, `MenuPrincipalController` actualiza esos mismos tres iconos y habilita los botones para que abran sus modales.

## Cambios en el HUD

- Recursos en orden: Madera, Mineral, Alimento, Herramienta y Agua.
- Contenedores y textos de cantidad más anchos para admitir tres cifras (por ejemplo, `106`).
- La tarjeta nueva `MISIONES` queda como único panel de objetivos durante el juego; el panel IMGUI antiguo deja de dibujarse. El popup de nivel completado se conserva.
- Perfil: nombres del jugador y de la aldea con anclajes fijos, ajuste de texto y valores de respaldo si faltan datos.
- `VER TODAS` con texto blanco; modal titulado `TODAS LAS MISIONES`, con los textos de cada fila dentro de sus tarjetas.
- Mochila: muestra solamente Madera, Mineral, Alimento, Herramienta y Agua en los primeros cinco slots; los otros siete quedan vacíos. Los recursos siguen existiendo en el inventario interno. Se ajusta la altura del detalle y los botones de retirada.
- Botones de construcción con etiquetas blancas.
- Pausa: se conserva el menú UGUI nuevo; se oculta el panel IMGUI anterior. Reanudar y su icono quedan blancos.
- Ayuda: las líneas de controles quedan ancladas dentro del modal y el botón Cerrar tiene texto blanco. Al abrirla desde pausa, no se crea un segundo menú de pausa encima.
- Los recursos retirados de la mochila se dibujan a un tamaño máximo aproximado de `0.64` unidades de mundo, parecido a los pickups antiguos. El collider conserva su tamaño de interacción, así que no debería hacerse más difícil recogerlos.

## Pruebas recomendadas

1. Abrir `Menu_principal`, ejecutar el comando de actualización de iconos y comprobar los tres iconos secundarios en Scene y Play.
2. En Play, abrir Configuración, Cómo jugar y Créditos.
3. Entrar a `Level_4` y verificar orden/anchura de recursos, tarjeta de misiones única, perfil y `Ver todas`.
4. Abrir Mochila: verificar cinco recursos, siete slots vacíos, retirar 1/todo y recoger el objeto del suelo con `E`.
5. Abrir Construir: verificar las etiquetas blancas.
6. Pausar: comprobar que no aparece el panel antiguo; abrir Cómo jugar, leer todos los controles y cerrar para volver al mismo menú de pausa.
7. Probar con un recurso de Herramienta y uno de Agua retirados de la mochila. Verificar que ambos se ven pequeños y se recogen normalmente.

Los cambios fueron revisados estáticamente en el código y las referencias de sprites. La compilación y la ejecución real deben validarse en el Editor de Unity.
