class_name SeedExtractionRound
extends RefCounted

## Una ronda independiente del árbol de escenas. Sólo el desenlace modifica la mochila.

## Se emite si faltan los alicates equipados o la fruta durante la ronda.
signal requirements_lost()

enum State { IDLE, PLAYING, SUCCESS, FAILURE, CANCELLED }

const GOAL := 10.0
const GRACE := 3.0
const BAND_WIDTH := 0.29
const PLIERS_SPEED := 0.68
const MAX_STEP := 1.0 / 120.0

var state := State.IDLE
var multiplier := 1
var inside_seconds := 0.0
var outside_seconds := 0.0
var indicator := 0.5
var band_center := 0.5

var _inventory: FarmInventory
var _rng := RandomNumberGenerator.new()
var _leg_seconds := 0.0
var _speed := 0.0
var _desired_speed := 0.0
var _acceleration := 0.0


func start(inventory: FarmInventory, anxiety: int, random_seed: int = -1) -> bool:
	if state != State.IDLE or not _ready_to_extract(inventory):
		return false
	_inventory = inventory
	_inventory.changed.connect(_on_inventory_changed)
	multiplier = 3 if anxiety >= 67 else (2 if anxiety >= 34 else 1)
	if random_seed < 0:
		_rng.randomize()
	else:
		_rng.seed = random_seed
	state = State.PLAYING
	return true


func in_band() -> bool:
	return absf(indicator - band_center) <= BAND_WIDTH * 0.5


func advance(seconds: float, held: bool) -> void:
	if not is_finite(seconds):
		return
	# Los pasos cortos evitan saltarse la banda al bajar los FPS. La ansiedad
	# acelera sólo su trayectoria, nunca la pinza ni los dos cronómetros.
	while seconds > 0.0 and state == State.PLAYING:
		var step := minf(MAX_STEP, seconds)
		var movement := PLIERS_SPEED * step
		indicator = clampf(indicator + (movement if held else -movement), 0.0, 1.0)
		for i in multiplier:
			_move_band(step)
		track_contact(step, in_band())
		seconds -= step


func track_contact(seconds: float, inside: bool) -> void:
	if state != State.PLAYING or seconds <= 0.0 or not is_finite(seconds):
		return
	if inside:
		outside_seconds = 0.0
		inside_seconds += seconds
		if inside_seconds >= GOAL - 1e-9:
			inside_seconds = GOAL
			_resolve(true)
	else:
		outside_seconds += seconds
		if outside_seconds >= GRACE - 1e-9:
			outside_seconds = GRACE
			_resolve(false)


func abort() -> void:
	if state == State.PLAYING:
		state = State.CANCELLED
		_release_inventory()


func _on_inventory_changed() -> void:
	if state == State.PLAYING and not _ready_to_extract(_inventory):
		abort()
		requirements_lost.emit()


func _release_inventory() -> void:
	_inventory.changed.disconnect(_on_inventory_changed)
	_inventory = null


func _ready_to_extract(inventory: FarmInventory) -> bool:
	return inventory != null and inventory.has(&"pliers") \
		and inventory.is_equipped(&"pliers") and inventory.has(&"fruit")


func _resolve(won: bool) -> void:
	var changes := {&"fruit": -1}
	if won:
		changes[&"seed"] = 2
	# El consumo de la última fruta no debe cancelar la ronda. Los observadores
	# de changed ven el resultado definitivo y no pueden repetir el cobro.
	var bag := _inventory
	_release_inventory()
	state = State.SUCCESS if won else State.FAILURE
	if not _ready_to_extract(bag) or not bag.apply(changes):
		state = State.CANCELLED


func _move_band(seconds: float) -> void:
	if _leg_seconds <= 0.0:
		# Tramos de duración variable con pausas breves, giros y aceleraciones.
		if _desired_speed != 0.0 and _rng.randf() < 0.24:
			_speed = 0.0
			_desired_speed = 0.0
			_leg_seconds = _rng.randf_range(0.24, 0.62)
		else:
			var direction := 1.0 if _rng.randi_range(0, 1) == 1 else -1.0
			if band_center < 0.22 or band_center > 0.78:
				direction = signf(0.5 - band_center)
			_desired_speed = direction * _rng.randf_range(0.10, 0.21)
			_acceleration = _rng.randf_range(0.32, 1.25)
			_leg_seconds = _rng.randf_range(0.52, 1.6)
	_leg_seconds -= seconds
	_speed = move_toward(_speed, _desired_speed, _acceleration * seconds)
	var edge := BAND_WIDTH * 0.5
	band_center = clampf(band_center + _speed * seconds, edge, 1.0 - edge)
	if band_center == edge or band_center == 1.0 - edge:
		# Rebotar al tocar un extremo en vez de quedar pegada al borde.
		_speed = -_speed
		_desired_speed = -_desired_speed
