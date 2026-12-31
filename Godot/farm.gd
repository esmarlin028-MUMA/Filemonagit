extends Node2D

## Punto de composición. Los sistemas reciben la misma mochila, reloj y cuadrícula.
## Las acciones del mundo siempre apuntan a una sola casilla contigua.
const TOOLS := {&"equip_shovel": &"shovel", &"equip_axe": &"axe", &"equip_pliers": &"pliers"}
const DIRECTIONS := {&"move_up": Vector2i.UP, &"move_down": Vector2i.DOWN,
		&"move_left": Vector2i.LEFT, &"move_right": Vector2i.RIGHT}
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
		return
	if hud.panel != FarmHud.HudMode.NONE:
		_panel_input()
		return
	clock.tick(delta)
	field.animate(delta)
	if field.moving():
		return
	if Input.is_action_just_pressed(&"help"):
		hud.open_panel(FarmHud.HudMode.HELP)
		return
	if Input.is_action_just_pressed(&"shop"):
		hud.open_panel(FarmHud.HudMode.SHOP)
		return
	for action in TOOLS:
		if Input.is_action_just_pressed(action):
			inventory.equip(TOOLS[action])
			hud.clear_message()
	if Input.is_action_just_pressed(&"extract"):
		if not is_instance_valid(extraction) or not extraction.is_inside_tree():
			hud.notify("La mesa de extracción no está disponible.", false)
		elif extraction.start(inventory, stats.anxiety):
			hud.hide()
		elif not inventory.is_equipped(&"pliers"):
			hud.notify("Necesitas tener y equipar los alicates con 3.", false)
		else:
			hud.notify("Recoge una manzana antes de extraer semillas.", false)
		return
	if Input.is_action_just_pressed(&"rest_day"):
		clock.advance(FarmClock.MINUTES_PER_DAY)
		hud.notify("Has descansado un día completo.")
	elif Input.is_action_just_pressed(&"use_tool"):
		_use_tool(target())
	elif Input.is_action_just_pressed(&"interact"):
		_interact(target())
	elif Input.is_action_just_pressed(&"demolish"):
		var before := inventory.count(&"wood")
		if buildings.demolish(target()):
			hud.notify("Pieza retirada. Recuperas %d de madera." % (inventory.count(&"wood") - before))
		else:
			hud.notify("Apunta a una cerca o un portón construido.", false)
	elif Input.is_action_just_pressed(&"build_fence"):
		_build(target(), &"fence")
	elif Input.is_action_just_pressed(&"build_gate"):
		_build(target(), &"gate")
	else:
		_move(delta)
	_update_hint()


func target() -> Vector2i:
	return grid.player_cell + facing


func _move(delta: float) -> void:
	# Una pulsación corta gira a Filomena sin avanzar sobre el destino.
	for action in DIRECTIONS:
		if not Input.is_action_pressed(action):
			continue
		var direction: Vector2i = DIRECTIONS[action]
		if facing != direction:
			facing = direction
			field.face(facing)
			_turn_left = TURN_TIME
			hud.clear_message()
		elif _turn_left > 0.0:
			_turn_left -= delta
		else:
			var previous := grid.player_cell
			if grid.set_player_cell(target()):
				field.walk(previous)
				hud.clear_message()
		return
	_turn_left = 0.0


func _use_tool(cell: Vector2i) -> void:
	if inventory.is_equipped(&"shovel"):
		if shovel.till(cell):
			hud.notify("Tierra lista. Pulsa Enter para sembrar.")
		else:
			hud.notify("Solo puedes labrar hierba libre.", false)
	elif inventory.is_equipped(&"axe"):
		if trees.chop(cell):
			hud.notify("Árbol talado. +%d de madera." % TreeSystem.WOOD_PER_TREE)
		else:
			hud.notify("Usa el hacha frente a un árbol adulto.", false)
	else:
		hud.notify("Pulsa P para extraer semillas con los alicates.")


func _interact(cell: Vector2i) -> void:
	if OrchardLayout.JEEP.has_point(cell):
		hud.open_panel(FarmHud.HudMode.SHOP)
	elif buildings.kind_at(cell) == &"gate":
		if buildings.toggle(cell):
			hud.notify("Portón abierto." if buildings.is_open(cell) else "Portón cerrado.")
	elif trees.trees.has(cell):
		if trees.harvest(cell):
			hud.notify("Recogiste una manzana.")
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
		var percent := floori(tree.growth(clock.total_minutes) * 100)
		if percent < 100:
			hint = "Manzano joven   ·   %d %%" % percent
		else:
			hint = "Manzano   ·   2 y F para talar"
			if tree.has_fruit(clock.total_minutes):
				hint += "   ·   Enter para recoger"
	elif buildings.kind_at(cell) == &"gate":
		hint = "Enter   Cerrar portón" if buildings.is_open(cell) else "Enter   Abrir portón"
		hint += "   ·   J   Retirar"
	elif buildings.kind_at(cell) == &"fence":
		hint = "Cerca   ·   J   Retirar"
	elif OrchardLayout.JEEP.has_point(cell):
		hint = "Enter   Comprar semillas o vender fruta"
	elif grid.is_plot(cell):
		hint = "Enter   Sembrar una semilla"
	elif not grid.can_till(cell):
		hint = "Terreno no cultivable"
	elif inventory.is_equipped(&"shovel"):
		hint = "F   Labrar la tierra"
	elif inventory.is_equipped(&"axe"):
		hint = "F   Talar un árbol adulto"
	else:
		hint = "P   Extraer semillas de una manzana"
	hud.set_hint(hint)
