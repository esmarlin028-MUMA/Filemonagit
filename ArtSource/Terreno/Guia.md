# Terreno de Filomena

56 piezas de 64 × 64 px. El archivo Filomena_Terreno_8x7.png reúne ocho columnas por siete filas. Indice.csv indica la posición de cada PNG desde la esquina superior izquierda, empezando por la fila 1 y la columna 1.

## Capas

1. Cubre el suelo con las seis variantes Cesped_*. Sus bordes encajan entre sí. Reserva Isla_Cesped e Isla_Margaritas para dibujar pequeños parches de hierba sobre tierra.
2. Superpón los caminos y las parcelas. La transparencia deja ver el suelo a su alrededor.
3. Añade los cultivos y la decoración. Hierba incluye la maceta y Paja incluye dos pacas, una gavilla y paja suelta.

## Caminos

Las letras indican hacia dónde continúa el camino. N es arriba, E derecha, S abajo y O izquierda. Por ejemplo, Camino_NE gira hacia arriba y a la derecha, Camino_EO es horizontal y Camino_NESO es un cruce de cuatro salidas. Camino_Isla es un parche aislado. Las terminaciones _2, _3 y _Piedras alternan la textura del tramo recto. Arena_Lisa y Arena_Piedras sirven como fondo continuo de arena.

## Parcelas

Usa Parcela_Seca o Parcela_Regada para un cultivo individual, o la pareja de surcos. Para una huerta rectangular de dos o más filas y columnas, las letras de Tierra_* indican su posición en la huerta. Ejemplo de tres por tres:

    Tierra_NO   Tierra_N        Tierra_NE
    Tierra_O    Tierra_Centro   Tierra_E
    Tierra_SO   Tierra_S        Tierra_SE

Repite lados y centros para ampliar. Tierra_Centro_2 alterna las piedras. Tierra_Humeda es un fondo oscuro independiente. Tierra_Aislada es una parcela sin surcos de una casilla.

## Escala de referencia en Unity

En una cuadrícula de una unidad por casilla, usa 64 píxeles por unidad, filtro Point y compresión desactivada. Para los PNG individuales, usa Sprite (2D and UI) con modo Single y pivote central para conservar el lienzo completo. Si prefieres la hoja, usa Multiple y corte por tamaño de celda de 64 × 64 con margen y separación de 0.

Filomena_Terreno_Vista.png es una composición de ejemplo con el personaje y cultivos existentes del proyecto.
