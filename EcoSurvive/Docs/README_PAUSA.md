# EcoSurvive - Pausa con tecla P

## Qué incorpora

- Pulsar **P** abre el panel de pausa en cualquiera de los niveles 1 a 4.
- El tiempo del juego se detiene (`Time.timeScale = 0`), por lo que también se detienen enemigos, físicas, temporizadores y la cuenta regresiva del nivel 3.
- Mientras está pausado se desactivan los controles del jugador y el combate, para evitar recolectar, construir o atacar detrás del panel.
- **Continuar** reanuda el nivel.
- Pulsar **P** otra vez también reanuda el nivel.
- **Volver al menú** abre una segunda confirmación. **Cancelar** vuelve al panel de pausa y **Sí, volver al menú** carga `Menu_principal`.
- El popup de nivel completado y sus botones de navegación se conservan.
- La pausa no se puede abrir encima del popup de nivel completado.

## Instalación

1. Cerrar Play Mode si está activo.
2. Descomprimir este ZIP directamente en la carpeta raíz del proyecto Unity.
3. Aceptar combinar la carpeta `Assets` y reemplazar los dos scripts existentes.
4. Esperar a que Unity termine de compilar.

Archivos reemplazados:

- `Assets/EcoSurvive/Scripts/Runtime/LevelObjectiveController.cs`
- `Assets/EcoSurvive/Scripts/Runtime/IsoPlayerController.cs`

Los archivos `.meta` incluidos conservan los GUID del proyecto. No hay que ejecutar ningún generador, recrear escenas ni agregar componentes manualmente: los cuatro niveles ya tienen `LevelObjectiveController`.

## Prueba recomendada

1. Abrir `Menu_principal` y pulsar Play.
2. Entrar a `Level_1` y pulsar **P**.
3. Comprobar que aparece el panel y el personaje, enemigos y juego quedan detenidos.
4. Pulsar **P** otra vez o hacer clic en **Continuar**.
5. Volver a pausar y elegir **Volver al menú**.
6. En la confirmación, probar primero **Cancelar** y verificar que sigue pausado.
7. Repetir y confirmar la vuelta al menú.
8. Hacer una comprobación rápida en `Level_2`, `Level_3` y `Level_4`. En el nivel 3, confirmar que el temporizador no avanza durante la pausa.

`Menu_principal` debe permanecer incluido en Build Settings, como quedó al crear la escena del menú.
