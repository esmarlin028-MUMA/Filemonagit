# Filomena · Farming

## Alcance previsto

- Definir los datos de los 26 cultivos mediante `ScriptableObject`.
- Gestionar parcelas, riego y calidad de la cosecha (Normal, Plata y Oro).
- Distinguir el compostaje normal del prohibido y gestionar lixiviados y plagas.

## Berta y el ordeño

Abre `Filemonasave` o `SampleScene` en Play Mode. Berta pasea por el camino
al sureste de la casita, cerca del rosal de la derecha.
Acércate y pulsa **Enter**. Cuando aparezca el signo **!**, pulsa **1**, **2** o
**3**, haz clic en la ubre o elígela con izquierda/derecha y confirma con Enter.
Con mando, usa el stick izquierdo y la acción `Player/Interact` (botón norte).
**Esc**, **X**, retroceso o el botón este cancelan y conservan la leche ganada.

[Ver el minijuego en la campiña](../../../ArtSource/Berta_Vista.png)

### Integración

- `CountrysideMap.LoadCountryside` crea una sola Berta tanto en la escena guardada
  como en el mapa generado. `Berta.cs` controla el paseo y el alcance.
- `MilkingView` llama a `PlayerInventory.AddMilk()` una vez por acierto. Cambia
  esa llamada para conectar otro inventario. `SaveData.milk` conserva la cantidad
  sin desplazar los cultivos ni los platos. Una partida antigua empieza con cero.
  Ajusta `MilkEnergy` y `MilkPrice` en `PlayerInventory` para equilibrar la recompensa.
- En `Assets/UI/Resources/VisualCatalog.asset`, el campo Berta usa los cuadros de
  reposo, parpadeo y dos pasos de `Assets/Art/Sprites/Berta.png`. Las manchas son
  parte de cada cuadro. Udders contiene las tres ubres de izquierda a derecha y
  Milk Ready contiene el signo. Conserva el filtro Point y los pivotes al sustituirlos.
  Los sonidos de acierto y fallo son `BertaMilk.wav` y `BertaMiss.wav` en `Assets/UI/Resources`.

### Pruebas rápidas

Ejecuta `MilkingSessionTests` en **Window → General → Test Runner → EditMode**.
En Play Mode, comprueba también estos casos.

1. Espera de 2,5 a 5 s. Deja pasar los 1,5 s de la señal y pulsa de inmediato.
   Debe registrarse un solo error. Durante los 0,8 s de respuesta se ignoran las pulsaciones.
2. Pulsa antes de la señal, elige una ubre equivocada y deja vencer otra señal.
   Al tercer error aparece el resumen y la leche conseguida se queda en la mochila.
3. Completa diez intentos con cero, uno o dos errores. No hay turno once.
   Si el tercer error ocurre en el décimo intento, prevalece el límite de errores.
4. Cancela durante la espera y durante una señal. Comprueba el movimiento, vuelve a
   abrir con Enter y verifica que el contador empieza de cero. Guarda y carga para
   confirmar que la leche sigue en la mochila. Prueba a beberla o venderla en el jeep.

## La huerta, la tienda y los cuervos

Los cambios aparecen al entrar en **Play Mode** en `Filemonasave` o `SampleScene`.
El mismo código ajusta el mapa guardado y el generado. No hace falta volver a
ensamblar la escena. La vista de edición conserva el paisaje anterior.

[Siembra](../../../ArtSource/Siembra_Unity.png) ·
[Tienda de semillas](../../../ArtSource/Semillas_Unity.png) ·
[Extracción](../../../ArtSource/Extraccion_Unity.png)

| Acción | Teclado | Mando |
| --- | --- | --- |
| Abrir o cerrar un portón, sembrar, cosechar, hablar con el jeep | Enter | Botón norte |
| Saltar una valla mirando hacia ella | Espacio | Botón sur |
| Equipar pala, hacha o alicates fuera de los menús | 1, 2 o 3 | — |
| Usar la pala o el hacha | F | Botón superior derecho (RB) |
| Colocar una cerca o un portón | B o G | Cruceta arriba o abajo |
| Desmontar lo que tienes delante | J | Botón superior izquierdo (LB) |
| Vender, comprar alimentos o comprar semillas | 1, 2 o 3 en el jeep | Cruceta izquierda o derecha |
| Extraer semillas con los alicates | P | Botón oeste |
| Desplazar los alicates hacia la derecha | Mantén Espacio o clic izquierdo | Mantén el botón sur |

### Herramientas y siembra en Unity

Usa **1** para la pala, **2** para el hacha o **3** para los alicates. También
puedes entrar en **X → Equipamiento** y confirmar con **Enter**. Se puede llevar una herramienta junto con los guantes y la cesta.
La madera aparece en el menú y **X → Semillas** muestra las existencias.

- **Pala**. Pulsa F mirando hacia la hierba. La marca verde indica una casilla
  válida y la rosa, un obstáculo. Solo se labra la tierra. Pulsa Enter en una
  parcela vacía y elige una semilla. Se descuenta una unidad al confirmar.
  Para plantar un manzano, deja libre el centro de la parcela.
- **Hacha**. Pulsa F hacia el tronco de un árbol adulto para obtener 200 de
  madera. El árbol silvestre deja libre el terreno y el manzano plantado deja
  el bancal vacío. Un manzano tarda un día del reloj de Filomena, equivalente
  a 960 minutos jugables entre las 6 y las 22. Da una manzana por cosecha y
  vuelve a producir a la misma hora del día siguiente.
- **Construcción**. Apunta a hierba libre. Una cerca cuesta 10 y un portón
  cuesta 20. J devuelve el 75 % por pieza redondeado hacia abajo, 7 o 15 de
  madera. Mira al portón y pulsa Enter para abrir o cerrar si el paso está libre. Un portón abierto
  sigue ocupando su casilla. Espacio permite saltar una cerca.
- **Alicates**. Pulsa P con manzana, fresa, tomate o berenjena en la mochila.
  Si tienes varias frutas, elige una con izquierda/derecha y Enter. Mantén
  Espacio o clic para avanzar y suelta para retroceder. Acumula 10 s en la
  franja verde para canjear una fruta por dos semillas de su especie. Pasar
  3 s seguidos fuera consume la fruta sin dar semillas. Volver al verde
  restablece el margen. Esc cancela una ronda en curso sin gastar nada.
  La ansiedad al empezar determina la velocidad de la franja. De 0 a 33
  se mueve a 1×, de 34 a 66 a 2× y de 67 a 100 a 3×.

La mochila inicial conserva dos semillas de cada una de las seis especies
originales. En **3 · Semillas**, el jeep vende a 5 monedas las 26 especies del
GDD y conserva repollo, fresa y manzano para las recetas y partidas anteriores.
En el selector de siembra, usa A/D o los botones laterales para cambiar de
página. Los cultivos del GDD tardan entre uno y tres días jugables.

En una parcela en crecimiento, **Enter** aplica compost normal para cosechar
Plata. **Mayús + Enter** consume un ingrediente prohibido para obtener Oro y
genera lixiviados. Solo se admite una aplicación por planta. El manzano
conserva su ciclo de rebrote. La cocina emplea primero los ingredientes de
mayor calidad de la reserva conjunta de la mochila y los gabinetes.

El guardado incluye semillas, madera, manzanas, troncos talados, parcelas,
crecimiento y cada pieza con su estado. Las partidas anteriores conservan
sus cultivos y equipo y reciben las existencias iniciales de semillas. Se
ignoran las antiguas cercas automáticas, sin reembolso.

El jeep compra todos los alimentos. Vende los cultivos a tres veces su valor
de venta y la leche al doble. Consulta `CropData` para el catálogo, los precios
y las duraciones. Usa las flechas, WASD o el stick para elegir la
fila y la columna de 1 o 10 unidades. Confirma con Enter o pulsa el precio.

La bandada comparte **una tirada cada 10 segundos de juego**. Solo el 0 de
`Random.Next(10)` activa el evento. La selección de cultivos ocurre después.
Sin plantas se omite la visita. Con una o dos, los tres cuervos comparten
objetivos y cada planta solo se pierde una vez. Los menús pausan la cuenta.
Dentro de casa el huerto sigue activo. Cargar reinicia la cuenta y cancela
cualquier robo pendiente.

### Archivos e integración

Rutas relativas al proyecto. Cada recurso nuevo dentro de `Assets` incluye su
archivo `.meta` con el GUID de Unity. Los recursos existentes mantienen su GUID.

| Archivo | Función |
| --- | --- |
| `Assets/InputSystem_Actions.inputactions` | Input System usa `Dig`, `BuildFence`, `BuildGate`, `Demolish`, `Extract`, `ExtractHold`, `Jump` e `Interact` en Player. |
| `Assets/Art/Sprites/Resources/Huerta.png`, `Huerta.png.meta` | Atlas nuevo. Sustituye los dibujos conservando nombres, pivotes, filtro Point y 32 píxeles por unidad. `Mata` y `Rosal` son los arbustos. `Porton` y `Abierto` representan las dos posiciones. `Lateral`, `Poste`, `VallaBaja`, `LateralBajo` y `CursorPala` completan la huerta. |
| `Assets/Scripts/Farming/CountrysideMap.cs` | Carga el atlas, corrige el recorte del tejado y alinea la base, profundidad y colisión de los arbustos. Conecta huerta, vallas y Berta en las dos escenas. |
| `Assets/Scripts/Farming/GardenFences.cs`, `GardenFences.cs.meta` | Registra solamente las piezas manuales, sus colisiones, portones, desmontaje, persistencia y saltos válidos. |
| `Assets/Scripts/Farming/GardenGround.cs`, `GardenGround.cs.meta` | Consulta los tilemaps Pradera, Camino, Huerta y Hierba, el espacio de los objetos y Physics2D. Gestiona la marca, la tierra y la restauración de la hierba. |
| `Assets/Scripts/Farming/GardenPlots.cs` | Integra las parcelas nuevas con siembra, crecimiento, cosecha y guardado por coordenadas. Identifica una resiembra para que un robo pendiente no se lleve la planta nueva. |
| `Assets/Scripts/Player/PlayerController2D.cs` | Usa la orientación para apuntar. Simula un arco de 0,36 s y espera 0,35 s antes de otro salto. Solo ignora la pareja de colisionadores de los pies y el tramo cruzado. |
| `Assets/Scripts/Player/PlayerInventory.cs` | Registra la pala, gestiona Enter y F, inicia la bandada y valida las operaciones del jeep con `GameManager.Money`, `Stats.ModifyMoney` y las existencias de mochila y cocina. Guarda equipo, leche, portones y bancales mediante `SaveData`. |
| `Assets/Scripts/UI/CharacterMenu.cs`, `Assets/Scripts/UI/MenuIcons.cs` | Muestran las tres herramientas y el icono de pala. El menú respeta el salto. |
| `Assets/Scripts/UI/JeepShopView.cs` | Pestañas y lotes de compra y venta con teclado, mando o puntero. |
| `Assets/Scripts/Farming/CrowRaid.cs`, `CrowRaid.cs.meta` | Reloj y estados comunes de espera, descenso, robo y huida. |
| `Assets/Scripts/Farming/CrowFlock.cs`, `CrowFlock.cs.meta` | Elige plantas, coloca tres aves, vigila la proximidad, retira las plantas robadas sin abonar la mochila y destruye la bandada al salir. |
| `Assets/Scripts/Farming/CrowArt.cs`, `CrowArt.cs.meta` | Pixel art original de vuelo, picoteo y sombra. Para usar otro atlas sustituye `Frame` y `Shadow` manteniendo el pivote en los pies. |
| `Assets/Scripts/UI/Editor/CrowRaidTests.cs`, `CrowRaidTests.cs.meta` | Pruebas EditMode de probabilidad, intervalos, robo, huida y reinicio. |
| `Assets/Scripts/Player/OrchardInventory.cs`, `OrchardInventory.cs.meta` | Parte de PlayerInventory para semillas, transacciones, herramientas y validación del guardado. |
| `Assets/Scripts/Farming/Woodland.cs`, `Woodland.cs.meta` | Identifica los árboles del mapa y devuelve al terreno el espacio liberado al talar. |
| `Assets/Scripts/Farming/TreePlot.cs`, `TreePlot.cs.meta` | Colisión, etapas y apariencia del manzano gestionado por GardenPlots. |
| `Assets/Scripts/UI/SeedMenu.cs` | Selector paginado de especies para sembrar desde la mochila. |
| `Assets/Scripts/Farming/SeedExtractionSession.cs`, `SeedExtractionSession.cs.meta` | Movimiento aleatorio de la barra y contadores independientes. |
| `Assets/Scripts/UI/SeedExtractionView.cs`, `SeedExtractionView.cs.meta` | Selección, entrada, pausa y resolución de una única transacción por ronda. |
| `Assets/Scripts/UI/Editor/SeedExtractionTests.cs`, `SeedExtractionTests.cs.meta` | Pruebas del modelo en Edit Mode. |
| `Assets/Art/Sprites/Cultivos/Manzana/Manzana_01_Semilla.png.meta`, `Manzana_02_Brote.png.meta`, `Manzana_03_Maduro.png.meta`, `Assets/Art/Sprites/Items/Frutas/Manzana.png.meta` | Filtro Point y texturas sin compresión. VisualCatalog enlaza los cuatro sprites. |
| `Assets/Scripts/Farming/README.md` | Esta guía de integración y pruebas. |
| `ArtSource/Casita_Exterior.png`, `ArtSource/Siembra_Unity.png`, `ArtSource/Semillas_Unity.png`, `ArtSource/Extraccion_Unity.png` | Capturas de referencia de Unity fuera de la compilación. |

Los siguientes archivos completan la integración del ordeño descrita arriba.

| Archivo | Función |
| --- | --- |
| `Assets/Scripts/Farming/Berta.cs`, `Berta.cs.meta` | Paseo, pausas, proximidad y colisiones. Al cargar, si una cerca ocupa sus pies, Berta busca un lugar libre en el camino. |
| `Assets/Scripts/Farming/MilkingSession.cs`, `MilkingSession.cs.meta` | Estados, plazos, intentos, errores y resultado. |
| `Assets/Scripts/UI/MilkingView.cs`, `MilkingView.cs.meta` | Interfaz, controles, animaciones, audio y entrega de la leche. |
| `Assets/Scripts/UI/InteractionMenu.cs`, `Assets/Scripts/UI/MenuCanvas.cs` | Cierre y liberación de controles. Posición de los paneles de ordeño y tienda. |
| `Assets/Scripts/UI/VisualCatalog.cs`, `Assets/UI/Resources/VisualCatalog.asset` | Referencias a sprites, animaciones y sonidos. |
| `Assets/Art/Sprites/Berta.png`, `Berta.png.meta`, `Assets/Art/Sprites/Items/Liquidos/Leche.png.meta` | Cuadros de Berta, ubres, señal e importación del icono de leche. |
| `Assets/UI/Resources/BertaMilk.wav`, `BertaMilk.wav.meta`, `Assets/UI/Resources/BertaMiss.wav`, `BertaMiss.wav.meta` | Efectos de acierto y error. |
| `Assets/Scripts/UI/Editor/MilkingSessionTests.cs`, `MilkingSessionTests.cs.meta` | Pruebas EditMode de las reglas del ordeño. |
| `ArtSource/Berta_Vista.png` | Captura de referencia del ordeño. |

### Comprobaciones en Play Mode

1. Rodea los dos rosales de la casa. Filomena debe pasar delante y detrás del
   follaje y detenerse en la raíz. Revisa las uniones del muro, el tejado y la hierba.
2. Tala un árbol y comprueba las 200 unidades de madera. Construye una cerca y un
   portón y verifica el saldo de 170. Prueba el portón desde ambos lados y sobre los pies.
   Al retirar ambas piezas deben quedar 192 unidades. Repetir J no cambia el saldo.
   Vuelve a colocar una cerca para probar el salto.
   Salta un tramo horizontal y otro vertical. Prueba junto a una esquina, con el
   destino ocupado y durante el enfriamiento. Tras aterrizar, la valla vuelve a frenar.
3. Pulsa F sin pala y después con pala sobre camino, estanque, muro, arbusto, valla,
   objeto, personaje y cultivo. Solo debe cambiar la hierba libre. Cava tres parcelas
   en L y verifica que no se crea ninguna cerca. Siembra, guarda y vuelve a cargar.
   Verifica que no se duplique ninguna parcela y que el equipo y el inventario coincidan.
4. Con espacio y saldo suficientes, compra diez tomates por 150 y vende uno por 5.
   El saldo debe bajar 145 y la mochila ganar nueve tomates. Repite sin dinero
   y sin existencias. Las operaciones rechazadas deben dejar ambas cifras intactas.
5. Ejecuta `CrowRaidTests` en EditMode para comprobar las diez tiradas posibles
   sin depender del azar. En el mapa, observa el descenso conjunto de 1,75 s.
   Acércate a 2,25 casillas durante el vuelo o el picoteo para salvar las plantas.
   En otra visita, espera 5 s desde que aterrizan. Pueden desaparecer semillas,
   brotes y frutos. Tras 2 s de vuelo deben desaparecer las tres aves y sus sombras.
6. Ejecuta `SeedExtractionTests` y comprueba P sin alicates, sin fruta, al
   cancelar, al ganar y al perder. Cierra cada resumen y verifica el saldo.
7. Comprueba que no se puede sembrar con cero semillas aunque haya fruta.
   Cómpralas en el jeep, planta y verifica la primera y segunda cosecha del manzano.
