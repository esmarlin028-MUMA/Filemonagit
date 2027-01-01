# Cosecha Pastel · auditoría de Filomena

## Matriz inicial de la revisión v2.1

Estado anterior a los cambios. Referencia de diseño disponible: resumen v2.1 del encargo. El proyecto activo es Unity 6000.0.85f2, URP 2D 17.0.4, Input System 1.20.0. El nombre de carpeta y de los guardados sigue siendo Filomena.

| Área | Estado inicial | Evidencia y decisión |
|---|---|---|
| Escenas | IMPLEMENTED | EditorBuildSettings carga Filemonasave y SampleScene. CountrysideMap soporta la campiña horneada y generada. MainTest y Slice_FarmAndKitchen son pruebas fuera de la compilación. URP2DSceneTemplate es una plantilla. Conservar estas rutas. |
| Segundo motor | IMPLEMENTED | Godot/farm.tscn, farm.gd, core, world, extraction, view y cinco scripts de prueba forman el prototipo independiente del manzanal. No introducir su reloj ni sus datos en Unity. |
| Tiempo y capital | IMPLEMENTED | TimeManager, GameManager y PlayerStats. 360 s por día, cuatro días por capítulo, ocho meses, 6–11–16–22 y 300 monedas. Mantener. |
| Final de partida | BROKEN | CharacterMenu crea GameManager sin EndingManager en campiña. PlayerController2D sigue aceptando movimiento al terminar. MainTest y la prueba del tomate sí tienen EndingManager. |
| Guardado | PARTIAL/WIRED | PlayerSave v1 por escena, reemplazo de archivo, índices posicionales en PlayerInventory, GardenPlots y HouseKitchen. Faltan indicadores de ingredientes y evaluación. Conservar la ranura y migrar las listas. |
| Huerta y economía | BROKEN | GardenPlots usa 45–150 minutos, PlayerInventory vende cinco productos y compra a ×2. Solo tomate, zanahoria y berenjena pertenecen a los 26. Preservar repollo, fresa, manzano, equipo, leche y árboles de partidas previas. |
| Parcelas | PARTIAL/WIRED | FarmPlot, Tomate.asset y Sopa.asset son la demostración con riego y compost. La campiña usa GardenPlots y carece de calidades. No montar una segunda granja en la escena. |
| Agua | MISSING | Dos estanques de descanso. No hay cauce SO, pozo alto, transporte ni inspección. |
| Cocina | BROKEN | HouseKitchen tiene despensa, lavado, corte, cocción, emplatado, cuatro platos y venta. No entrega puntos. CookingSessionManager en la demostración admite aciertos incondicionales. SatisfactionCalculator usa +25 fijo y no aplica agosto. |
| Psicología | PARTIAL/WIRED | La demostración incluye respiración, descarte y vino. Sin precisión de vino, coste completo ni sacrificio en campiña. |
| Narrativa | PARTIAL/WIRED | ChapterData contiene ocho metas, sin registrar evaluaciones. EndingManager declara cuatro desenlaces, deuda sin vía de entrada jugable. |
| Visitas y mercado | MISSING | Hay incursiones de cuervos, Jeep y Berta. No hay encargos, sabotaje de visitas ni comercio prohibido. |
| Gráficos | PARTIAL/WIRED | 133 PNG en Assets, 56 piezas de terreno, 36 estados de cultivo (12 series), 30 iconos de inventario. Cinco series oficiales completas. Conservar VisualCatalog, profundidad Y, atlas, Jolly Lodger, CasitaLuz.shader y perfiles existentes. Faltan 21 series, variantes de agua y desenfoque. |
| Referencias | BROKEN | La prueba del tomate apuntaba a Prado.png eliminado. Seis enlaces de diagnóstico heredados de Renderer2D no resolvían con los paquetes instalados. |
| Audio y pruebas | PARTIAL/WIRED | BertaMilk y BertaMiss. EditMode cubre CrowRaid, MilkingSession y SeedExtraction. Sin pruebas del recorrido de capítulos. |

## Cambios aplicados por archivo

Rutas relativas a `Assets/Scripts` salvo donde se indique. Los supuestos y las diferencias de diseño se detallan en [CHANGELOG_GDD_DIFF.md](CHANGELOG_GDD_DIFF.md).

| Archivo | Intervención |
|---|---|
| Core/TimeManager.cs | Distingue abrir un nuevo día de restaurar la hora. Evita reactivar el sabotaje al cargar. |
| Core/GameManager.cs | Conecta EndingManager una vez. Registra el mejor plato, emite un veredicto por cierre, gestiona agua, encargos, crédito y sacrificio. |
| Core/PlayerSave.cs | Evoluciona el mismo JSON a v2, admite v1 y restaura el límite de salud antes de la salud efectiva. |
| Stats/PlayerStats.cs | Aplica el límite temporal incluso al curar. |
| Narrative/ChapterData.cs | Conserva las metas y concentra los tramos del bono, penalización y jurado. |
| Narrative/EndingManager.cs | Distingue Arresto de Cierre sanitario y conserva las otras rutas. |
| Player/PlayerController2D.cs | Detiene movimiento y saltos al finalizar. El menú sigue disponible para cargar. |
| Farming/CropData.cs | Define los 26 ID, grupos, valores y ciclos de cultivo. Reutiliza los datos para la ficha de tomate. |
| Farming/GardenPlots.cs | Vincula etapas, compost, calidad y restauración de bancales. |
| Player/OrchardInventory.cs | Traduce los índices de semillas sin desplazar al manzano. |
| Player/PlayerInventory.cs | Integra calidades en cosecha, ventas, consumo y guardados. Valida los tamaños anteriores. |
| UI/SeedMenu.cs | Pagina las 29 semillas, incluidas las tres heredadas. |
| UI/JeepShopView.cs | Adecúa las listas de tienda e ingredientes al catálogo ampliado. |
| UI/CharacterMenu.cs | Paginación de mochila y semillas, avisos de agua, visitas, mercado, veredictos y finales. |
| Cooking/SatisfactionCalculator.cs | Misma fórmula y detección de repetición para ambos flujos. |
| Cooking/CookingSessionManager.cs | Comparte las reglas de lote, respiración, vino, precisión, costes y recuperación de la preparación. |
| Cooking/HouseKitchen.cs | Puntúa al servir y persiste el historial. Mantiene las recetas, estaciones e índices originales. |
| UI/HouseKitchenView.cs | Permite acciones de alivio, sacrificio y sazón. Añade el pulso de emplatado y navegación del gabinete. |
| UI/FarmKitchenSlice.cs | Comprueba la oportunidad del intento en la prueba del tomate y comparte los efectos. |
| Farming/CountrysideMap.cs | Dibuja pozo y cauce con variantes y corriente hacia el SO en ambos mapas. |
| UI/PlotSprites.cs | Genera únicamente las fases sin arte propio. |
| UI/VisualCatalog.cs | Reutiliza y libera los sprites generados. |
| Assets/UI/Resources/VisualCatalog.asset | Referencia el arte existente de calabaza y cebolla. |
| Assets/Art/Sprites/Prado.png y su .meta | Recuperados del historial 5ab1536 con el GUID original de la escena del tomate. |
| Assets/Settings/Renderer2D.asset | Actualiza seis referencias antiguas de depuración con los mismos recursos de UniversalRenderPipelineGlobalSettings. |
| Visual/FrustrationEffects.cs | Conecta halo, viñeta, aberración, desenfoque y luz nocturna con el volumen de URP. |
| Farming/README.md | Actualiza la guía de huerta. |
| Cooking/README.md | Describe las estaciones, controles y cálculo compartido. |
| Narrative/README.md | Actualiza las condiciones mensuales y la lista de finales. |
| UI/Editor/ChapterLoopTests.cs | Comprueba cuatro días por cierre, ocho veredictos, restauración y cinco finales. |
| UI/Editor/CookingTests.cs | Cubre los bonos, repetición, costes y acciones de alivio. |
| UI/Editor/CropProgressionTests.cs | Comprueba IDs, crecimiento en abril y julio, calidades y lectura de datos antiguos. |
| UI/Editor/VisualCatalogTests.cs | Verifica asignaciones originales, dimensiones y reutilización de las etapas nuevas. |
| UI/Editor/CountrysideLoopTests.cs | Abre Filemonasave en modo de juego, compra, cocina, restaura un lote en memoria y llega a agosto. |
| sprites_manifest.json | Enumera únicamente el arte pendiente de autor definitivo. Los recursos temporales se generan en ejecución. |

## Probar abril y julio

La ejecución de referencia en Unity 6000.0.85f2 pasó las 25 pruebas existentes. La revisión añade 16 casos. En la copia limpia pasaron los 41, incluido el recorrido en Play Mode. El informe local queda en `Builds/Verification/Filomena-EditMode.xml`. La comprobación de referencias en escenas, prefabs y archivos .asset resolvió los GUID locales y de los paquetes instalados después de recuperar el prado y actualizar Renderer2D.

1. Abre `Assets/Filemonasave.unity` en Unity 6000.0.85f2. Inicia Play. Se empieza en abril a las 06 h con 300 monedas. WASD mueve a Filomena, Enter interactúa y X abre el diario.
2. Cosecha un tomate maduro o cómpralo en el jeep. En una parcela vacía abre el selector de semillas con Enter. Sobre un cultivo en crecimiento, Enter aplica compost y Mayús + Enter consume una ración prohibida. Un tomate nuevo tarda dos días de juego.
3. Entra a la casa y elige **Tomate asado** en el fregadero. Lava y corta en verde. En el horno mantén la temperatura en verde y coloca los tres adornos en orden y al ritmo del indicador. Un tomate normal sin repetición da 50 puntos frente a una meta de 30. Revisa **X → Calendario**.
4. Prueba Espacio para respirar, V para el vino, Mayús + V para vino de sangre y Supr para descartar. La cocina conserva la fase y los ingredientes ya descontados al salir de la estación. La partida se guarda desde el diario una vez cerrada la estación.
5. En julio prepara **Berenjena rellena** con tomate y berenjena. La meta es 62. El día 2 abre **X → Visitas**. Entrega otro tomate para evitar el sabotaje o deja pasar el encargo. Si aparece el aviso el día 3, ve al pozo norte en (36, 36.5) y pulsa R antes del cierre del día 4. Comprueba el paso a agosto. Desde las 16 h el mercado permite comprar a crédito.
6. Para recorrer ambos meses sin esperar 72 minutos, ejecuta `CountrysideLoopTests` en **Window → General → Test Runner → EditMode**. El reloj avanza en la prueba únicamente. Se prueban las transiciones mediante las API del juego, sin simular pulsaciones ni validar visualmente el render.

### Ejecución en PowerShell

Desde la raíz del proyecto con el editor cerrado, ejecuta toda la batería. Con el editor abierto usa el Test Runner de Unity.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.85f2\Editor\Unity.exe'
$project = (Get-Location).Path
$results = Join-Path $env:TEMP 'Filomena-EditMode.xml'
$log = Join-Path $env:TEMP 'Filomena-EditMode.log'
$run = Start-Process -FilePath $unity -WindowStyle Hidden -Wait -PassThru -ArgumentList "-batchmode -nographics -projectPath `"$project`" -runTests -testPlatform EditMode -testResults `"$results`" -logFile `"$log`""
if ($run.ExitCode -ne 0) { throw "Unity devolvió $($run.ExitCode). Revisa $log" }
([xml](Get-Content -Raw $results)).'test-run' | Select-Object total, passed, failed, skipped
```
