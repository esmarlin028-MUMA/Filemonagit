# Filomena · Farming

## Alcance previsto

- Definir los datos de los 26 cultivos mediante `ScriptableObject`.
- Gestionar parcelas, riego y calidad de la cosecha (Normal, Plata y Oro).
- Distinguir el compostaje normal del prohibido y gestionar lixiviados y plagas.

## Berta y el ordeño

Abre `Filemonasave` o `SampleScene` en Play Mode. Berta pasea por el camino
al sureste de la casita, cerca de la valla de la derecha.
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

[Exterior de la casita](../../../ArtSource/Casita_Exterior.png) ·
[Huerta y bandada](../../../ArtSource/Huerta_Vista.png) ·
[Tienda del jeep](../../../ArtSource/Jeep_Compra.png)

| Acción | Teclado | Mando |
| --- | --- | --- |
| Abrir o cerrar un portón, sembrar, cosechar, hablar con el jeep | Enter | Botón norte |
| Saltar una valla mirando hacia ella | Espacio | Botón sur |
| Cavar en la casilla de delante | F | Botón superior derecho (RB) |
| Vender o comprar en el jeep | 1 o 2 | Cruceta izquierda o derecha |

La **pala** está disponible en **X → Equipamiento → Pala → Enter**. Empieza
sin equipar, también en partidas antiguas. La marca verde menta señala hierba
apta y la rosa señala un obstáculo. Cada nuevo bancal tiene entrada por el sur.
Al ampliar se eliminan los tramos interiores. Desde el centro se puede sembrar o
cosechar y desde el borde sur se puede accionar el portón.

El jeep compra todos los alimentos y ofrece los cinco cultivos y la leche.
El precio de compra es el doble del de venta. Para ajustar esta regla, cambia
`PlayerInventory.BuyPrice`. Usa las flechas, WASD o el stick para elegir la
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
| `Assets/InputSystem_Actions.inputactions` | Añade `Player/Dig` al Input System. Conserva `Jump`, `Interact`, `Previous` y `Next`. |
| `Assets/Art/Sprites/Resources/Huerta.png`, `Huerta.png.meta` | Atlas nuevo. Sustituye los dibujos conservando nombres, pivotes, filtro Point y 32 píxeles por unidad. `Mata` y `Rosal` son los arbustos. `Porton` y `Abierto` representan las dos posiciones. `Lateral`, `Poste`, `VallaBaja`, `LateralBajo` y `CursorPala` completan la huerta. |
| `Assets/Scripts/Farming/CountrysideMap.cs` | Carga el atlas, corrige el recorte del tejado y alinea la base, profundidad y colisión de los arbustos. Conecta huerta, vallas y Berta en las dos escenas. |
| `Assets/Scripts/Farming/GardenFences.cs`, `GardenFences.cs.meta` | Registra colisiones de vallas, completa los perímetros, une bancales, controla portones y calcula saltos válidos. |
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
| `Assets/Scripts/Farming/README.md` | Esta guía de integración y pruebas. |
| `ArtSource/Casita_Exterior.png`, `ArtSource/Huerta_Vista.png`, `ArtSource/Jeep_Compra.png` | Capturas de referencia de Unity fuera de la compilación. |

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
2. Prueba ambos portones desde dentro y fuera. Intenta cerrar sobre los pies.
   Salta un tramo horizontal y otro vertical. Prueba junto a una esquina, con el
   destino ocupado y durante el enfriamiento. Tras aterrizar, la valla vuelve a frenar.
3. Pulsa F sin pala y después con pala sobre camino, estanque, muro, arbusto, valla,
   objeto, personaje y cultivo. Solo debe cambiar la hierba libre. Cava tres parcelas
   en L, abre las entradas, siembra y vuelve a cargar. Verifica el perímetro, las
   entradas abiertas, la semilla y que no se duplique ninguna parcela.
4. Con espacio y saldo suficientes, compra diez tomates por 100 y vende uno por 5.
   El saldo debe bajar 95 y la mochila ganar nueve tomates. Repite sin dinero
   y sin existencias. Las operaciones rechazadas deben dejar ambas cifras intactas.
5. Ejecuta `CrowRaidTests` en EditMode para comprobar las diez tiradas posibles
   sin depender del azar. En el mapa, observa el descenso conjunto de 1,75 s.
   Acércate a 2,25 casillas durante el vuelo o el picoteo para salvar las plantas.
   En otra visita, espera 5 s desde que aterrizan. Pueden desaparecer semillas,
   brotes y frutos. Tras 2 s de vuelo deben desaparecer las tres aves y sus sombras.
