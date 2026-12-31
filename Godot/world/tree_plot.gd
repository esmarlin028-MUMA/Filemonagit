class_name TreePlot
extends RefCounted

var planted_at: int
var next_fruit_at: int


func _init(start_minutes: int) -> void:
	planted_at = start_minutes
	next_fruit_at = planted_at + FarmClock.MINUTES_PER_DAY


# El tiempo absoluto conserva el progreso al dormir o saltar varios días.
func growth(now_minutes: int) -> float:
	var elapsed := float(now_minutes - planted_at)
	return clampf(elapsed / FarmClock.MINUTES_PER_DAY, 0.0, 1.0)


func has_fruit(now_minutes: int) -> bool:
	return now_minutes >= next_fruit_at
