# Filomena · El manzanal

Abre [project.godot](project.godot) desde el administrador de proyectos de
Godot y pulsa **F5**. Se necesitan Godot 4.3 o posterior por `TileMapLayer`.
La versión probada es **4.7.2**. El proyecto se ejecuta de forma independiente
de Unity. El inventario, el reloj y el terreno viven en memoria durante la sesión.
La partida de Unity se conserva aparte.

![El manzanal de día](../ArtSource/Manzanal_Godot.png)

## Primer recorrido

1. Filomena empieza frente a hierba libre con la pala equipada, dos semillas,
   tres manzanas, 45 monedas y las tres herramientas. Pulsa **F** para labrar
   y **Enter** para gastar una semilla. No se generan cercas ni portones.
2. El marcador de la casilla indica cuánto falta para la fruta. La semilla
   pasa a brote a las 3 horas, a manzano joven a las 9 y a adulto a las 24.
   Puedes esperar o pulsar **N** para avanzar un día. **Enter** recoge una
   manzana del adulto. La siguiente estará lista 24 horas después de recogerla.
3. Equipa el hacha con **2** y pulsa **F** frente al árbol. Ganarás 200 de madera.
   La parcela queda labrada. Un manzano silvestre deja hierba al talarlo.
4. Gira hacia otra casilla libre y pulsa **B** para gastar 10 de madera en una
   cerca o **G** para gastar 20 en un portón. **Enter** abre y cierra el portón.
   **J** retira la pieza a la vista. Se aplica `floor(coste * 0.75)` por pieza,
   por lo que se devuelven **7** o **15** unidades. Un segundo intento no abona nada.
5. Equipa los alicates con **3** y pulsa **P**. También puedes comprar semillas
   con **T** o al interactuar con el jeep.

## Controles

Las acciones se editan en **Proyecto → Ajustes del proyecto → Mapa de entrada**.

| Acción | Tecla | Uso |
| --- | --- | --- |
| `move_up`, `move_down`, `move_left`, `move_right` | WASD o flechas | Toca otra dirección para mirar. Mantén para andar. |
| `equip_shovel`, `equip_axe`, `equip_pliers` | 1, 2, 3 | Selecciona una herramienta que esté en la mochila. |
| `use_tool` | F | Labra con la pala o tala con el hacha. |
| `interact` | Enter | Siembra, cosecha, acciona el portón, usa el jeep o acepta. |
| `build_fence`, `build_gate`, `demolish` | B, G, J | Construye o desmonta en la casilla contigua marcada. |
| `extract` | P | Empieza una ronda con alicates equipados y fruta. |
| `extract_hold` | Espacio o botón izquierdo | Mantén para ir a la derecha. Suelta para ir a la izquierda. |
| `shop` | T | Abre la tienda. Arriba y abajo eligen la operación, izquierda y derecha cambian el lote entre 1 y 10. |
| `cancel_game` | Esc | Cierra el panel o cancela una ronda pendiente. |
| `rest_day` | N | Avanza 1.440 minutos. |
| `help`, `change_anxiety` | H, luego Q | Abre la ayuda y alterna la ansiedad de prueba entre 0, 50 y 85. |

Durante un paso puedes pulsar una acción. Se guarda la última orden y se
comprueba su validez al llegar. **Esc** la descarta. Si pulsas una dirección
y una acción juntas, Filomena gira hacia esa casilla antes de actuar.

## Extracción

![Extracción con ansiedad alta](../ArtSource/Extraccion_Godot.png)

La barra verde acelera, cambia de dirección y se detiene aleatoriamente.
La ansiedad se lee al iniciar cada ronda. En la escala 0–100, los intervalos
0–33, 34–66 y 67–100 multiplican la velocidad de la trayectoria por 1, 2 y 3.
La velocidad de los alicates y los límites de tiempo son constantes.

- Acumula **10 s** en verde para convertir una manzana en dos semillas.
- Al salir, el progreso se conserva y comienza un margen de **3 s seguidos**.
  Volver a tiempo restablece el margen completo. Si se agota, se consume una
  manzana sin dar semillas.
- Esc durante la ronda cancela sin coste. Una ronda resuelta solo muestra su
  resultado. Ni cerrar ni volver a pulsar Enter repite o revierte el cobro.
- Si otro sistema quita los alicates, cambia la herramienta o retira la
  última manzana, la ronda se cierra sin cargos. Ocultar el panel también
  libera el control. Si al resolver la ronda faltara espacio para las semillas,
  se conserva la fruta. La siguiente partida empieza con ambos tiempos a cero.

## Escena y puntos de integración

```text
Manzanal (Node2D, farm.gd)
├── Field (Node2D, OrchardView)
│   ├── Grass, Roads, Soil (TileMapLayer)
│   └── Light (CanvasModulate)
└── Interface (CanvasLayer)
    ├── Hud (Control, FarmHud)
    └── Extraction (Control, SeedExtractionMinigame)
```

[La escena](farm.tscn) usa [farm.gd](farm.gd) para inyectar las dependencias,
traducir la entrada a una casilla contigua y pausar el movimiento y el reloj
al abrir paneles. El resto de la lógica de juego usa objetos `RefCounted`.
Para integrar estos sistemas en otro proyecto, instancia los servicios una vez
con la misma mochila, el mismo reloj y la misma cuadrícula.

| Módulo | Responsabilidad y contrato |
| --- | --- |
| [FarmInventory](core/farm_inventory.gd) | Consulta `count`, `has` e `is_equipped`. Usa `equip` para seleccionar. `can_apply` valida un lote de diferencias enteras sin cambios y `apply` actualiza existencias y saldo en una sola transacción. Cuando se emite `changed`, la cuadrícula y la mochila ya concuerdan. Los identificadores son `wood`, `seed`, `fruit`, `coins`, `axe`, `pliers` y `shovel`. |
| [ShopSeedService](core/shop_seed_service.gd) | `buy(n)` compra semillas a 5 monedas cada una y `sell_fruit(n)` vende manzanas por 8. Ambos precios son constantes ajustables. |
| [FarmClock](core/farm_clock.gd) | `tick(delta)` simula diez minutos por segundo. Para usar un reloj externo, sustituye la llamada a `tick` por `advance(minutos_transcurridos)`. La señal `advanced(total_minutes)` actualiza luz, árboles y HUD. |
| [FarmPlayerStats](core/farm_player_stats.gd) | Asigna la ansiedad real a `stats.anxiety` en vez de usar el selector de prueba. La señal `anxiety_changed` actualiza el marcador. |
| [OrchardLayout](world/orchard_layout.gd) y [PlotGrid](world/plot_grid.gd) | Registran obstáculos con `block`, caminos transitables con `reserve` y al jugador con `set_player_cell`. Consulta `is_walkable` para el movimiento. Los árboles iniciales se registran como silvestres mediante `add_mature` durante la preparación del mapa. |
| [ShovelSystem](world/shovel_system.gd) | `till(cell)` exige pala equipada, hierba libre y límites válidos. `plot_added` pinta únicamente `Soil`. No hay dependencia del constructor. |
| [TreeSystem](world/tree_system.gd) y [TreePlot](world/tree_plot.gd) | `plant` acepta exclusivamente `seed` en una parcela vacía y descuenta una unidad. `stage`, `growth`, `minutes_to_fruit` y `has_fruit` reciben los minutos absolutos del reloj. `harvest` y `chop` solo modifican el mundo cuando hay espacio para la recompensa. |
| [BuildingSystem](world/building_system.gd) | `place`, `toggle` y `demolish` gestionan el coste, el paso y el reembolso. Un portón abierto aún reserva su terreno y no se puede cerrar sobre Filomena. |
| [SeedExtractionRound](extraction/seed_extraction_round.gd) y [SeedExtractionMinigame](extraction/seed_extraction_minigame.gd) | Modelo de ronda y vista separada. Llama a `start(inventory, anxiety)`, bloquea las acciones del mundo mientras `is_active()` y escucha `closed`. `abort()` y la salida del árbol de escenas liberan la ronda. |
| [OrchardView](view/orchard_view.gd), [FarmHud](view/farm_hud.gd) y [PixelIcons](view/pixel_icons.gd) | Escuchan los cambios de estado. El terreno, el personaje y las estructuras usan los atlas locales de [art](art/) con filtrado de vecino más cercano, sin mipmaps. La resolución base es 960 × 540. |

## Verificación

Desde esta carpeta, con el binario del editor de Godot en el PATH, ejecuta
la importación una vez y después ambas pruebas.

```sh
godot --headless --import
godot --headless --script res://tests/run_tests.gd
godot --headless --fixed-fps 60 --script res://tests/play_tests.gd
```

- [Inventario y reloj](tests/core_tests.gd) cubre saldos, límites de almacenamiento,
  herramientas retiradas, fin de día, límites de ansiedad y el ciclo completo
  de compra, siembra, cosecha, extracción y nueva siembra.
- [Terreno y construcción](tests/world_tests.gd) comprueba parcelas contiguas sin
  cercas, siembra sin semilla o con fruta, minutos 1.439 y 1.440, cierres sobre
  el jugador, saldos insuficientes, devoluciones repetidas y el estado que ven
  los observadores de la mochila mientras se coloca o se retira una pieza.
- [Extracción](tests/extraction_tests.gd) prueba las tres velocidades, las pausas,
  el regreso tras 2,999 s, el fallo al segundo 3, los 10 s acumulados y la cancelación.
- [Escena](tests/play_tests.gd) inyecta pulsaciones del Input Map en la escena real,
  prueba acciones durante el movimiento, el botón izquierdo y Espacio, y comprueba
  que se recupera el control tras cerrar el minijuego. Para capturar la interfaz,
  ejecuta la última orden sin `--headless` y añade `-- --capture`. Las imágenes
  quedan en la caché local `.godot/`.
