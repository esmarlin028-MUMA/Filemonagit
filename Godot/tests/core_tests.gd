extends RefCounted


static func run() -> bool:
	if not _test_inventory():
		return false
	if not _test_shop():
		return false
	if not _test_clock():
		return false
	if not _test_anxiety():
		return false
	if not _test_seed_sources():
		return false
	return true


static func _test_inventory() -> bool:
	var bag := FarmInventory.new({"wood": 3, &"axe": 2})
	var events: Array[bool] = []
	bag.changed.connect(func() -> void: events.append(true))

	assert(bag.has(&"wood", 3))
	assert(not bag.has(&"wood", -1))
	assert(not bag.has(&"wood", 0))
	assert(not bag.equip(&"wood"))
	assert(not bag.equip(&"pliers"))
	assert(not bag.is_equipped(&""))
	assert(bag.equip(&"axe") and bag.is_equipped(&"axe"))
	assert(bag.equip(&"axe"))
	assert(not bag.equip(&"shovel"))
	assert(bag.equipped == &"axe")
	assert(bag.apply({&"wood": 0}))
	assert(events.size() == 1)

	# Cualquier error anula el lote entero y conserva la herramienta equipada.
	assert(not bag.apply({&"axe": -2, &"wood": -4}))
	assert(not bag.apply({&"wood": 4, &"unknown": 1}))
	assert(not bag.apply({&"wood": 1.5}))
	assert(not bag.apply({&"wood": true}))
	assert(not bag.apply({123: 1}))
	assert(not bag.apply({&"wood": FarmInventory.MAX_COUNT}))
	assert(bag.count(&"wood") == 3 and bag.count(&"axe") == 2)
	assert(bag.is_equipped(&"axe") and events.size() == 1)

	assert(bag.apply({&"axe": -1, &"pliers": 1, &"shovel": 1}))
	assert(bag.is_equipped(&"axe"))
	assert(bag.apply({&"axe": -1}))
	assert(not bag.is_equipped(&"axe") and bag.equipped == &"")
	assert(events.size() == 3)
	assert(bag.equip(&"pliers") and bag.equip(&"shovel"))
	assert(not bag.is_equipped(&"pliers") and bag.is_equipped(&"shovel"))
	assert(FarmInventory.new().count(&"wood") == 0)
	return true


static func _test_shop() -> bool:
	var bag := FarmInventory.new({&"coins": 15, &"fruit": 2})
	var shop := ShopSeedService.new(bag)
	var events: Array[bool] = []
	bag.changed.connect(func() -> void: events.append(true))
	assert(shop.buy() and shop.buy(2))
	assert(bag.count(&"seed") == 3 and bag.count(&"coins") == 0)
	assert(not shop.buy())
	assert(not shop.sell_fruit(3))
	assert(not shop.buy(0) and not shop.buy(-1))
	assert(not shop.sell_fruit(0) and not shop.sell_fruit(-1))
	assert(not shop.buy(FarmInventory.MAX_COUNT))
	assert(not shop.sell_fruit(FarmInventory.MAX_COUNT))
	assert(events.size() == 2)
	assert(shop.sell_fruit(2))
	assert(bag.count(&"coins") == 16 and bag.count(&"fruit") == 0)
	assert(bag.count(&"seed") == 3 and events.size() == 3)

	# No se cobran semillas ni se retira fruta si el saldo final no cabe.
	var full := FarmInventory.new({
		&"coins": FarmInventory.MAX_COUNT, &"seed": FarmInventory.MAX_COUNT, &"fruit": 1,
	})
	var full_shop := ShopSeedService.new(full)
	assert(not full_shop.buy() and not full_shop.sell_fruit())
	assert(full.count(&"coins") == FarmInventory.MAX_COUNT and full.count(&"fruit") == 1)
	return true


static func _test_clock() -> bool:
	var clock := FarmClock.new()
	var times: Array[int] = []
	clock.advanced.connect(func(value: int) -> void: times.append(value))
	assert(clock.day == 1 and clock.hour == 8 and clock.minute == 0)
	clock.advance(-1)
	clock.advance(0)
	clock.tick(-0.1)
	clock.tick(0.05)
	assert(times.is_empty())
	clock.tick(0.05)
	assert(times.size() == 1 and times[0] == 481)
	for _frame in range(60):
		clock.tick(1.0 / 60.0)
	assert(clock.total_minutes == 491)
	clock.advance(FarmClock.MINUTES_PER_DAY - clock.total_minutes)
	assert(clock.day == 2 and clock.hour == 0 and clock.minute == 0)
	clock.advance(2 * FarmClock.MINUTES_PER_DAY + 61)
	assert(clock.day == 4 and clock.hour == 1 and clock.minute == 1)
	assert(times.back() == clock.total_minutes)
	clock.advance(FarmClock.MAX_MINUTES - clock.total_minutes)
	clock.advance(1)
	var late_tree := TreePlot.new(clock.total_minutes)
	assert(not late_tree.has_fruit(clock.total_minutes))
	assert(late_tree.minutes_to_fruit(clock.total_minutes) == FarmClock.MINUTES_PER_DAY)
	return true


static func _test_anxiety() -> bool:
	var stats := FarmPlayerStats.new()
	var levels: Array[int] = []
	stats.anxiety_changed.connect(func(value: int) -> void: levels.append(value))
	assert(stats.anxiety == 0)
	stats.anxiety = 25
	stats.anxiety += 100
	assert(stats.anxiety == 100)
	stats.anxiety = 101
	stats.anxiety -= 150
	assert(stats.anxiety == 0 and levels == [25, 100, 0])
	return true


## Comprueba que la tienda y los alicates alimentan la misma siembra.
static func _test_seed_sources() -> bool:
	var bag := FarmInventory.new({&"shovel": 1, &"pliers": 1, &"coins": ShopSeedService.SEED_PRICE})
	var clock := FarmClock.new()
	var grid := PlotGrid.new(Vector2i(4, 1))
	var shovel := ShovelSystem.new(grid, bag)
	var trees := TreeSystem.new(grid, bag, clock)
	var shop := ShopSeedService.new(bag)
	var first := Vector2i.ZERO
	assert(bag.equip(&"shovel"))
	for x in 4:
		assert(shovel.till(Vector2i(x, 0)))
	assert(not trees.plant(first))
	assert(shop.buy() and not bag.has(&"coins"))
	assert(trees.plant(first) and not bag.has(&"seed"))
	var tree: TreePlot = trees.trees[first]
	assert(tree.stage(clock.total_minutes) == TreePlot.Stage.SEED)
	clock.advance(180)
	assert(tree.stage(clock.total_minutes) == TreePlot.Stage.SPROUT)
	clock.advance(360)
	assert(tree.stage(clock.total_minutes) == TreePlot.Stage.YOUNG)
	clock.advance(899)
	assert(tree.minutes_to_fruit(clock.total_minutes) == 1 and not trees.harvest(first))
	clock.advance(1)
	assert(tree.stage(clock.total_minutes) == TreePlot.Stage.MATURE and trees.harvest(first))
	assert(tree.minutes_to_fruit(clock.total_minutes) == 1440)
	assert(not trees.plant(Vector2i.RIGHT, &"fruit") and not trees.plant(Vector2i.RIGHT))
	assert(bag.count(&"fruit") == 1 and bag.equip(&"pliers"))
	var attempt := SeedExtractionRound.new()
	assert(attempt.start(bag, 0))
	attempt.track_contact(SeedExtractionRound.GOAL, true)
	assert(not bag.has(&"fruit") and bag.count(&"seed") == 2)
	assert(trees.plant(Vector2i.RIGHT) and trees.plant(Vector2i(2, 0)))
	assert(not trees.plant(Vector2i(3, 0)) and not bag.has(&"seed"))
	return true
