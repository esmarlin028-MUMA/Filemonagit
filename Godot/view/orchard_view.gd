class_name OrchardView
extends Node2D

## Este nodo adapta la cuadrícula lógica a los atlas de Filomena.
## Cada celda de 64 píxeles se adapta a 48 con filtro de vecino más cercano.
const LAND := preload("res://art/Campina.png")
const WOODS := preload("res://art/Arboleda.png")
const GARDEN := preload("res://art/Huerta.png")
const APPLE := preload("res://art/Manzana.png")
const SEED := preload("res://art/Manzana_01_Semilla.png")
const SPROUT := preload("res://art/Manzana_02_Brote.png")
const WALK := preload("res://art/Filomena_Walk.png")
const TILE := 48
const DIRS := [Vector2i.DOWN, Vector2i.UP, Vector2i.LEFT, Vector2i.RIGHT]
const STEP_TIME := 0.155

@onready var grass: TileMapLayer = $Grass
@onready var roads: TileMapLayer = $Roads
@onready var soil: TileMapLayer = $Soil
@onready var light: CanvasModulate = $Light

var _grid: PlotGrid
var _clock: FarmClock
var _trees: TreeSystem
var _buildings: BuildingSystem
var _from: Vector2i
var _facing := Vector2i.DOWN
var _progress := 1.0
var _stride := 1


func bind(grid: PlotGrid, clock: FarmClock, trees: TreeSystem, buildings: BuildingSystem) -> void:
	_grid = grid
	_clock = clock
	_trees = trees
	_buildings = buildings
	_from = grid.player_cell
	_make_layers()
	grid.plot_added.connect(_show_soil)
	for cell in grid.plots:
		_show_soil(cell)
	clock.advanced.connect(_update_light)
	trees.changed.connect(_refresh)
	buildings.changed.connect(_refresh)
	_update_light(clock.total_minutes)


func _refresh(_cell: Vector2i) -> void:
	queue_redraw()


func _update_light(minutes: int) -> void:
	# Alba de 5 a 8 h y ocaso de 17 a 20 h. La interfaz queda en otro lienzo.
	var hour := float(minutes % FarmClock.MINUTES_PER_DAY) / 60.0
	var sun := smoothstep(5.0, 8.0, hour) * (1.0 - smoothstep(17.0, 20.0, hour))
	light.color = Color("827fb0").lerp(Color.WHITE, sun)
	queue_redraw()


func _make_layers() -> void:
	var atlas := TileSetAtlasSource.new()
	atlas.texture = LAND
	atlas.texture_region_size = Vector2i(64, 64)
	for y in 9:
		for x in 8:
			atlas.create_tile(Vector2i(x, y))
	var tiles := TileSet.new()
	tiles.tile_size = atlas.texture_region_size
	tiles.add_source(atlas, 0)
	for layer in [grass, roads, soil]:
		layer.tile_set = tiles
	for y in _grid.size.y:
		for x in _grid.size.x:
			var cell := Vector2i(x, y)
			var variant := absi(hash(cell)) % 29
			grass.set_cell(cell, 0, Vector2i(variant if variant < 6 else 0, 0))
			if OrchardLayout.road(cell):
				var mask := 0
				var neighbors := [Vector2i.UP, Vector2i.RIGHT, Vector2i.DOWN, Vector2i.LEFT]
				for i in 4:
					if not OrchardLayout.road(cell + neighbors[i]):
						mask |= 1 << i
				roads.set_cell(cell, 0, Vector2i(mask % 8, 7 + (mask >> 3)))


func _show_soil(cell: Vector2i) -> void:
	# La pala únicamente cambia el tilemap de tierra.
	soil.set_cell(cell, 0, Vector2i(0, 4))
	queue_redraw()


func face(direction: Vector2i) -> void:
	_facing = direction
	queue_redraw()


func walk(previous: Vector2i) -> void:
	_from = previous
	_progress = 0
	_stride = 4 - _stride
	queue_redraw()


func moving() -> bool:
	return _progress < 1.0


func animate(delta: float) -> void:
	if moving():
		_progress = minf(1.0, _progress + delta / STEP_TIME)
		queue_redraw()


func _center(cell: Vector2i) -> Vector2:
	return Vector2(cell * TILE) + Vector2.ONE * (TILE / 2)


func _draw() -> void:
	if not _grid:
		return
	var player := _grid.player_cell
	var target := player + _facing
	var feet := _center(_from).lerp(_center(player), _progress).round()
	var player_row := floori(feet.y / TILE)
	draw_texture_rect_region(LAND, Rect2(-18, 383, 257, 161), Rect2(0, 576, 524, 327))
	draw_texture_rect_region(LAND, Rect2(47, 84, 242, 192), Rect2(518, 0, 484, 384))
	draw_texture_rect_region(LAND, Rect2(720, 186, 144, 95), Rect2(514, 389, 188, 118))
	# Hierba decorativa. Se retira de forma visual al cambiar el uso de la casilla.
	for cell in [Vector2i(0, 5), Vector2i(2, 6), Vector2i(6, 2), Vector2i(8, 5),
			Vector2i(11, 6), Vector2i(12, 8), Vector2i(15, 3), Vector2i(17, 6),
			Vector2i(6, 8), Vector2i(15, 9), Vector2i(19, 9), Vector2i(10, 9)]:
		if not _grid.is_plot(cell) and not _buildings.structures.has(cell):
			var source: int = 64 * ((cell.x + cell.y) % 3)
			draw_texture_rect_region(LAND, Rect2(_center(cell) - Vector2(15, 15), Vector2(30, 30)),
				Rect2(source, 384, 64, 64))
	for cell in OrchardLayout.BUSHES:
		draw_texture_rect_region(GARDEN, Rect2(_center(cell) - Vector2(31, 30), Vector2(62, 46)),
			Rect2(64, 0, 64, 48))
	# Orden por la fila de los pies. Un manzano delante de Filomena se vuelve translúcido.
	for row in _grid.size.y:
		for cell in _trees.trees:
			if cell.y != row:
				continue
			var behind: bool = row > player_row and row - player_row <= 2 and absi(cell.x - player.x) <= 1
			_draw_tree(_trees.trees[cell], _center(cell), behind)
		for cell in _buildings.structures:
			if cell.y == row:
				_draw_structure(cell)
		if row == player_row:
			_draw_player(feet)
	if _grid.in_bounds(target) and not moving():
		var tint := Color("afffc4") if _grid.can_till(target) else Color("ff9892")
		if _trees.trees.has(target) or _buildings.structures.has(target) or _grid.is_plot(target) \
				or OrchardLayout.JEEP.has_point(target):
			tint = Color("ffea97")
		draw_texture_rect_region(GARDEN, Rect2(_center(target) - Vector2(23, 23), Vector2(46, 46)),
			Rect2(60, 80, 32, 32), tint)


func _shadow(center: Vector2, width: int) -> void:
	draw_rect(Rect2(center.x - width, center.y - 3, width * 2, 7), Color("3f372747"))
	draw_rect(Rect2(center.x - width + 4, center.y + 4, width * 2 - 8, 2), Color("3f37272e"))


func _draw_player(at: Vector2) -> void:
	_shadow(at, 15)
	var frame := _stride if moving() and _progress < 0.82 else 0
	var region := Rect2(frame * 320, DIRS.find(_facing) * 320, 320, 320)
	draw_texture_rect_region(WALK, Rect2(at - Vector2(42, 74), Vector2(84, 84)), region)


func _draw_tree(tree: TreePlot, at: Vector2, behind: bool) -> void:
	# Las dos primeras etapas comparten el anclaje del tronco y quedan
	# dentro de la parcela. Sólo la copa grande puede ocultar al personaje.
	var stage := tree.stage(_clock.total_minutes)
	var foot := at + Vector2(0, 10)
	if stage == TreePlot.Stage.SEED or stage == TreePlot.Stage.SPROUT:
		var sprite := SEED if stage == TreePlot.Stage.SEED else SPROUT
		_shadow(foot, 8 if stage == TreePlot.Stage.SEED else 12)
		draw_texture_rect(sprite, Rect2(foot - Vector2(32, 57), Vector2(64, 72)), false)
		return
	var growth := tree.growth(_clock.total_minutes)
	var side := 30 + 18 * floori(growth * 5.0)
	var tint := Color(1, 1, 1, 0.48) if behind and side >= 66 else Color.WHITE
	_shadow(foot, 5 + floori(21 * growth))
	var rect := Rect2((foot - Vector2(side * 0.5, side * 0.94)).round(), Vector2(side, side))
	draw_texture_rect_region(WOODS, rect, Rect2(0, 0, 627, 627), tint)
	if tree.has_fruit(_clock.total_minutes):
		for offset in [Vector2(-32, -51), Vector2(8, -70), Vector2(33, -37), Vector2(-9, -34)]:
			draw_texture_rect(APPLE, Rect2(foot + offset - Vector2(10, 10), Vector2(20, 20)), false, tint)


func _draw_structure(cell: Vector2i) -> void:
	var at := _center(cell)
	var is_gate := _buildings.kind_at(cell) == &"gate"
	var horizontal := _buildings.structures.has(cell + Vector2i.LEFT) or _buildings.structures.has(cell + Vector2i.RIGHT)
	var above := _buildings.structures.has(cell + Vector2i.UP)
	var below := _buildings.structures.has(cell + Vector2i.DOWN)
	# Las piezas contiguas se unen sólo dentro de su propia casilla. Girar el
	# dibujo nunca añade objetos a la cuadrícula ni afecta al coste de la obra.
	if not horizontal and (above or below) and is_gate:
		if not _buildings.is_open(cell):
			_vertical_rail(at, -24, 48)
			draw_rect(Rect2(at - Vector2(5, 4), Vector2(10, 8)), Color("703442"))
			draw_rect(Rect2(at - Vector2(3, 2), Vector2(6, 4)), Color("ffda7c"))
		for side in [-1, 1]:
			draw_texture_rect_region(GARDEN, Rect2(at + Vector2(-5, side * 19 - 12), Vector2(10, 17)),
				Rect2(12, 80, 8, 32))
		return
	# En un cruce, mantener libre el hueco del portón horizontal abierto.
	if not _buildings.is_open(cell):
		if above:
			_vertical_rail(at, -24, 24)
		if below:
			_vertical_rail(at, 0, 24)
	if is_gate:
		var source_x := 64 if _buildings.is_open(cell) else 0
		draw_texture_rect_region(GARDEN, Rect2(at - Vector2(24, 22), Vector2(48, 30)),
			Rect2(source_x, 48, 64, 32))
	elif not horizontal and (above or below):
		draw_texture_rect_region(GARDEN, Rect2(at - Vector2(6, 22), Vector2(12, 26)),
			Rect2(12, 80, 8, 32))
	else:
		draw_texture_rect_region(GARDEN, Rect2(at - Vector2(24, 19), Vector2(48, 24)),
			Rect2(20, 80, 32, 16))


func _vertical_rail(at: Vector2, start: int, height: int) -> void:
	draw_texture_rect_region(GARDEN, Rect2(at + Vector2(-4, start), Vector2(8, height)),
		Rect2(52, 80, 6, 32))
