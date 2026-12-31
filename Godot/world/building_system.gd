class_name BuildingSystem
extends RefCounted

signal changed(cell: Vector2i)

const COSTS := {&"fence": 10, &"gate": 20}

var structures: Dictionary = {} # Vector2i -> StringName
var _grid: PlotGrid
var _inventory: FarmInventory


func _init(grid: PlotGrid, inventory: FarmInventory) -> void:
	_grid = grid
	_inventory = inventory


func kind_at(cell: Vector2i) -> StringName:
	return structures.get(cell, &"")


func is_open(cell: Vector2i) -> bool:
	return kind_at(cell) == &"gate" and _grid.is_walkable(cell)


func place(cell: Vector2i, kind: StringName) -> bool:
	if not COSTS.has(kind) or not _grid.occupy(cell):
		return false
	var cost: int = COSTS[kind]
	if not _inventory.apply({&"wood": -cost}):
		_grid.release(cell)
		return false
	structures[cell] = kind
	changed.emit(cell)
	return true


func toggle(cell: Vector2i) -> bool:
	if kind_at(cell) != &"gate" or not _grid.set_passable(cell, not is_open(cell)):
		return false
	changed.emit(cell)
	return true


func demolish(cell: Vector2i) -> bool:
	var kind := kind_at(cell)
	if kind == &"":
		return false
	# Se devuelve el 75 % del coste, redondeado hacia abajo por pieza.
	var refund := floori(COSTS[kind] * 0.75)
	structures.erase(cell)
	if not _inventory.apply({&"wood": refund}):
		structures[cell] = kind
		return false
	_grid.release(cell)
	changed.emit(cell)
	return true
