# EcoSurvive - Checklist QA del primer prototipo

## Inicio

- [ ] La escena `EcoSurvive_Prototipo` abre sin errores.
- [ ] Al presionar Play se ve el escenario, el personaje y el HUD.
- [ ] No aparecen errores rojos en la consola.

## Movimiento y camara

- [ ] W, A, S, D mueven al personaje en las cuatro direcciones isometricas.
- [ ] Las flechas producen el mismo resultado.
- [ ] Mantener dos teclas no hace que el movimiento diagonal sea mas rapido.
- [ ] La camara sigue al personaje sin saltos bruscos.
- [ ] El personaje se dibuja delante o detras de los elementos del entorno segun su posicion vertical.

## Recoleccion e inventario

- [ ] El jugador puede acercarse a un recurso de agua y recogerlo con E.
- [ ] El contador de Agua aumenta por la cantidad indicada.
- [ ] El jugador puede recoger alimentos y materiales.
- [ ] El recurso desaparece despues de recogerlo.
- [ ] Presionar E lejos de un recurso no cambia el inventario.
- [ ] Presionar E una segunda vez no vuelve a sumar un recurso ya recogido.

## Regresion basica

- [ ] Los colliders de rocas y arboles bloquean el paso.
- [ ] La consola sigue limpia luego de caminar y recolectar varios recursos.
- [ ] La escena tambien funciona desde una build de prueba, no solamente desde Play Mode.
