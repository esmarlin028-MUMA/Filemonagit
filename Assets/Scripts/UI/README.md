# Filomena · UI

## Alcance previsto

- Mostrar el HUD de estilo pastel con las cuatro barras críticas, sin revelar la Sospecha.
- Gestionar el anillo de luz y la viñeta.
- Aplicar aberración cromática y borrosidad según la Frustración.

## Catálogo visual

Al importar los scripts por primera vez, si falta la carpeta Resources de UI, el Editor prepara
`Assets/UI/Resources/VisualCatalog.asset`. También se puede crear desde **Filomena → Crear catálogo visual de prueba**.
El generador conserva cualquier catálogo existente. Las tres fichas de prueba se guardan dentro del catálogo.

En el Inspector, sustituye cada ficha por el recurso real de capítulo, cultivo o receta y asigna
un sprite, un prefab o ambos. Usa una fila por ficha. La búsqueda compara referencias y toma
la primera coincidencia con recursos visuales asignados.

Añade `DataVisualView` al objeto que presenta el dato. Asigna `Image` para el HUD,
`World Sprite` para un SpriteRenderer o `Prefab Parent` para instanciar un prefab.
Si dejas `Catalog` vacío se carga el catálogo predeterminado. Llama a `Show(ficha)`
al cambiar la selección y a `Clear()` para retirar la representación.

## Vistas reactivas

Al cargar `MainTest`, `GameHud` se instala en el Canvas durante la ejecución. Reutiliza
la sesión de cocina activa o añade un `CookingSessionManager` al objeto de los gestores.
En otras escenas, añade `GameHud` al Canvas y asigna los gestores en el Inspector.
El panel aparece al iniciar una receta, se oculta al descartarla y muestra la puntuación
durante tres segundos al completarla. El cierre escucha `GameManager.GameEnded`.

En el catálogo, añade filas en `Variants` para cada cultivo, etapa y calidad.
La etapa es Semilla al plantar, Brote durante el crecimiento y Maduro al completar los días.
Si falta una variante, se busca primero la calidad Normal de esa etapa y luego el sprite
general del cultivo. Una parcela vacía queda sin sprite.

`MainTest` añade un hijo con `FarmPlotView` a cada parcela presente al cargar la escena.
Para parcelas creadas después, añade el componente a un hijo con su propio SpriteRenderer.

## Riego y cosecha

En cada variante, asigna el sprite seco a `Sprite` y el húmedo a `Watered Sprite`.
Sin imágenes asignadas, la vista genera pixel art temporal. Al regar hay un pulso de
0,18 s y al cosechar se desvanece una copia luminosa durante 0,24 s.

Fuera de Play Mode, **Filomena → Crear Animator de riego**
genera un controlador editable para las vistas a escala local unitaria. Sin controlador
se usa el pulso por código. Desactiva PlotFeedback si solo quieres revisar los sprites.

## Prueba de un solo ciclo en MainTest

En Play Mode abre **Filomena → Probar parcela en MainTest**, vuelve a la ventana Game
y pulsa Enter para ejecutar la acción indicada. Siembra una vez y repite dos veces
la secuencia de regar y simular un día. Cosecha y cocina la sopa. Cada pulsación durante
la receta simula el éxito de una fase. El HUD debe indicar 30 puntos al emplatar
(25 de base y 5 por un grupo agrícola). Enter permite repetir la prueba.

La parcela usa días locales. El reloj general sigue a su velocidad habitual. La receta
temporal usa la referencia y calidad de la cosecha. Al salir de Play Mode se descartan
los datos de prueba.

Los sprites miden 16 × 18 píxeles a 16 PPU con filtrado Point. La cámara ortográfica
usa una ampliación entera de los píxeles en reposo. En la capa Default el cultivo usa
orden 10, el destello 11 y la comida 12. El Canvas Overlay se escala desde 1920 × 1080
con un peso de 0,5 por eje. Comprueba que el aviso superior, las barras y la receta
dejen libre el centro de la pantalla.
