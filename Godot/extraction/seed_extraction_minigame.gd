class_name SeedExtractionMinigame
extends Control

signal closed()

const State := SeedExtractionRound.State
const APPLE := preload("res://art/Manzana.png")
const INK := Color("#603f4e")
const ROSE := Color("#aa4564")
const CREAM := Color("#fff5de")
const GREEN := Color("#346652")
const MINT := Color("#9cdbab")
const PANEL := Vector2(484, 292)
const TRACK := Rect2(36, 120, 412, 34)

# Pinza de píxeles con dos mangos, remache de latón y puntas de acero.
const PLIERS := [
	".##.......##.",
	"#rr#.....#rr#",
	"#rp#.....#pr#",
	"#rp#.....#pr#",
	".#rr#...#rr#.",
	"..#rr###rr#..",
	"...##yyy##...",
	"....#ywy#....",
	"....#yyy#....",
	"...#ss#ss#...",
	"...#ws#sw#...",
	"...#ws#sw#...",
	"....#s#s#....",
	".....###.....",
]
const PALETTE := {
	"#": INK, "r": ROSE, "p": Color("#ffa6a3"), "y": Color("#ffcc68"),
	"s": Color("#98b3c9"), "w": Color("#ffffff"),
}

var _round: SeedExtractionRound


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	mouse_filter = Control.MOUSE_FILTER_STOP
	visible = is_active()
	set_process(visible)
	hidden.connect(abort)


func start(inventory: FarmInventory, anxiety: int) -> bool:
	if is_active():
		return false
	var attempt := SeedExtractionRound.new()
	if not attempt.start(inventory, anxiety):
		return false
	_round = attempt
	_round.requirements_lost.connect(abort)
	show()
	set_process(true)
	queue_redraw()
	return true


func is_active() -> bool:
	return _round != null


func abort() -> void:
	if not is_active():
		return
	_round.requirements_lost.disconnect(abort)
	_round.abort()
	_round = null
	set_process(false)
	hide()
	closed.emit()


func _exit_tree() -> void:
	abort()


func _dismiss(attempt: SeedExtractionRound) -> void:
	# Un cierre pendiente de la ronda anterior no debe afectar a la nueva.
	if _round == attempt:
		abort()


func _process(delta: float) -> void:
	if not is_active() or not is_visible_in_tree():
		abort()
		return
	var playing := _round.state == State.PLAYING
	if Input.is_action_just_pressed(&"cancel_game") or (
		not playing and Input.is_action_just_pressed(&"interact")
	):
		# El mundo sigue bloqueado este fotograma para no reutilizar Enter.
		_dismiss.call_deferred(_round)
		return
	if playing:
		_round.advance(delta, Input.is_action_pressed(&"extract_hold"))
		queue_redraw()


func _draw() -> void:
	if not is_active():
		return
	draw_rect(Rect2(Vector2.ZERO, size), Color("#3020376e"))
	draw_set_transform(((size - PANEL) * 0.5).round())
	_box(Rect2(0, 7, 484, 292), Color("#30203770"), 9)
	_box(Rect2(Vector2.ZERO, PANEL), INK, 9)
	_box(Rect2(3, 3, 478, 286), Color("#f3b694"), 7)
	_box(Rect2(6, 6, 472, 280), CREAM, 5)
	draw_texture_rect(APPLE, Rect2(23, 12, 44, 44), false)
	_text("Extraer semillas", 76, 44, 23, INK)
	_box(Rect2(335, 21, 126, 31), Color("#f6dadd"), 4)
	_text("Ansiedad ×%d" % _round.multiplier, 335, 42, 15, ROSE, 126)
	if _round.state == State.PLAYING:
		_text("Mantén la punta de la pinza en la franja verde.", 0, 78, 16, INK, 484)
		_draw_track()
		_draw_controls()
	else:
		_draw_result()
	_draw_meters()
	draw_rect(Rect2(25, 226, 434, 2), Color("#eacbb3"))


func _draw_track() -> void:
	var cursor := roundi(TRACK.position.x + TRACK.size.x * _round.indicator)
	var width := roundi(TRACK.size.x * SeedExtractionRound.BAND_WIDTH)
	var left := roundi(TRACK.position.x + TRACK.size.x * _round.band_center - width * 0.5)
	_box(TRACK.grow(3), INK, 5)
	_box(TRACK, Color("#eab3ab"), 3)
	draw_rect(Rect2(39, 123, 406, 5), Color("#d79592"))
	_box(Rect2(left - 2, 114, width + 4, 46), GREEN, 3)
	draw_rect(Rect2(left, 117, width, 40), MINT)
	draw_rect(Rect2(left, 119, width, 5), Color("#dbfad3"))
	for i in range(1, 20):
		draw_rect(Rect2(roundi(36 + i * 20.6), 145, 2, 7), Color("#603f4e54"))
	draw_rect(Rect2(cursor - 4, 116, 9, 42), INK)
	draw_rect(Rect2(cursor - 2, 118, 5, 38), Color.WHITE)
	for y in PLIERS.size():
		for x in PLIERS[y].length():
			var pixel: String = PLIERS[y][x]
			if pixel != ".":
				draw_rect(Rect2(cursor - 13 + x * 2, 88 + y * 2, 2, 2), PALETTE[pixel])


func _draw_meters() -> void:
	var saved := floorf(_round.inside_seconds * 10.0) * 0.1
	var grace := SeedExtractionRound.GRACE - _round.outside_seconds
	var time_left := ceilf(grace * 10.0) * 0.1
	var warning := _round.outside_seconds > 0.0
	_text("En verde", 28, 187, 15, GREEN)
	_text(("%.1f / 10 s" % saved).replace(".", ","), 128, 187, 15, GREEN, 97)
	_meter(28, _round.inside_seconds / SeedExtractionRound.GOAL, MINT)
	_text("Margen", 260, 187, 15, ROSE if warning else INK)
	_text(("%.1f / 3 s" % time_left).replace(".", ","), 365, 187, 15, ROSE if warning else INK, 91)
	_meter(260, grace / SeedExtractionRound.GRACE, Color("#ed8485") if warning else Color("#ffcd7b"))


func _meter(x: int, ratio: float, color: Color) -> void:
	_box(Rect2(x, 196, 196, 15), INK, 3)
	draw_rect(Rect2(x + 3, 199, 190, 9), Color("#e4cfbc"))
	var width := roundi(190 * ratio)
	draw_rect(Rect2(x + 3, 199, width, 9), color)
	draw_rect(Rect2(x + 3, 199, width, 3), Color("#ffffff55"))


func _draw_controls() -> void:
	_text("Mantén", 26, 260, 15, INK)
	_key("Espacio", 90, 73)
	_text("o clic", 170, 260, 15, INK)
	_text("→", 215, 261, 19, ROSE)
	_text("Suelta", 256, 260, 15, INK)
	_text("←", 311, 261, 19, ROSE)
	_key("Esc", 361, 43)
	_text("Salir", 412, 260, 15, INK)


func _draw_result() -> void:
	var won := _round.state == State.SUCCESS
	var title := "¡Semillas extraídas!" if won else "Se perdió la fruta"
	var detail := "−1 fruta      +2 semillas" if won else "−1 fruta    ·    3 s seguidos fuera de la franja"
	if _round.state == State.CANCELLED:
		title = "Extracción cancelada"
		detail = "La mochila no ha cambiado."
	var ink := GREEN if won else ROSE
	_box(Rect2(26, 70, 432, 87), Color("#d6edcd") if won else Color("#ffdbd7"), 6)
	_text(title, 26, 107, 22, ink, 432)
	_text(detail, 26, 136, 16, ink, 432)
	_key("Enter", 128, 61)
	_text("Volver a la huerta", 201, 260, 16, INK)


func _key(label: String, x: int, width: int) -> void:
	_box(Rect2(x, 239, width, 30), INK, 4)
	_box(Rect2(x + 2, 241, width - 4, 24), Color("#ffe1bf"), 2)
	_text(label, x, 258, 14, INK, width)


func _box(rect: Rect2, color: Color, cut: int) -> void:
	draw_rect(Rect2(rect.position + Vector2(cut, 0), rect.size - Vector2(2 * cut, 0)), color)
	draw_rect(Rect2(rect.position + Vector2(0, cut), rect.size - Vector2(0, 2 * cut)), color)


func _text(value: String, x: int, y: int, px: int, color: Color, width: int = -1) -> void:
	var align := HORIZONTAL_ALIGNMENT_CENTER if width > 0 else HORIZONTAL_ALIGNMENT_LEFT
	draw_string(get_theme_default_font(), Vector2(x, y), value, align, width, px, color)
