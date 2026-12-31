class_name FarmPlayerStats
extends RefCounted

signal anxiety_changed(value: int)

var anxiety: int = 0:
	set(value):
		var next := clampi(value, 0, 100)
		if next != anxiety:
			anxiety = next
			anxiety_changed.emit(anxiety)
