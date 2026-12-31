class_name FarmHud
extends Control

enum HudMode { NONE, SHOP, HELP }

const INK := Color("603f4e")
const ROSE := Color("aa4564")
const CREAM := Color("fff5de")
const GOLD := Color("ffd697")
const MINT := Color("c6ead3")
const BLUSH := Color("ffdada")
const GREEN := Color("326455")
const TOOLS := [&"shovel", &"axe", &"pliers"]
const TITLES := ["Pala", "Hacha", "Alicates"]
const HELP_ROWS := [
	["WASD o flechas", "Pulsa para girar. Mantén para caminar."],
	["1  +  F", "Labra una casilla de hierba libre."],
	["Enter", "Siembra, recoge fruta o acciona un portón."],
	["2  +  F", "Tala un árbol adulto y recoge 200 de madera."],
	["B  /  G", "Crea una cerca por 10 o un portón por 20."],
	["J", "Recupera 7 de madera por cerca o 15 por portón."],
	["3  +  P", "Extrae semillas. Mantén Espacio y suelta para volver."],
	["T", "Compra semillas o vende fruta en el jeep."],
	["N", "Descansa un día. Un manzano tarda 24 h en crecer."],
]

var panel := HudMode.NONE
var buying := true
var quantity := 1
var _inventory: FarmInventory
var _clock: FarmClock
var _stats: FarmPlayerStats
var _hint := ""
var _message := ""
var _remaining := 0.0
var _positive := true


func bind(inventory: FarmInventory, clock: FarmClock, stats: FarmPlayerStats) -> void:
	_inventory = inventory
	_clock = clock
	_stats = stats
	inventory.changed.connect(queue_redraw)
	clock.advanced.connect(_refresh_value)
	stats.anxiety_changed.connect(_refresh_value)
	queue_redraw()


func _refresh_value(_value: int) -> void:
	queue_redraw()


func set_hint(value: String) -> void:
	if _hint != value:
		_hint = value
		queue_redraw()


func notify(message: String, positive: bool = true) -> void:
	_message = message
	_positive = positive
	_remaining = 2.2
	queue_redraw()


func clear_message() -> void:
	_message = ""
	_remaining = 0.0
	queue_redraw()


func _process(delta: float) -> void:
	if _remaining > 0:
		_remaining -= delta
		if _remaining <= 0:
			clear_message()


func open_panel(mode: HudMode) -> void:
	panel = mode
	buying = true
	quantity = 1
	clear_message()


func switch_trade() -> void:
	buying = not buying
	clear_message()


func switch_quantity() -> void:
	quantity = 10 if quantity == 1 else 1
	clear_message()


func _draw() -> void:
	if not _inventory:
		return
	_top()
	_bottom()
	if panel != HudMode.NONE:
		draw_rect(Rect2(Vector2.ZERO, size), Color("40273d77"))
		if panel == HudMode.SHOP:
			_shop()
		else:
			_help()


# Rectángulos escalonados, con dos píxeles de borde y sombra bajo cada panel.
func _box(rect: Rect2, color: Color, corner: int = 4) -> void:
	var p := rect.position
	var s := rect.size
	draw_rect(Rect2(p.x + corner, p.y, s.x - corner * 2, s.y), color)
	draw_rect(Rect2(p.x, p.y + corner, corner, s.y - corner * 2), color)
	draw_rect(Rect2(p.x + s.x - corner, p.y + corner, corner, s.y - corner * 2), color)


func _panel(rect: Rect2, fill: Color = CREAM) -> void:
	_box(Rect2(rect.position + Vector2(0, 4), rect.size), Color("492e3d67"), 7)
	_box(rect, INK, 6)
	_box(rect.grow(-2), Color("edb18a"), 5)
	_box(rect.grow(-4), fill, 4)


func _text(s: String, x: int, y: int, pixels: int = 15, color: Color = INK, center_width: int = 0) -> void:
	var align := HORIZONTAL_ALIGNMENT_CENTER if center_width else HORIZONTAL_ALIGNMENT_LEFT
	draw_string(get_theme_default_font(), Vector2(x, y), s, align,
			center_width if center_width else -1, pixels, color)


func _top() -> void:
	_panel(Rect2(14, 12, 167, 44))
	var day := _clock.hour >= 6 and _clock.hour < 19
	PixelIcons.paint(self, &"sun" if day else &"moon", Vector2(40, 34))
	_text("Día %d" % _clock.day, 62, 40, 16, ROSE)
	_text("%02d:%02d" % [_clock.hour, _clock.minute], 115, 40, 16)
	_panel(Rect2(195, 12, 446, 44))
	var ids := [&"coins", &"wood", &"fruit", &"seed"]
	var labels := ["monedas", "madera", "frutas", "semillas"]
	var xs := [220, 340, 453, 548]
	for i in ids.size():
		PixelIcons.paint(self, ids[i], Vector2(xs[i], 34))
		_text(str(_inventory.count(ids[i])), xs[i] + 21, 33, 16)
		_text(labels[i], xs[i] + 21, 47, 12, ROSE)
	_panel(Rect2(655, 12, 176, 44))
	PixelIcons.paint(self, &"heart", Vector2(681, 34))
	_text("Ansiedad    %d" % _stats.anxiety, 703, 33, 14)
	_box(Rect2(703, 39, 110, 7), Color("dfc5bf"), 2)
	if _stats.anxiety > 0:
		draw_rect(Rect2(703, 39, roundi(1.1 * _stats.anxiety), 7), ROSE)
	_panel(Rect2(845, 12, 101, 44), BLUSH)
	_text("H   Ayuda", 845, 40, 15, INK, 101)


func _bottom() -> void:
	for i in TOOLS.size():
		var x := 14 + i * 74
		var selected := _inventory.is_equipped(TOOLS[i])
		_panel(Rect2(x, 462, 68, 62), MINT if selected else CREAM)
		PixelIcons.paint(self, TOOLS[i], Vector2(x + 36, 485))
		_text(str(i + 1), x + 8, 482, 13, ROSE)
		_text(TITLES[i], x, 515, 13, GREEN if selected else INK, 68)
	_panel(Rect2(246, 462, 474, 62))
	var message := _hint if _message.is_empty() else _message
	_text(message, 247, 488, 15, (GREEN if _positive else ROSE) if _message else INK, 472)
	_text("B   Cerca  10      ·      G   Portón  20      ·      J   Retirar", 247, 512, 14, ROSE, 472)
	_panel(Rect2(732, 462, 214, 62), BLUSH)
	_text("P   Extraer semillas", 750, 488, 15)
	_text("T   Tienda del jeep", 750, 511, 15)


func _shop() -> void:
	_panel(Rect2(228, 105, 504, 330))
	_text("Tienda del jeep", 260, 151, 23, ROSE)
	PixelIcons.paint(self, &"coins", Vector2(604, 144))
	_text(str(_inventory.count(&"coins")), 628, 151, 19)
	for i in 2:
		var active := buying == (i == 0)
		var y := 176 + i * 65
		var id := &"seed" if i == 0 else &"fruit"
		var price := ShopSeedService.SEED_PRICE if i == 0 else ShopSeedService.FRUIT_PRICE
		_box(Rect2(256, y, 448, 57), MINT if active else Color("f1e1d5"))
		PixelIcons.paint(self, id, Vector2(286, y + 28))
		_text("Comprar semillas" if i == 0 else "Vender manzanas", 314, y + 23, 16)
		_text("Mochila   × %d" % _inventory.count(id), 314, y + 44, 13, ROSE)
		_text("× %d" % quantity, 511, y + 35, 16)
		_text("%d monedas" % (price * quantity), 570, y + 35, 15, GREEN)
	_text("Arriba / abajo   Elegir       Izquierda / derecha   Lote", 228, 331, 14, INK, 504)
	if _message:
		_text(_message, 228, 367, 16, GREEN if _positive else ROSE, 504)
	else:
		_text("Elige un lote de 1 o 10 unidades.", 228, 367, 15, INK, 504)
	_text("Enter    Confirmar            Esc    Volver", 228, 407, 16, ROSE, 504)


func _help() -> void:
	_panel(Rect2(158, 52, 644, 436))
	_text("El manzanal", 193, 99, 24, ROSE)
	_text("Esc    Volver", 661, 97)
	for i in HELP_ROWS.size():
		var y := 138 + i * 33
		_text(HELP_ROWS[i][0], 193, y, 15, GREEN)
		_text(HELP_ROWS[i][1], 352, y, 15)
	_box(Rect2(187, 424, 584, 42), BLUSH)
	_text("Q    Probar otra ansiedad     ·     Actual   %d / 100" % _stats.anxiety, 187, 451, 16, ROSE, 584)
