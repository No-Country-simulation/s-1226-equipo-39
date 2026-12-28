# EcoSurvive - Zoom de camara

## Que incluye
- Reemplazo de `CameraFollow2D.cs`.
- Conserva el seguimiento de camara existente.
- Agrega zoom continuo y suavizado para las cuatro escenas Level_1 a Level_4.
- Compatible con el Input System que ya utiliza el proyecto.
- No modifica escenas, UI, inventario, jugador ni sistema de pausa.

## Controles
- `+`: acercar.
- `-`: alejar.
- Teclado numerico `+` / `-`: tambien admitidos.
- Rueda del raton hacia arriba: acercar.
- Rueda del raton hacia abajo: alejar.

Los controles por teclado buscan el caracter `+` y `-` del layout activo de Windows, para mejorar la compatibilidad con teclados en español/latinoamericanos. Tambien se aceptan las teclas fisicas Equals/Minus como compatibilidad adicional.

## Rango y valores iniciales
- Zoom minimo (mas cerca): `5.5`.
- Zoom maximo (mas lejos): `11.5`.
- Paso por tecla: `0.75`.
- Paso aproximado por rueda: `0.65`.
- Suavizado: `12`.

El zoom es continuo, no se limita a dos o tres niveles fijos. Los limites evitan acercarse demasiado o alejarse hasta perder de vista al personaje. Se conserva el tamano inicial de cada camara (Level_1: 8; Level_2: 8.3; Level_3: 8.5; Level_4: 8.3) dentro del rango definido.

## Instalacion
1. Haz una copia de seguridad del proyecto.
2. Descomprime el ZIP en la raiz del proyecto Unity y acepta combinar `Assets`.
3. Reemplaza `CameraFollow2D.cs` cuando Unity lo solicite.
4. Espera a que Unity termine de compilar.
5. Ejecuta cualquiera de los cuatro niveles y prueba los controles.

No regeneres las escenas. Las cuatro ya tienen `CameraFollow2D` en su Main Camera; el cambio se aplica automaticamente.

## Pausa
Cuando `Time.timeScale` sea `0` (pausa con P o popup de nivel completado), el zoom no procesa entradas. Al reanudar, vuelve a funcionar normalmente.
