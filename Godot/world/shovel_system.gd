class_name ShovelSystem
extends RefCounted

var _grid: PlotGrid
var _inventory: FarmInventory


func _init(grid: PlotGrid, inventory: FarmInventory) -> void:
	_grid = grid
	_inventory = inventory


func till(cell: Vector2i) -> bool:
	# Cavar sólo cambia el suelo de la casilla elegida. Las cercas se construyen aparte.
	return _inventory.is_equipped(&"shovel") and _grid.till(cell)
