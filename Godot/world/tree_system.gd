class_name TreeSystem
extends RefCounted

signal changed(cell: Vector2i)

const WOOD_PER_TREE := 200

var trees: Dictionary = {} # Vector2i -> TreePlot
var _grid: PlotGrid
var _inventory: FarmInventory
var _clock: FarmClock


func _init(grid: PlotGrid, inventory: FarmInventory, clock: FarmClock) -> void:
	_grid = grid
	_inventory = inventory
	_clock = clock


## Al cargar el mapa se registran los manzanos silvestres sobre hierba.
## Las acciones del jugador siempre pasan por plant() y exigen una semilla.
func add_mature(cell: Vector2i) -> bool:
	if not _grid.occupy(cell):
		return false
	trees[cell] = TreePlot.new(_clock.total_minutes - FarmClock.MINUTES_PER_DAY)
	changed.emit(cell)
	return true


func plant(cell: Vector2i, item: StringName = &"seed") -> bool:
	if item != &"seed" or not _inventory.has(item) or not _grid.occupy(cell, true):
		return false
	# La señal de la mochila ya debe encontrar el árbol en la parcela.
	trees[cell] = TreePlot.new(_clock.total_minutes)
	if not _inventory.apply({&"seed": -1}):
		trees.erase(cell)
		_grid.release(cell)
		return false
	changed.emit(cell)
	return true


func harvest(cell: Vector2i) -> bool:
	var tree: TreePlot = trees.get(cell)
	if tree == null or not tree.has_fruit(_clock.total_minutes):
		return false
	# Sólo hay una fruta disponible, incluso tras varios días sin recogerla.
	var previous := tree.next_fruit_at
	tree.next_fruit_at = _clock.total_minutes + FarmClock.MINUTES_PER_DAY
	if not _inventory.apply({&"fruit": 1}):
		tree.next_fruit_at = previous
		return false
	changed.emit(cell)
	return true


func chop(cell: Vector2i) -> bool:
	var tree: TreePlot = trees.get(cell)
	if tree == null or tree.stage(_clock.total_minutes) != TreePlot.Stage.MATURE or not _inventory.is_equipped(&"axe"):
		return false
	var reward := {&"wood": WOOD_PER_TREE}
	if not _inventory.can_apply(reward):
		return false
	# El bancal permanece labrado. Un árbol silvestre deja hierba libre.
	trees.erase(cell)
	_grid.release(cell)
	_inventory.apply(reward)
	changed.emit(cell)
	return true
