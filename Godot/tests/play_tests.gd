extends SceneTree

## Prueba funcional de la escena sin modificar un archivo de partida.
## Con -- --capture, también guarda imágenes en la caché local de Godot.
var farm
var checks := 0
var failed := false


func _initialize() -> void:
	_run.call_deferred()


func _check(condition: bool, description: String) -> void:
	checks += 1
	if not condition:
		failed = true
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


func _mouse(pressed: bool) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_LEFT
	event.pressed = pressed
	Input.parse_input_event(event)
	Input.flush_buffered_events()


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
	await _capture("seed")
	clock.advance(180)
	farm.hud.clear_message()
	await process_frame
	_check(farm.hud._hint.begins_with("Brote") and farm.hud._hint.contains("Fruta en"),
		"El brote muestra el tiempo de espera")
	await _capture("sprout")
	await _tap(KEY_ENTER)
	_check(bag.count(&"fruit") == 3, "La planta joven no da fruta")
	await _tap(KEY_N)
	await _tap(KEY_ENTER)
	_check(bag.count(&"fruit") == 4, "Un día y cosecha")
	_check(farm.hud._hint.begins_with("Manzano") and farm.hud._hint.contains("Fruta en"),
		"La cosecha conserva el árbol y anuncia la próxima fruta")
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
	while attempt.state == SeedExtractionRound.State.PLAYING:
		# Al cambiar el foco, el motor puede soltar una tecla simulada.
		# Consultar la entrada real en cada fotograma mantiene el control.
		var hold := attempt.indicator < attempt.band_center
		if Input.is_action_pressed(&"extract_hold") != hold:
			_key(KEY_SPACE, hold)
		await process_frame
	_key(KEY_SPACE, false)
	_check(attempt.state == SeedExtractionRound.State.SUCCESS and attempt.inside_seconds == 10.0,
		"Diez segundos siguiendo la franja con Espacio")
	await _capture("success")
	await _tap(KEY_ENTER)
	_check(not farm.extraction.is_active() and bag.count(&"fruit") == 1 and bag.count(&"seed") == 4, "Éxito y cierre")
	await _tap(KEY_D)
	_check(farm.field.moving(), "Movimiento recuperado tras cerrar")
	await _tap(KEY_P)
	_check(not farm.extraction.is_active(), "P espera a que termine el paso")
	for i in 15:
		await process_frame
	_check(grid.player_cell == cell and farm.extraction.is_active(), "P se ejecuta al llegar")
	attempt = farm.extraction._round
	var cursor := attempt.indicator
	_mouse(true)
	for i in 4:
		await process_frame
	_mouse(false)
	_check(attempt.indicator > cursor, "El botón izquierdo también controla la pinza")
	cursor = attempt.indicator
	for i in 4:
		await process_frame
	_check(attempt.indicator < cursor, "Soltar el botón invierte el movimiento de la pinza")
	var subscriptions := bag.changed.get_connections().size()
	farm.extraction.hide()
	_check(not farm.extraction.is_active() and not farm.extraction.is_processing()
		and farm.hud.visible and attempt.state == SeedExtractionRound.State.CANCELLED
		and bag.count(&"fruit") == 1, "Ocultar la extracción libera el mundo sin consumir")
	await _tap(KEY_P)
	_check(farm.extraction.is_active() and attempt != farm.extraction._round
		and bag.changed.get_connections().size() == subscriptions, "Ronda nueva sin duplicar señales")
	bag.equip(&"shovel")
	_check(not farm.extraction.is_active() and farm.hud.visible and bag.count(&"fruit") == 1,
		"Desequipar alicates desde otro sistema cancela la ronda")
	await _tap(KEY_3)
	await _tap(KEY_P)
	bag.apply({&"fruit": -1})
	_check(not farm.extraction.is_active() and farm.hud.visible and bag.count(&"seed") == 4,
		"Retirar la última manzana cancela sin premio")
	await _tap(KEY_P)
	_check(not farm.extraction.is_active(), "P sin fruta no bloquea el huerto")
	bag.apply({&"fruit": 1})
	farm.hud.clear_message()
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
	# El lado este delimita la casilla de salida. Desmonta sólo ese tramo.
	await _tap(KEY_J)
	_check(bag.count(&"wood") == 89 and buildings.structures.size() == 8,
		"J retira sólo el tramo marcado")
	await _tap(KEY_1)
	await _tap(KEY_D)
	await _tap(KEY_F)
	var destination := cell + 2 * Vector2i.RIGHT
	_check(farm.field.moving() and not grid.is_plot(destination), "F no actúa a mitad del paso")
	for i in 15:
		await process_frame
	_check(grid.is_plot(destination) and grid.plots.size() == 2 and buildings.structures.size() == 8
		and bag.count(&"wood") == 89, "F al llegar crea sólo la parcela contigua")
	_key(KEY_S, true)
	await _tap(KEY_J)
	_key(KEY_S, false)
	_check(grid.player_cell == Vector2i(11, 5) and buildings.kind_at(Vector2i(11, 6)) == &""
		and bag.count(&"wood") == 96, "Girar y pulsar J a la vez retira la pieza en la nueva dirección")
	await process_frame
	await process_frame
	await _tap(KEY_S)
	_key(KEY_A, true)
	await _tap(KEY_J)
	_key(KEY_A, false)
	await _tap(KEY_ESCAPE)
	for i in 15:
		await process_frame
	_check(grid.player_cell == Vector2i(11, 6) and buildings.kind_at(Vector2i(10, 6)) == &"gate"
		and bag.count(&"wood") == 96, "Esc descarta el desmontaje pendiente al caminar")
	await _tap(KEY_3)
	await _tap(KEY_P)
	var seeds := bag.count(&"seed")
	farm.extraction.get_parent().remove_child(farm.extraction)
	_check(not farm.extraction.is_active() and farm.hud.visible and bag.count(&"seed") == seeds
		and bag.count(&"fruit") == 1, "Desmontar la interfaz aborta sin cobrar")
	farm.extraction.free()
	print("Verificaciones de escena completadas  ", checks)
	quit(1 if failed else 0)
