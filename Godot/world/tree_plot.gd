class_name TreePlot
extends RefCounted

enum Stage { SEED, SPROUT, YOUNG, MATURE }

var planted_at: int
var next_fruit_at: int


func _init(start_minutes: int) -> void:
	planted_at = start_minutes
	next_fruit_at = planted_at + FarmClock.MINUTES_PER_DAY


# El tiempo absoluto conserva el progreso al dormir o saltar varios días.
func growth(now_minutes: int) -> float:
	if now_minutes >= planted_at + FarmClock.MINUTES_PER_DAY:
		return 1.0
	var elapsed := float(now_minutes - planted_at)
	return clampf(elapsed / FarmClock.MINUTES_PER_DAY, 0.0, 1.0)


## La cosecha cambia la fecha de la próxima fruta, nunca la edad del árbol.
func stage(now_minutes: int) -> Stage:
	var ratio := growth(now_minutes)
	if ratio < 0.125:
		return Stage.SEED
	if ratio < 0.375:
		return Stage.SPROUT
	return Stage.YOUNG if ratio < 1.0 else Stage.MATURE


func minutes_to_fruit(now_minutes: int) -> int:
	return maxi(0, next_fruit_at - now_minutes)


func has_fruit(now_minutes: int) -> bool:
	return now_minutes >= next_fruit_at
