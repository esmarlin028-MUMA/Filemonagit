extends RefCounted


static func run() -> bool:
	if not _test_ground():
		return false
	if not _test_tree_cycle():
		return false
	if not _test_buildings():
		return false
	if not _test_inventory_observers():
		return false
	if not _test_rejected_rewards():
		return false
	if not _test_occupied_gate_refund():
		return false
	return true


static func _test_ground() -> bool:
	var grid := PlotGrid.new(Vector2i(6, 5))
	var bag := FarmInventory.new({&"shovel": 1, &"wood": 30})
	var shovel := ShovelSystem.new(grid, bag)
	var buildings := BuildingSystem.new(grid, bag)
	var plot := Vector2i(2, 2)
	assert(not shovel.till(plot))
	assert(bag.equip(&"shovel"))
	assert(grid.block(Vector2i.ZERO) and not grid.is_walkable(Vector2i.ZERO))
	assert(grid.reserve(Vector2i.RIGHT) and grid.is_walkable(Vector2i.RIGHT))
	assert(grid.set_player_cell(Vector2i.DOWN))
	for cell in [Vector2i.LEFT, Vector2i(6, 1), Vector2i(1, 5), Vector2i.ZERO,
			Vector2i.RIGHT, Vector2i.DOWN]:
		assert(not shovel.till(cell))
		assert(not buildings.place(cell, &"fence"))
	assert(not grid.is_walkable(Vector2i.LEFT))
	assert(shovel.till(plot))
	assert(grid.is_walkable(plot) and grid.is_plot(plot) and not grid.can_build(plot))
	assert(not shovel.till(plot) and not buildings.place(plot, &"gate"))
	# Dos parcelas contiguas no gastan madera ni generan construcciones.
	assert(shovel.till(plot + Vector2i.RIGHT))
	assert(grid.plots.size() == 2 and buildings.structures.is_empty())
	assert(bag.count(&"wood") == 30)
	return true


static func _test_tree_cycle() -> bool:
	var grid := PlotGrid.new(Vector2i(5, 5))
	var bag := FarmInventory.new({&"seed": 1, &"fruit": 1, &"axe": 1, &"shovel": 1})
	var clock := FarmClock.new()
	var trees := TreeSystem.new(grid, bag, clock)
	var shovel := ShovelSystem.new(grid, bag)
	var plot := Vector2i(1, 2)
	var wild := Vector2i(2, 2)
	assert(not trees.plant(plot))
	assert(bag.equip(&"shovel") and shovel.till(plot))
	assert(not trees.add_mature(plot))
	assert(not trees.plant(plot, &"fruit"))
	assert(bag.count(&"fruit") == 1 and bag.count(&"seed") == 1)
	assert(trees.plant(plot) and not grid.is_walkable(plot))
	assert(not trees.plant(plot) and bag.count(&"seed") == 0)
	var tree: TreePlot = trees.trees[plot]
	assert(tree.growth(clock.total_minutes) == 0.0)
	assert(bag.equip(&"axe"))
	clock.advance(720)
	assert(is_equal_approx(tree.growth(clock.total_minutes), 0.5))
	clock.advance(719)
	assert(not trees.harvest(plot) and not trees.chop(plot))
	clock.advance(1)
	assert(tree.growth(clock.total_minutes) == 1.0 and tree.has_fruit(clock.total_minutes))
	assert(trees.harvest(plot) and not trees.harvest(plot))
	clock.advance(1439)
	assert(not trees.harvest(plot))
	clock.advance(1)
	assert(trees.harvest(plot) and bag.count(&"fruit") == 3)
	assert(trees.chop(plot) and not trees.chop(plot))
	assert(grid.is_plot(plot) and grid.is_walkable(plot) and bag.count(&"wood") == 200)
	assert(not trees.plant(plot) and grid.is_walkable(plot))
	assert(not trees.trees.has(plot))
	assert(bag.apply({&"seed": 1}) and trees.plant(plot))
	assert(trees.add_mature(wild) and not trees.add_mature(wild))
	assert(not grid.can_build(wild) and not grid.can_till(wild))
	assert(bag.equip(&"shovel") and not trees.chop(wild))
	assert(bag.equip(&"axe") and trees.chop(wild))
	assert(grid.can_build(wild) and not grid.is_plot(wild) and bag.count(&"wood") == 400)
	return true


static func _test_buildings() -> bool:
	var grid := PlotGrid.new(Vector2i(4, 4))
	var bag := FarmInventory.new({&"wood": 30})
	var buildings := BuildingSystem.new(grid, bag)
	var fence := Vector2i(1, 1)
	var gate := Vector2i(2, 1)
	assert(not buildings.place(fence, &"unknown"))
	assert(buildings.place(fence, &"fence") and bag.count(&"wood") == 20)
	assert(not buildings.place(fence, &"gate") and not buildings.toggle(fence))
	assert(not grid.is_walkable(fence) and not grid.can_till(fence))
	assert(buildings.place(gate, &"gate") and bag.count(&"wood") == 0)
	assert(not buildings.place(Vector2i.ZERO, &"fence") and grid.can_build(Vector2i.ZERO))
	assert(buildings.kind_at(Vector2i.ZERO) == &"")
	assert(not grid.is_walkable(gate) and not grid.set_player_cell(gate))
	assert(buildings.toggle(gate) and buildings.is_open(gate))
	assert(grid.is_walkable(gate) and not grid.can_build(gate) and not grid.can_till(gate))
	assert(grid.set_player_cell(gate) and not buildings.toggle(gate))
	assert(buildings.is_open(gate) and grid.set_player_cell(Vector2i.ZERO))
	assert(buildings.toggle(gate) and not grid.is_walkable(gate))
	assert(buildings.demolish(fence) and bag.count(&"wood") == 7)
	assert(buildings.demolish(gate) and bag.count(&"wood") == 22)
	assert(buildings.kind_at(gate) == &"" and grid.can_till(gate))
	assert(not buildings.demolish(gate) and bag.count(&"wood") == 22)
	return true


static func _test_inventory_observers() -> bool:
	var grid := PlotGrid.new(Vector2i(3, 3))
	var bag := FarmInventory.new({&"seed": 1, &"axe": 1})
	var clock := FarmClock.new()
	var trees := TreeSystem.new(grid, bag, clock)
	var buildings := BuildingSystem.new(grid, bag)
	var plot := Vector2i.ZERO
	var fence := Vector2i.RIGHT
	assert(grid.till(plot) and bag.equip(&"axe"))

	# Capturar el estado durante la señal, antes de que regrese la operación.
	var snapshots: Array[Array] = []
	var watch_tree := func() -> void:
		snapshots.append([bag.count(&"seed"), bag.count(&"wood"),
			trees.trees.has(plot), grid.is_walkable(plot)])
	bag.changed.connect(watch_tree)
	assert(trees.plant(plot))
	clock.advance(FarmClock.MINUTES_PER_DAY)
	assert(trees.chop(plot))
	assert(not trees.plant(plot))
	bag.changed.disconnect(watch_tree)
	assert(snapshots == [[0, 0, true, false], [0, 200, false, true]])

	snapshots.clear()
	var watch_fence := func() -> void:
		snapshots.append([bag.count(&"wood"), buildings.kind_at(fence),
			grid.is_walkable(fence), grid.can_build(fence)])
	bag.changed.connect(watch_fence)
	assert(buildings.place(fence, &"fence"))
	assert(buildings.demolish(fence))
	assert(not buildings.demolish(fence))
	bag.changed.disconnect(watch_fence)
	assert(snapshots == [[190, &"fence", false, false], [197, &"", true, true]])
	return true


static func _test_rejected_rewards() -> bool:
	var grid := PlotGrid.new(Vector2i(3, 3))
	var bag := FarmInventory.new({&"wood": FarmInventory.MAX_COUNT,
		&"fruit": FarmInventory.MAX_COUNT, &"axe": 1})
	var clock := FarmClock.new()
	var trees := TreeSystem.new(grid, bag, clock)
	var buildings := BuildingSystem.new(grid, bag)
	assert(bag.equip(&"axe") and trees.add_mature(Vector2i.ZERO))
	assert(not trees.chop(Vector2i.ZERO) and not grid.is_walkable(Vector2i.ZERO))
	assert(not trees.harvest(Vector2i.ZERO))
	assert(bag.apply({&"fruit": -1}) and trees.harvest(Vector2i.ZERO))
	assert(buildings.place(Vector2i.RIGHT, &"fence") and bag.apply({&"wood": 10}))
	assert(not buildings.demolish(Vector2i.RIGHT))
	assert(buildings.kind_at(Vector2i.RIGHT) == &"fence" and not grid.is_walkable(Vector2i.RIGHT))
	return true


static func _test_occupied_gate_refund() -> bool:
	var grid := PlotGrid.new(Vector2i(3, 3))
	var bag := FarmInventory.new({&"wood": FarmInventory.MAX_COUNT})
	var buildings := BuildingSystem.new(grid, bag)
	var gate := Vector2i.RIGHT
	assert(buildings.place(gate, &"gate") and buildings.toggle(gate))
	assert(grid.set_player_cell(gate) and bag.apply({&"wood": 20}))
	var events: Array[bool] = []
	bag.changed.connect(func() -> void: events.append(true))
	buildings.changed.connect(func(_cell: Vector2i) -> void: events.append(true))
	assert(bag.can_apply({&"wood": -15}) and not bag.can_apply({&"wood": 15}))
	assert(not buildings.demolish(gate) and events.is_empty())
	assert(bag.count(&"wood") == FarmInventory.MAX_COUNT and buildings.is_open(gate))
	assert(grid.player_cell == gate and not buildings.toggle(gate))
	# Al apartarse Filomena todavía debe quedar un portón en la casilla.
	assert(grid.set_player_cell(Vector2i.ZERO) and not grid.can_build(gate))
	assert(grid.set_player_cell(gate) and bag.apply({&"wood": -15}))
	assert(buildings.demolish(gate) and not buildings.demolish(gate))
	assert(events.size() == 3 and bag.count(&"wood") == FarmInventory.MAX_COUNT)
	assert(grid.set_player_cell(Vector2i.ZERO) and grid.can_build(gate))
	return true
