class_name OrchardLayout
extends RefCounted

## Casillas de esta escena. No se crean construcciones ni bancales al iniciar.
const SIZE := Vector2i(20, 12)
const SPAWN := Vector2i(9, 5)
const HOUSE := Rect2i(1, 1, 5, 5)
const JEEP := Rect2i(15, 4, 3, 2)
const POND := Rect2i(0, 8, 5, 3)
const BUSHES := [Vector2i(1, 6), Vector2i(5, 6), Vector2i(18, 6), Vector2i(5, 9)]
const TREES := [Vector2i(7, 4), Vector2i(10, 3), Vector2i(13, 3),
		Vector2i(18, 4), Vector2i(13, 6), Vector2i(17, 9)]

static func road(cell: Vector2i) -> bool:
	return cell.y == 7 or (cell.y in [5, 6] and cell.x in [3, 16])


static func prepare(grid: PlotGrid, trees: TreeSystem) -> void:
	for y in SIZE.y:
		for x in SIZE.x:
			var cell := Vector2i(x, y)
			if y < 2 or y > 9 or HOUSE.has_point(cell) or JEEP.has_point(cell) \
					or POND.has_point(cell) or cell in BUSHES:
				grid.block(cell)
			elif road(cell):
				grid.reserve(cell)
	for cell in TREES:
		trees.add_mature(cell)
	grid.set_player_cell(SPAWN)
