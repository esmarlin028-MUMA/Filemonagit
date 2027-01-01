class_name FarmInventory
extends RefCounted

signal changed()

const MAX_COUNT := 9223372036854775807
const TOOLS := [&"pliers", &"shovel", &"axe"]

var equipped: StringName:
	get:
		return _equipped
	set(value):
		equip(value)

var _equipped: StringName = &""
var _counts := {
	&"wood": 0,
	&"coins": 0,
	&"fruit": 0,
	&"seed": 0,
	&"pliers": 0,
	&"shovel": 0,
	&"axe": 0,
}


func _init(initial: Dictionary = {}) -> void:
	apply(initial)


func count(id: StringName) -> int:
	return _counts.get(id, 0)


func has(id: StringName, amount: int = 1) -> bool:
	return amount > 0 and count(id) >= amount


## Valida el lote sin modificar las existencias ni emitir señales.
func can_apply(delta: Dictionary) -> bool:
	return _apply(delta, false)


## Un solo cambio para toda la operación, incluso si se retira la herramienta en uso.
func apply(delta: Dictionary) -> bool:
	return _apply(delta, true)


func _apply(delta: Dictionary, commit: bool) -> bool:
	var updated := _counts.duplicate()
	for key in delta:
		if typeof(key) not in [TYPE_STRING_NAME, TYPE_STRING] or typeof(delta[key]) != TYPE_INT:
			return false
		var id := StringName(key)
		if not updated.has(id):
			return false
		var current: int = updated[id]
		var amount: int = delta[key]
		# Comprobar ambos límites antes de sumar evita desbordar el entero.
		if amount < -current or amount > MAX_COUNT - current:
			return false
		updated[id] = current + amount

	if commit and updated != _counts:
		_counts = updated
		if not has(_equipped):
			_equipped = &""
		changed.emit()
	return true


func equip(id: StringName) -> bool:
	if id not in TOOLS or not has(id):
		return false
	if id != _equipped:
		_equipped = id
		changed.emit()
	return true


func is_equipped(id: StringName) -> bool:
	return id == _equipped and has(id)
