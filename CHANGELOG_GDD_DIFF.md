# Diferencias y supuestos de la revisión v2.1

La referencia disponible fue el resumen adjunto. Las siguientes decisiones de integración son provisionales donde faltan tablas de diseño. No se modificó el prototipo Godot.

## Correcciones según la referencia

- Se mantienen los 300 iniciales, los capítulos de 24 minutos, las fases de las 06, 11 y 16 h y el cierre a las 22 h. El último día del mes puntúa antes de avanzar la fecha.
- Los 26 identificadores oficiales se centralizan en CropData. La tienda cobra tres veces el valor base del cultivo en lugar del doble. La leche conserva su tarifa. Las cinco posiciones antiguas de alimentos y las seis de semillas siguen siendo legibles. Repollo, fresa y manzano permanecen como extras locales, sin inventarles identificadores oficiales.
- La cocina aplica calidad 0/10/20, cinco puntos por grupo hasta veinte y un único bono prohibido de 10/18/25 por tramo del calendario. Se descuenta el 30 % de todo el resultado o el 40 % en agosto con Renata. La despensa y el prototipo de sopa usan el mismo cálculo.
- La sospecha a 100 activa Arresto. Se mantiene la ruina por superar 500 de deuda en dos cierres consecutivos y se conserva la derrota existente por perder toda la salud o cordura. Noviembre conserva la separación Puro/Corrupción por uso de acciones prohibidas. La inspección añade Cierre sanitario.

## Decisiones pendientes de las tablas completas

| Área | Decisión aplicada y motivo |
|---|---|
| Cultivos | Tomate conserva los dos días de su ficha. Zanahoria y berenjena ocupan los extremos de uno y tres días por su orden relativo de crecimiento. A falta de fichas, las otras 23 especies usan un día, 8 de energía y venta a 5, los valores de referencia más simples del proyecto. La semilla vale 5 y el producto parte de 15 en la tienda. No se regalan semillas nuevas al cargar. Se conservan los minutos restantes ya guardados. |
| Calidad | El compost ordinario concede Plata y el prohibido consume una ración para Oro y genera lixiviados. Una aplicación por planta en crecimiento. La mochila y el gabinete comparten las cantidades por calidad. Se cocina primero lo mejor, se vende primero lo normal y el ingrediente de menor calidad determina el plato. |
| Cocina | Las cuatro recetas de la casita conservan su índice y satisfacción como base. Se mantiene el lavado previo y la pérdida del lote al tercer fallo. Una repetición es la misma receta en este mes o el anterior. No se suman las dos penalizaciones. El vino de sangre reduce también la frustración y mejora la precisión una sola vez por lote. La sazón se paga al añadirla aunque se descarte. El agua recibe sangre al servir. |
| Sacrificio | Una vez por capítulo, otorga una ración. El límite de salud pasa a 75 y sube 10 la sospecha. Al mes siguiente se recupera el límite sin curación gratuita. El sacrificio, el vino de sangre y el uso de raciones cuentan para Corrupción. |
| Jurado | Se compara el mejor plato, sin acumular puntos por cantidad, con las ocho metas ya existentes. El veredicto aparece en el calendario. No se inventan multas ni bloqueo de capítulos por incumplir una meta. Se usa el mes como nombre funcional salvo para la Chef Renata. |
| Visitas | La visita del día 2 compra un tomate de la mochila al precio de venta del jeep. Atenderla en julio evita el sabotaje de agua del día 3. El mercado abre en la fase nocturna. Una ración cuesta el precio de compra de un tomate y puede pagarse a crédito. Se permite amortizar hasta el saldo disponible sin intereses adicionales. |
| Hidrología | Modelo discreto. El residuo baja al arroyo al cierre diario. Predomina sangre sobre lixiviados. Purgar en el pozo limpia tanto la escorrentía pendiente como el cauce. Se inspecciona el día 4 después del arrastre. Agua sucia implica cierre. En caso de coincidencia tiene prioridad el fin por estadísticas críticas, después deuda, inspección y desenlace de noviembre. |
| Mapa | Se conserva la cuadrícula jugable de 72 × 44, el camino y los edificios existentes para proteger coordenadas guardadas. Las nuevas piezas de agua son transitables. No hay escala física certificada de 20 ha, simulación de viento ni edificios funcionales nuevos para cobertizo, cámara fría o pérgola. |

## Persistencia

PlayerSave sigue usando un JSON por escena y reemplazo temporal. La versión 2 incorpora puntuaciones, encargo, raciones, sacrificio, agua, calidades, modificadores de receta e historial. Se admiten archivos v1, con los valores nuevos vacíos por defecto. Cargar no repite el comienzo del día ni el cierre anterior. No se modifica ningún guardado del jugador durante las pruebas.
