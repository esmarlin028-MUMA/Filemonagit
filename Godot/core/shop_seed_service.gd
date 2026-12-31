class_name ShopSeedService
extends RefCounted

const SEED_PRICE := 5
const FRUIT_PRICE := 8

var _inventory: FarmInventory


func _init(inventory: FarmInventory) -> void:
	_inventory = inventory


func buy(quantity: int = 1) -> bool:
	# Validar el tamaño del lote antes de multiplicar por el precio.
	@warning_ignore("integer_division")
	if quantity <= 0 or quantity > FarmInventory.MAX_COUNT / SEED_PRICE:
		return false
	return _inventory.apply({&"coins": -quantity * SEED_PRICE, &"seed": quantity})


func sell_fruit(quantity: int = 1) -> bool:
	@warning_ignore("integer_division")
	if quantity <= 0 or quantity > FarmInventory.MAX_COUNT / FRUIT_PRICE:
		return false
	return _inventory.apply({&"fruit": -quantity, &"coins": quantity * FRUIT_PRICE})
