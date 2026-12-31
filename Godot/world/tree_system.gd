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


func add_mature(cell: Vector2i) -> bool:
	if not _grid.occupy(cell):
		return false
	trees[cell] = TreePlot.new(_clock.total_minutes - FarmClock.MINUTES_PER_DAY)
	changed.emit(cell)
	return true


func plant(cell: Vector2i, item: StringName = &"seed") -> bool:
	if item != &"seed" or not _grid.occupy(cell, true):
		return false
	if not _inventory.apply({&"seed": -1}):
		_grid.release(cell)
		return false
	trees[cell] = TreePlot.new(_clock.total_minutes)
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
	if tree == null or tree.growth(_clock.total_minutes) < 1.0 or not _inventory.is_equipped(&"axe"):
		return false
	trees.erase(cell)
	if not _inventory.apply({&"wood": WOOD_PER_TREE}):
		trees[cell] = tree
		return false
	# El bancal permanece labrado. Un árbol silvestre deja hierba libre.
	_grid.release(cell)
	changed.emit(cell)
	return true
