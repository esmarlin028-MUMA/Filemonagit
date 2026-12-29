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
