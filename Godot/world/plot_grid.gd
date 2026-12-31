class_name PlotGrid
extends RefCounted

signal plot_added(cell: Vector2i)

var size: Vector2i
var player_cell := Vector2i(-1, -1)
var plots: Dictionary = {}

# El terreno, los cultivos y las construcciones tienen vidas independientes.
# Un portón abierto sigue ocupando su casilla aunque permita el paso.
var _blocked: Dictionary = {}
var _reserved: Dictionary = {}
var _occupants: Dictionary = {} # Vector2i -> permite el paso


func _init(grid_size: Vector2i) -> void:
	size = grid_size


func in_bounds(cell: Vector2i) -> bool:
	return Rect2i(Vector2i.ZERO, size).has_point(cell)


func is_walkable(cell: Vector2i) -> bool:
	return in_bounds(cell) and not _blocked.has(cell) and _occupants.get(cell, true)


func set_player_cell(cell: Vector2i) -> bool:
	if not is_walkable(cell):
		return false
	player_cell = cell
	return true


func is_plot(cell: Vector2i) -> bool:
	return plots.has(cell)


func _free(cell: Vector2i) -> bool:
	return (in_bounds(cell) and cell != player_cell and not _blocked.has(cell)
		and not _reserved.has(cell) and not _occupants.has(cell))


func can_till(cell: Vector2i) -> bool:
	return _free(cell) and not is_plot(cell)


func can_build(cell: Vector2i) -> bool:
	return _free(cell) and not is_plot(cell)


func block(cell: Vector2i) -> bool:
	if not can_build(cell):
		return false
	_blocked[cell] = true
	return true


func reserve(cell: Vector2i) -> bool:
	if not can_build(cell):
		return false
	_reserved[cell] = true
	return true


func till(cell: Vector2i) -> bool:
	if not can_till(cell):
		return false
	plots[cell] = true
	plot_added.emit(cell)
	return true


func occupy(cell: Vector2i, on_plot: bool = false) -> bool:
	if not _free(cell) or is_plot(cell) != on_plot:
		return false
	_occupants[cell] = false
	return true


func set_passable(cell: Vector2i, passable: bool) -> bool:
	if not _occupants.has(cell) or (not passable and cell == player_cell):
		return false
	_occupants[cell] = passable
	return true


func release(cell: Vector2i) -> void:
	_occupants.erase(cell)
