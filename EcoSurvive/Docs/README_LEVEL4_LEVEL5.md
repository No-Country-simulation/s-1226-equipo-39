# EcoSurvive - Objetivos Level_4 y Level_5

Este parche agrega objetivos concretos al Level_4 e incorpora el Level_5 sin regenerar ni sobrescribir Level_1 a Level_4.

## Cambios

### Level_4
- Objetivo: construir 2 Refugios, 2 Graneros y 2 Talleres (6 edificios en total).
- El HUD muestra el progreso individual de cada tipo.
- Al construir el sexto edificio requerido, se completa el nivel automáticamente.

### Level_5
- Mapa nuevo de 37 x 37 celdas con una bandera central y seis edificios iniciales: 2 de cada tipo.
- La construcción de edificios nuevos queda desactivada en este nivel; se trabaja sobre los seis existentes.
- Objetivo A: mejorar los seis edificios al nivel 2.
- Objetivo B: derrotar 5 enemigos.
- Ambos objetivos avanzan simultáneamente.
- Una vez cumplidos ambos, el jugador debe regresar a la bandera para completar el nivel.
- Enemigos (animales o ladrones) aparecen en celdas transitables aleatorias del mapa: primer encuentro después de 12 segundos, luego cada 22 segundos, con un máximo de 5 enemigos activos y sin aparecer demasiado cerca del jugador.
- Los dos graneros generan alimentos y cereales; los dos talleres generan minerales y herramientas mediante la producción pasiva existente (cada 10 segundos).
- Mejoras: acercarse a un edificio pendiente y presionar **U**.
- Costo provisional por mejora: 2 Madera + 2 Minerales + 1 Herramienta (total para los seis: 12 Maderas, 12 Minerales y 6 Herramientas).
- Un edificio mejorado guarda `buildingLevel = 2` y se distingue provisionalmente con mayor escala y tinte dorado. Es una representación temporal hasta contar con sprites de edificios mejorados.

### Guardado
- Se amplía el rango de escenas jugables a Level_5.
- El snapshot guarda el nivel de mejora de cada edificio, las bajas del objetivo y el temporizador/secuencia de aparición de enemigos.
- Se conservan los datos JSON anteriores. Los edificios antiguos se interpretan como nivel 1.
- Level_5 queda como último nivel implementado por ahora. Al completarlo, el juego permite volver a jugarlo; la estructura se puede extender a Level_6 cuando se defina su diseño.

## Instalación
1. Hacer copia de seguridad del proyecto y de `Application.persistentDataPath/Saves`.
2. Descomprimir en la raíz del proyecto, combinando `Assets` y reemplazando los scripts indicados.
3. Esperar a que Unity compile.
4. Ejecutar **EcoSurvive > Niveles > Crear Level_5 - Mejoras y supervivencia**.

El comando solo crea/reemplaza `Assets/EcoSurvive/Scenes/Level_5.unity` y actualiza Build Settings. No modifica `EcoSurvive_Prototipo` ni regenera Level_1 a Level_4. El orden de escenas existente se conserva para que `Menu_principal` continúe siendo la escena inicial.

**No ejecutes `Crear las 4 escenas` para instalar este nivel.**

## Controles
- WASD / flechas: mover.
- Espacio / clic: atacar.
- E: recoger / talar / minar.
- 1 / 2 / 3: construir Refugio / Granero / Taller (Level_4).
- U: mejorar el edificio más cercano (solo Level_5).
- P: pausa.

## Pruebas sugeridas
1. Level_4: construir dos edificios de cada tipo; comprobar HUD y popup tras el sexto.
2. Level_5: comprobar que aparecen los seis edificios y que producen recursos periódicamente.
3. Mejorar un edificio cercano con U; comprobar que descuenta 2 Madera, 2 Minerales y 1 Herramienta y cambia su apariencia.
4. Matar enemigos y comprobar el contador 5/5; verificar que aparecen en distintos lugares del mapa.
5. Cumplir ambos objetivos y regresar a la bandera.
6. Guardar a mitad del nivel 5 y continuar; comprobar niveles de mejora, contador de bajas, enemigos vivos, temporizador de aparición y recursos.

Nota: el proyecto debe compilarse y probarse en el Editor Unity del usuario; no se ha ejecutado en una instalación de Unity dentro de este entorno.
