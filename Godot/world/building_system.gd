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
	structures[cell] = kind
	if not _inventory.apply({&"wood": -cost}):
		structures.erase(cell)
		_grid.release(cell)
		return false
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
	var refund := {&"wood": floori(COSTS[kind] * 0.75)}
	# Un portón abierto con Filomena dentro no se puede volver a ocupar.
	# Validamos antes de liberarlo, sin emitir señales hasta completar el cambio.
	if not _inventory.can_apply(refund):
		return false
	structures.erase(cell)
	_grid.release(cell)
	_inventory.apply(refund)
	changed.emit(cell)
	return true
