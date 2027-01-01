extends RefCounted

const State := SeedExtractionRound.State


static func run() -> bool:
	if not _test_requirements():
		return false
	if not _test_accumulation():
		return false
	if not _test_grace_and_cancel():
		return false
	if not _test_inventory_loss():
		return false
	if not _test_result_observers():
		return false
	if not _test_invalid_time():
		return false
	if not _test_scaling():
		return false
	if not _test_motion():
		return false
	return true


static func _bag() -> FarmInventory:
	var bag := FarmInventory.new({&"pliers": 1, &"fruit": 2})
	bag.equip(&"pliers")
	return bag


static func _test_requirements() -> bool:
	var bag := FarmInventory.new({&"fruit": 1})
	var attempt := SeedExtractionRound.new()
	assert(not attempt.start(bag, 0))
	bag.apply({&"pliers": 1})
	assert(not attempt.start(bag, 0))
	bag.equip(&"pliers")
	bag.apply({&"fruit": -1})
	assert(not attempt.start(bag, 0))
	bag.apply({&"fruit": 1, &"seed": FarmInventory.MAX_COUNT})
	assert(attempt.start(bag, 0))
	assert(not attempt.start(bag, 0))
	attempt.track_contact(10.0, true)
	# Sin espacio para las semillas tampoco se descuenta la fruta.
	assert(attempt.state == State.CANCELLED)
	assert(bag.count(&"fruit") == 1 and bag.count(&"seed") == FarmInventory.MAX_COUNT)
	assert(bag.changed.get_connections().is_empty())
	return true


static func _test_accumulation() -> bool:
	var bag := _bag()
	var changes: Array[bool] = []
	bag.changed.connect(func() -> void: changes.append(true))
	var attempt := SeedExtractionRound.new()
	assert(attempt.start(bag, 80))
	attempt.track_contact(4.0, true)
	attempt.track_contact(2.999, false)
	assert(attempt.inside_seconds == 4.0 and attempt.state == State.PLAYING)
	attempt.track_contact(0.5, true)
	assert(attempt.outside_seconds == 0.0)
	attempt.track_contact(2.999, false)
	attempt.track_contact(5.499, true)
	assert(attempt.state == State.PLAYING and changes.is_empty())
	attempt.track_contact(0.001, true)
	assert(attempt.state == State.SUCCESS and attempt.inside_seconds == 10.0)
	attempt.track_contact(10.0, true)
	attempt.abort()
	assert(bag.count(&"fruit") == 1 and bag.count(&"seed") == 2)
	assert(changes.size() == 1 and bag.is_equipped(&"pliers"))
	return true


static func _test_grace_and_cancel() -> bool:
	var bag := _bag()
	var attempt := SeedExtractionRound.new()
	assert(attempt.start(bag, 34))
	attempt.track_contact(2.999, false)
	assert(attempt.state == State.PLAYING)
	attempt.track_contact(0.001, false)
	assert(attempt.state == State.FAILURE and attempt.outside_seconds == 3.0)
	attempt.track_contact(3.0, false)
	assert(bag.count(&"fruit") == 1 and not bag.has(&"seed"))
	var retry := SeedExtractionRound.new()
	assert(retry.start(bag, 0))
	retry.track_contact(9.9, true)
	retry.abort()
	retry.track_contact(2.0, true)
	assert(retry.state == State.CANCELLED and bag.count(&"fruit") == 1 and not bag.has(&"seed"))
	assert(bag.changed.get_connections().is_empty())
	return true


static func _test_inventory_loss() -> bool:
	for reason in [&"switch", &"pliers", &"fruit"]:
		var bag := _bag()
		var attempt := SeedExtractionRound.new()
		var losses: Array[bool] = []
		attempt.requirements_lost.connect(func() -> void: losses.append(true))
		assert(attempt.start(bag, 0))
		attempt.track_contact(9.9, true)
		# Perder una fruta de dos o adquirir otra herramienta no impide continuar.
		assert(bag.apply({&"fruit": -1, &"axe": 1}))
		assert(attempt.state == State.PLAYING and losses.is_empty())
		if reason == &"switch":
			assert(bag.equip(&"axe"))
		else:
			assert(bag.apply({reason: -1}))
		assert(attempt.state == State.CANCELLED and losses.size() == 1)
		assert(bag.changed.get_connections().is_empty())
		attempt.track_contact(1.0, true)
		assert(bag.count(&"fruit") == (0 if reason == &"fruit" else 1))
		assert(not bag.has(&"seed"))
	return true


static func _test_result_observers() -> bool:
	for won in [false, true]:
		var bag := _bag()
		assert(bag.apply({&"fruit": -1}))
		var attempt := SeedExtractionRound.new()
		assert(attempt.start(bag, 0))
		var expected := State.SUCCESS if won else State.FAILURE
		var observed: Array[int] = []
		var listener := func() -> void:
			observed.append(attempt.state)
			# Una llamada durante changed no puede cobrar dos veces ni cancelar.
			attempt.track_contact(10.0, true)
			attempt.abort()
		bag.changed.connect(listener)
		attempt.track_contact(10.0 if won else 3.0, won)
		bag.changed.disconnect(listener)
		assert(observed.size() == 1 and observed[0] == expected and attempt.state == expected)
		assert(not bag.has(&"fruit") and bag.count(&"seed") == (2 if won else 0))
		assert(bag.changed.get_connections().is_empty())
	return true


static func _test_invalid_time() -> bool:
	var bag := _bag()
	var attempt := SeedExtractionRound.new()
	assert(attempt.start(bag, 100))
	for seconds in [NAN, INF, -INF, 0.0, -1.0]:
		attempt.advance(seconds, true)
		attempt.track_contact(seconds, true)
		attempt.track_contact(seconds, false)
	assert(attempt.state == State.PLAYING and bag.count(&"fruit") == 2)
	assert(attempt.indicator == 0.5 and attempt.band_center == 0.5)
	assert(attempt.inside_seconds == 0.0 and attempt.outside_seconds == 0.0)
	attempt.abort()
	return true


static func _test_scaling() -> bool:
	var bag := _bag()
	var slow := SeedExtractionRound.new()
	var medium := SeedExtractionRound.new()
	var fast := SeedExtractionRound.new()
	assert(slow.start(bag, 33, 42) and slow.multiplier == 1)
	assert(medium.start(bag, 34, 42) and medium.multiplier == 2)
	assert(fast.start(bag, 67, 42) and fast.multiplier == 3)
	var upper := SeedExtractionRound.new()
	assert(upper.start(bag, 66) and upper.multiplier == 2)
	# La misma trayectoria tarda la mitad o un tercio, sin acelerar la pinza.
	for _i in range(6):
		slow.advance(SeedExtractionRound.MAX_STEP, true)
	for _i in range(3):
		medium.advance(SeedExtractionRound.MAX_STEP, true)
	for _i in range(2):
		fast.advance(SeedExtractionRound.MAX_STEP, true)
	assert(slow.band_center == medium.band_center and medium.band_center == fast.band_center)
	assert(slow.indicator > medium.indicator and medium.indicator > fast.indicator)
	fast.advance(SeedExtractionRound.MAX_STEP, false)
	assert(fast.indicator < medium.indicator)
	for attempt in [slow, medium, fast, upper]:
		attempt.abort()
	assert(bag.changed.get_connections().is_empty())
	return true


static func _test_motion() -> bool:
	var paused := false
	var changes_direction := false
	var accelerates := false
	var trajectories := {}
	for number in range(4):
		var attempt := SeedExtractionRound.new()
		assert(attempt.start(_bag(), 100, number))
		var previous := 0.0
		# El control ideal puede seguir la franja incluso con ansiedad alta.
		for frame in range(1200):
			var before := attempt.band_center
			attempt.advance(SeedExtractionRound.MAX_STEP, attempt.indicator < before)
			var motion := attempt.band_center - before
			paused = paused or motion == 0.0
			changes_direction = changes_direction or previous * motion < 0.0
			accelerates = accelerates or (previous != 0.0 and absf(motion) > absf(previous))
			previous = motion
			var edge := SeedExtractionRound.BAND_WIDTH * 0.5
			assert(attempt.band_center >= edge and attempt.band_center <= 1.0 - edge)
			if frame == 30:
				trajectories[attempt.band_center] = true
		assert(attempt.state == State.SUCCESS)
	assert(trajectories.size() > 1 and paused and changes_direction and accelerates)
	return true
