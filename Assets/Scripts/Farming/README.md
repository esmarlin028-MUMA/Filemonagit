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
