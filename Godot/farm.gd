extends Node2D

## Punto de composición. Los sistemas reciben la misma mochila, reloj y cuadrícula.
## Las acciones del mundo siempre apuntan a una sola casilla contigua.
const TOOLS := {&"equip_shovel": &"shovel", &"equip_axe": &"axe", &"equip_pliers": &"pliers"}
const DIRECTIONS := {&"move_up": Vector2i.UP, &"move_down": Vector2i.DOWN,
		&"move_left": Vector2i.LEFT, &"move_right": Vector2i.RIGHT}
const ACTIONS := [&"help", &"shop", &"extract", &"rest_day", &"use_tool",
		&"interact", &"demolish", &"build_fence", &"build_gate"]
const TREE_NAMES := ["Semilla", "Brote", "Manzano joven", "Manzano"]
const TURN_TIME := 0.12

var inventory := FarmInventory.new({
	&"coins": 45, &"fruit": 3, &"seed": 2, &"shovel": 1, &"axe": 1, &"pliers": 1,
})
var clock := FarmClock.new()
var stats := FarmPlayerStats.new()
var grid := PlotGrid.new(OrchardLayout.SIZE)
var shovel := ShovelSystem.new(grid, inventory)
var trees := TreeSystem.new(grid, inventory, clock)
var buildings := BuildingSystem.new(grid, inventory)
var shop := ShopSeedService.new(inventory)
var facing := Vector2i.DOWN
var _turn_left := 0.0
var _pending_action: StringName = &""
var _pending_direction := Vector2i.ZERO

@onready var field: OrchardView = $Field
@onready var hud: FarmHud = $Interface/Hud
@onready var extraction: SeedExtractionMinigame = $Interface/Extraction


func _ready() -> void:
	OrchardLayout.prepare(grid, trees)
	inventory.equip(&"shovel")
	field.bind(grid, clock, trees, buildings)
	hud.bind(inventory, clock, stats)
	extraction.closed.connect(_resume)
	_update_hint()


func _resume() -> void:
	hud.show()
	_update_hint()


func _process(delta: float) -> void:
	if is_instance_valid(extraction) and extraction.is_active():
		_pending_action = &""
		return
	if hud.panel != FarmHud.HudMode.NONE:
		_pending_action = &""
		_panel_input()
		return
	clock.tick(delta)
	field.animate(delta)
	_read_input()
	if field.moving():
		return
	if _pending_action == &"":
		_move(delta)
	else:
		var action := _pending_action
		_pending_action = &""
		_turn(_pending_direction)
		_perform(action, target())
	_update_hint()


func _read_input() -> void:
	# Durante el paso se conserva una sola orden. Al llegar se comprueban
	# el destino, la mochila y la herramienta antes de actuar.
	if Input.is_action_just_pressed(&"cancel_game"):
		_pending_action = &""
		return
	for action in TOOLS:
		if Input.is_action_just_pressed(action):
			# Una F pendiente nunca debe usar una herramienta distinta.
			_pending_action = &""
			if inventory.equip(TOOLS[action]):
				hud.clear_message()
			else:
				hud.notify("Esa herramienta no está en la mochila.", false)
				return
	for action in ACTIONS:
		if Input.is_action_just_pressed(action):
			_pending_action = action
			_pending_direction = _input_direction()
			return


func _perform(action: StringName, cell: Vector2i) -> void:
	match action:
		&"help":
			hud.open_panel(FarmHud.HudMode.HELP)
		&"shop":
			hud.open_panel(FarmHud.HudMode.SHOP)
		&"extract":
			_start_extraction()
		&"rest_day":
			clock.advance(FarmClock.MINUTES_PER_DAY)
			hud.notify("Has descansado un día completo.")
		&"use_tool":
			_use_tool(cell)
		&"interact":
			_interact(cell)
		&"demolish":
			var before := inventory.count(&"wood")
			if buildings.demolish(cell):
				hud.notify("Pieza retirada. Recuperas %d de madera." % (inventory.count(&"wood") - before))
			elif buildings.kind_at(cell) != &"":
				hud.notify("No hay espacio para recuperar la madera.", false)
			else:
				hud.notify("Apunta a una cerca o un portón construido.", false)
		&"build_fence":
			_build(cell, &"fence")
		&"build_gate":
			_build(cell, &"gate")


func _start_extraction() -> void:
	if not is_instance_valid(extraction) or not extraction.is_inside_tree():
		hud.notify("La mesa de extracción no está disponible.", false)
	elif extraction.start(inventory, stats.anxiety):
		hud.hide()
	elif not inventory.is_equipped(&"pliers"):
		hud.notify("Necesitas tener y equipar los alicates con 3.", false)
	else:
		hud.notify("Recoge una manzana antes de extraer semillas.", false)


func target() -> Vector2i:
	return grid.player_cell + facing


func _input_direction() -> Vector2i:
	# Al cambiar de dirección se puede seguir sujetando la tecla anterior.
	for action in DIRECTIONS:
		if Input.is_action_just_pressed(action):
			return DIRECTIONS[action]
	for action in DIRECTIONS:
		if Input.is_action_pressed(action):
			return DIRECTIONS[action]
	return Vector2i.ZERO


func _turn(direction: Vector2i) -> void:
	if direction != Vector2i.ZERO and facing != direction:
		facing = direction
		field.face(facing)
		_turn_left = TURN_TIME
		hud.clear_message()


func _move(delta: float) -> void:
	# Una pulsación corta gira a Filomena sin avanzar sobre el destino.
	var direction := _input_direction()
	if direction == Vector2i.ZERO:
		_turn_left = 0.0
		return
	if facing != direction:
		_turn(direction)
		return
	if _turn_left > 0.0:
		_turn_left -= delta
		return
	var previous := grid.player_cell
	if grid.set_player_cell(target()):
		field.walk(previous)
		hud.clear_message()


func _use_tool(cell: Vector2i) -> void:
	if inventory.is_equipped(&"shovel"):
		if shovel.till(cell):
			hud.notify("Tierra lista. Pulsa Enter para sembrar.")
		else:
			hud.notify("Solo puedes labrar hierba libre.", false)
	elif inventory.is_equipped(&"axe"):
		if trees.chop(cell):
			hud.notify("Árbol talado. +%d de madera." % TreeSystem.WOOD_PER_TREE)
		elif trees.trees.has(cell) and trees.trees[cell].stage(clock.total_minutes) == TreePlot.Stage.MATURE:
			hud.notify("No hay espacio para guardar la madera.", false)
		else:
			hud.notify("Usa el hacha frente a un árbol adulto.", false)
	elif inventory.is_equipped(&"pliers"):
		hud.notify("Pulsa P para extraer semillas con los alicates.")
	else:
		hud.notify("Elige una herramienta de la mochila.", false)


func _interact(cell: Vector2i) -> void:
	if OrchardLayout.JEEP.has_point(cell):
		hud.open_panel(FarmHud.HudMode.SHOP)
	elif buildings.kind_at(cell) == &"gate":
		if buildings.toggle(cell):
			hud.notify("Portón abierto." if buildings.is_open(cell) else "Portón cerrado.")
	elif trees.trees.has(cell):
		if trees.harvest(cell):
			hud.notify("Recogiste una manzana.")
		elif trees.trees[cell].has_fruit(clock.total_minutes):
			hud.notify("No hay espacio para guardar la manzana.", false)
		else:
			hud.notify("Aún no hay fruta madura.", false)
	elif grid.is_plot(cell):
		if trees.plant(cell):
			hud.notify("Semilla plantada. Madurará dentro de 24 horas.")
		else:
			hud.notify("Sin semillas. Compra con T o extrae con P.", false)
	else:
		hud.notify("Apunta a una parcela, un árbol, el jeep o un portón.", false)


func _build(cell: Vector2i, kind: StringName) -> void:
	var cost: int = BuildingSystem.COSTS[kind]
	if not grid.can_build(cell):
		hud.notify("Elige hierba libre para construir.", false)
	elif not buildings.place(cell, kind):
		hud.notify("Necesitas %d de madera. Tala un árbol con el hacha." % cost, false)
	elif kind == &"gate":
		hud.notify("Portón colocado. Enter para abrirlo.")
	else:
		hud.notify("Cerca colocada. J para desmontarla.")


func _panel_input() -> void:
	if Input.is_action_just_pressed(&"cancel_game"):
		hud.open_panel(FarmHud.HudMode.NONE)
	elif hud.panel == FarmHud.HudMode.HELP:
		if Input.is_action_just_pressed(&"help"):
			hud.open_panel(FarmHud.HudMode.NONE)
		elif Input.is_action_just_pressed(&"change_anxiety"):
			# Selector de prueba para el adaptador. El juego anfitrión puede
			# alimentar stats.anxiety directamente desde su propia simulación.
			stats.anxiety = 50 if stats.anxiety < 34 else (85 if stats.anxiety < 67 else 0)
	elif Input.is_action_just_pressed(&"shop"):
		hud.open_panel(FarmHud.HudMode.NONE)
	elif Input.is_action_just_pressed(&"move_up") or Input.is_action_just_pressed(&"move_down"):
		hud.switch_trade()
	elif Input.is_action_just_pressed(&"move_left") or Input.is_action_just_pressed(&"move_right"):
		hud.switch_quantity()
	elif Input.is_action_just_pressed(&"interact"):
		if hud.buying:
			var bought := shop.buy(hud.quantity)
			hud.notify("Compra completada." if bought else "Faltan monedas o espacio.", bought)
		else:
			var sold := shop.sell_fruit(hud.quantity)
			hud.notify("Venta completada." if sold else "Faltan manzanas o espacio.", sold)


func _update_hint() -> void:
	var cell := target()
	var tree: TreePlot = trees.trees.get(cell)
	var hint := "Hierba libre"
	if tree != null:
		var stage := tree.stage(clock.total_minutes)
		var remaining := tree.minutes_to_fruit(clock.total_minutes)
		if remaining == 0:
			hint = "Manzano   ·   Enter para recoger   ·   2 y F para talar"
		else:
			@warning_ignore("integer_division")
			hint = "%s   ·   Fruta en %02d h %02d min" % [TREE_NAMES[stage], remaining / 60, remaining % 60]
			if stage == TreePlot.Stage.MATURE:
				hint += "   ·   2 y F para talar"
	elif buildings.kind_at(cell) == &"gate":
		hint = "Enter   Cerrar portón" if buildings.is_open(cell) else "Enter   Abrir portón"
		hint += "   ·   J   Retirar"
	elif buildings.kind_at(cell) == &"fence":
		hint = "Cerca   ·   J   Retirar"
	elif OrchardLayout.JEEP.has_point(cell):
		hint = "Enter   Comprar semillas o vender fruta"
	elif grid.is_plot(cell):
		hint = "Enter   Sembrar una semilla" if inventory.has(&"seed") else "Sin semillas   ·   T   Comprar   ·   P   Extraer"
	elif not grid.can_till(cell):
		hint = "Terreno no cultivable"
	elif inventory.is_equipped(&"shovel"):
		hint = "F   Labrar la tierra"
	elif inventory.is_equipped(&"axe"):
		hint = "F   Talar un árbol adulto"
	elif inventory.is_equipped(&"pliers"):
		hint = "P   Extraer semillas de una manzana"
	else:
		hint = "Elige una herramienta de la mochila."
	hud.set_hint(hint)
