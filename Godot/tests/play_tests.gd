extends SceneTree

## Prueba funcional de la escena sin modificar un archivo de partida.
## Con -- --capture, también guarda imágenes en la caché local de Godot.
var farm
var checks := 0


func _initialize() -> void:
	_run.call_deferred()


func _check(condition: bool, description: String) -> void:
	checks += 1
	if not condition:
		push_error("FALLO  " + description)
		quit(1)
	else:
		print("OK  ", description)


func _key(code: Key, pressed: bool) -> void:
	var event := InputEventKey.new()
	event.physical_keycode = code
	event.pressed = pressed
	Input.parse_input_event(event)
	Input.flush_buffered_events()


func _tap(code: Key) -> void:
	_key(code, true)
	await process_frame
	_key(code, false)
	await process_frame


func _capture(label: String) -> void:
	if "--capture" not in OS.get_cmdline_user_args():
		return
	await RenderingServer.frame_post_draw
	var image := root.get_texture().get_image()
	_check(image.save_png("res://.godot/" + label + ".png") == OK, "Captura " + label)
	await process_frame


func _run() -> void:
	create_timer(35.0).timeout.connect(func() -> void: quit(1))
	farm = load("res://farm.tscn").instantiate()
	root.add_child(farm)
	await process_frame
	await process_frame
	var bag: FarmInventory = farm.inventory
	var grid: PlotGrid = farm.grid
	var buildings: BuildingSystem = farm.buildings
	var clock: FarmClock = farm.clock
	var trees: TreeSystem = farm.trees
	var plot: Vector2i = farm.target()
	_check(buildings.structures.is_empty() and grid.plots.is_empty(), "Mapa sin construcciones")
	_check(trees.trees.size() == OrchardLayout.TREES.size(), "Arboleda silvestre")
	await _capture("orchard")
	await _tap(KEY_P)
	_check(not farm.extraction.is_active(), "P exige alicates equipados")
	await _tap(KEY_F)
	_check(grid.is_plot(plot) and grid.plots.size() == 1 and buildings.structures.is_empty(), "F solo labra")
	_check(farm.field.soil.get_cell_source_id(plot) == 0, "Suelo visible en el TileMapLayer")
	await _tap(KEY_ENTER)
	_check(trees.trees.has(plot) and bag.count(&"seed") == 1, "Enter consume una semilla")
	await _tap(KEY_ENTER)
	_check(bag.count(&"fruit") == 3, "La planta joven no da fruta")
	await _tap(KEY_N)
	await _tap(KEY_ENTER)
	_check(bag.count(&"fruit") == 4, "Un día y cosecha")
	await _tap(KEY_2)
	await _tap(KEY_F)
	_check(bag.count(&"wood") == 200 and not trees.trees.has(plot) and grid.is_plot(plot), "Tala de adulto")
	await _tap(KEY_B)
	_check(buildings.structures.is_empty() and bag.count(&"wood") == 200, "Construcción rechazada sobre parcela")
	await _tap(KEY_D)
	var cell: Vector2i = farm.target()
	await _tap(KEY_B)
	_check(buildings.kind_at(cell) == &"fence" and bag.count(&"wood") == 190, "Construir cerca")
	await _tap(KEY_J)
	await _tap(KEY_J)
	_check(bag.count(&"wood") == 197 and grid.is_walkable(cell), "J sin doble reembolso")
	await _tap(KEY_G)
	_check(not grid.is_walkable(cell) and bag.count(&"wood") == 177, "Portón cerrado")
	await _tap(KEY_ENTER)
	_check(grid.is_walkable(cell) and buildings.is_open(cell), "Abrir portón")
	await _tap(KEY_ENTER)
	_check(not grid.is_walkable(cell), "Cerrar portón")
	await _tap(KEY_J)
	_check(bag.count(&"wood") == 192 and buildings.structures.is_empty(), "Retirar portón")
	await _tap(KEY_T)
	await _capture("shop")
	await _tap(KEY_ENTER)
	_check(bag.count(&"coins") == 40 and bag.count(&"seed") == 2, "Comprar semilla")
	await _tap(KEY_RIGHT)
	await _tap(KEY_ENTER)
	_check(bag.count(&"coins") == 40 and bag.count(&"seed") == 2, "Rechazar lote sin saldo")
	await _tap(KEY_LEFT)
	await _tap(KEY_DOWN)
	await _tap(KEY_ENTER)
	_check(bag.count(&"coins") == 48 and bag.count(&"fruit") == 3, "Venta de fruta")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_H)
	await _tap(KEY_Q)
	await _tap(KEY_Q)
	await _capture("guide")
	await _tap(KEY_H)
	_check(farm.stats.anxiety == 85, "Ansiedad alta")
	await _tap(KEY_3)
	await _tap(KEY_P)
	_check(farm.extraction.is_active() and farm.extraction._round.multiplier == 3, "Abrir extracción a 3x")
	var frozen := clock.total_minutes
	var before := grid.player_cell
	await _tap(KEY_SPACE)
	await _tap(KEY_N)
	await _tap(KEY_W)
	await _tap(KEY_B)
	_check(clock.total_minutes == frozen and grid.player_cell == before and buildings.structures.is_empty(),
		"El minijuego bloquea reloj, jugador y construcción")
	await _capture("extraction")
	await _tap(KEY_ESCAPE)
	_check(not farm.extraction.is_active() and bag.count(&"fruit") == 3, "Cancelar sin consumir")
	await _tap(KEY_P)
	# Deja caer la pinza a la izquierda sin controlar el minijuego.
	# Se fija la trayectoria sólo en la prueba para evitar rondas aleatorias largas.
	var attempt: SeedExtractionRound = farm.extraction._round
	attempt._rng.seed = 135
	while attempt.state == SeedExtractionRound.State.PLAYING:
		await process_frame
	_check(attempt.state == SeedExtractionRound.State.FAILURE and attempt.outside_seconds == 3.0,
		"Tres segundos fuera provocan un fallo")
	await _tap(KEY_ENTER)
	_check(not farm.extraction.is_active() and bag.count(&"fruit") == 2 and bag.count(&"seed") == 2, "Fallo y cierre")
	await _tap(KEY_P)
	attempt = farm.extraction._round
	var held := false
	while attempt.state == SeedExtractionRound.State.PLAYING:
		if held != (attempt.indicator < attempt.band_center):
			held = not held
			_key(KEY_SPACE, held)
		await process_frame
	_key(KEY_SPACE, false)
	_check(attempt.state == SeedExtractionRound.State.SUCCESS and attempt.inside_seconds == 10.0,
		"Diez segundos siguiendo la franja con Espacio")
	await _capture("success")
	await _tap(KEY_ENTER)
	_check(not farm.extraction.is_active() and bag.count(&"fruit") == 1 and bag.count(&"seed") == 4, "Éxito y cierre")
	await _tap(KEY_D)
	for i in 15:
		await process_frame
	_check(grid.player_cell == cell, "Movimiento recuperado tras cerrar")
	# Componer un pequeño cercado con ambas orientaciones, pagando cada pieza.
	for x in range(8, 12):
		_check(buildings.place(Vector2i(x, 4), &"fence"), "Tramo norte " + str(x))
	for y in [5, 6]:
		_check(buildings.place(Vector2i(8, y), &"gate" if y == 5 else &"fence"), "Tramo oeste " + str(y))
		_check(buildings.place(Vector2i(11, y), &"fence"), "Tramo este " + str(y))
	_check(buildings.place(Vector2i(10, 6), &"gate"), "Puerta sur")
	_check(bag.count(&"wood") == 82, "Coste de siete cercas y dos portones")
	_check(trees.plant(plot) and buildings.toggle(Vector2i(8, 5)), "Replantar y abrir puerta lateral")
	clock.advance(720)
	await process_frame
	await _capture("building")
	_check(farm.field.light.color.b < 1.0, "Iluminación nocturna")
	await _tap(KEY_P)
	var seeds := bag.count(&"seed")
	farm.extraction.get_parent().remove_child(farm.extraction)
	_check(not farm.extraction.is_active() and farm.hud.visible and bag.count(&"seed") == seeds
		and bag.count(&"fruit") == 1, "Desmontar la interfaz aborta sin cobrar")
	farm.extraction.free()
	print("Verificaciones de escena completadas  ", checks)
	quit()
