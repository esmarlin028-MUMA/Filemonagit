class_name FarmClock
extends RefCounted

signal advanced(total_minutes: int)

const MINUTES_PER_DAY := 24 * 60
const MINUTES_PER_SECOND := 10.0
# Reservar un día de margen para las fechas de maduración y de nueva cosecha.
const MAX_MINUTES := 9223372036854775807 - MINUTES_PER_DAY

var total_minutes: int = 8 * 60
var day: int:
	get:
		@warning_ignore("integer_division")
		return 1 + total_minutes / MINUTES_PER_DAY
var hour: int:
	get:
		@warning_ignore("integer_division")
		return (total_minutes % MINUTES_PER_DAY) / 60
var minute: int:
	get:
		return total_minutes % 60

var _fraction: float = 0.0


func advance(minutes: int) -> void:
	if minutes <= 0 or minutes > MAX_MINUTES - total_minutes:
		return
	total_minutes += minutes
	advanced.emit(total_minutes)


func tick(delta: float) -> void:
	if delta <= 0.0 or not is_finite(delta) or delta >= MAX_MINUTES / MINUTES_PER_SECOND:
		return
	_fraction += delta * MINUTES_PER_SECOND
	# Evita perder un minuto al sumar muchos fotogramas de 1/60 s.
	var whole_minutes := floori(_fraction + 1e-9)
	_fraction -= whole_minutes
	advance(whole_minutes)
