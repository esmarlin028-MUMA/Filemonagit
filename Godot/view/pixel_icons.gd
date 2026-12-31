class_name PixelIcons
extends RefCounted

const APPLE := preload("res://art/Manzana.png")
const SIZE := 16
const PALETTE := {
	"#": Color("603f4e"), "D": Color("874e47"), "W": Color("bf7653"),
	"T": Color("ecab71"), "P": Color("ffdb9d"), "C": Color("fff5d8"),
	"H": Color("fffff6"), "B": Color("7988aa"), "E": Color("b3c9df"),
	"I": Color("d7eef0"), "R": Color("aa4564"), "S": Color("eb687b"),
	"A": Color("ff9e9e"), "G": Color("dc893c"), "Y": Color("ffbf4b"),
	"L": Color("ffe887"), "V": Color("54805c"), "M": Color("a0cf75"),
	"U": Color("ad97d3"), "F": Color("d8ccfa"),
}

# Cada punto es transparente. El resto de los símbolos comparte la misma paleta.
const ICONS := {
	&"axe": [
		".........###....",
		"........#TW#....",
		"......##TPW##...",
		".....#IE#W#IH#..",
		".....#BE#DIIEH#.",
		"......##EBBIEH#.",
		".......#BBBEEH#.",
		"......#TW#BBEH#.",
		".....#TW#.#BE#..",
		"....#TW#..###...",
		"...#TW#.........",
		"..#TW#..........",
		".#TW#...........",
		"#AS#............",
		"#SR#............",
		".##.............",
	],
	&"shovel": [
		"...........##...",
		"..........#AS#..",
		".........#S.#S#.",
		".........#S..#S#",
		".........#SRRRS#",
		"........#TW####.",
		".......#TW#.....",
		"....###TW#......",
		"...#HI#W#.......",
		"..#IIEBBE#......",
		".#IIEHBEB#......",
		".#IEHBBB#.......",
		"#HEHEBB#........",
		"#IEEBB#.........",
		"#EBB##..........",
		"####............",
	],
	&"pliers": [
		"....##....##....",
		"...#IH#..#HI#...",
		"...#IE#..#EI#...",
		"...#EB#..#BE#...",
		"...#EB####BE#...",
		"....#BEEEEB#....",
		".....#BYGB#.....",
		".....#BGBB#.....",
		"....#SB##BS#....",
		"...#AS#..#SA#...",
		"...#SR#..#RS#...",
		"..#AS#....#SA#..",
		"..#SR#....#RS#..",
		"..#SR#....#RS#..",
		"...##......##...",
		"................",
	],
	&"wood": [
		"................",
		".........####...",
		".......##PTTW#..",
		"......#PTWDDTW#.",
		".....#TTDWWWTW#.",
		"....#TWDDTTWDWW#",
		"...#####TWDDWDW#",
		"..#PPPPPW#WWDWD#",
		".#PWTWWPT#WDWD#.",
		".#PWPPWPT#DWD#..",
		".#PTWPPWT#DD#...",
		".#TPWWWTW#D#....",
		".#WTPPPTW##.....",
		"..#WTTTW#.......",
		"...#####........",
		"................",
	],
	&"coins": [
		"................",
		".....######.....",
		"...##CLLLLY##...",
		"..#CLYYGGYYLY#..",
		"..#LYGGYYGGYY#..",
		".#CYGGYLLYGGYG#.",
		".#LYGGLCCLGGYG#.",
		".#LYGLCHHCLGYG#.",
		".#YYGGLLCLGGYG#.",
		".#YYGGGYLGGGYG#.",
		"..#YYGGYYGGYG#..",
		"..#GYYYYYYYGW#..",
		"...##GGGGGW##...",
		".....######.....",
		"................",
		"................",
	],
	&"seed": [
		"....##.##.##....",
		"...#CP#PC#PP#...",
		"....#PCPPTT#....",
		".....######.....",
		"....#RASSSR##...",
		"....##RRRR#RS#..",
		"...#CPPPPPP##...",
		"..#CVVVCCPPT#...",
		"..#CVMMVCVVT#...",
		".#CPCVVVVMMVT#..",
		".#CPCPCVVVPTT#..",
		".#PPCPCVCPPTT#..",
		".#TPCPCVPPPTW#..",
		"..#TPTPPPTTW#...",
		"...#########....",
		"................",
	],
	&"sun": [
		".......GG.......",
		"..G....YY....G..",
		".GYG...GG...GYG.",
		"..GY..####..YG..",
		"....##CLLY##....",
		"....#CLLLLY#....",
		"...#CLLLLLLY#...",
		"GYG#CLLLLLLY#GYG",
		"GYG#LLLLLLYY#GYG",
		"...#YLLLLYYG#...",
		"....#YYYYYG#....",
		"....##YYGG##....",
		"..GY..####..YG..",
		".GYG...GG...GYG.",
		"..G....YY....G..",
		".......GG.......",
	],
	&"moon": [
		"......####......",
		"....##CI#.......",
		"...#CII#....Y...",
		"..#CIIF#...YLY..",
		"..#IIIF#....Y...",
		".#HIIFU#........",
		".#IFFFU#........",
		".#IFFFFU#.....Y.",
		".#IFFFFFU##.....",
		".#IFFFFFUUU###..",
		"..#IFFFFFFFII##.",
		"..#FFFFUUFFFF#..",
		"...#UFFUUUUU#...",
		"....##UUUU##....",
		"......####......",
		"................",
	],
	&"heart": [
		"................",
		"................",
		"..####....####..",
		".#AAAS#..#AAAS#.",
		"#ACHHAS##ASSSSS#",
		"#AHASSSSSSSSSSR#",
		"#ASSSSSSSSSSSSR#",
		"#SSSSSSSSSSSSRR#",
		".#SSSSSSSSSSRR#.",
		"..#SSSSSSSSRR#..",
		"...#SSSSSSRR#...",
		"....#SSSSRR#....",
		".....#SSRR#.....",
		"......#RR#......",
		".......##.......",
		"................",
	],
}


static func paint(canvas: CanvasItem, id: StringName, center: Vector2, scale: int = 2) -> void:
	if scale < 1:
		return
	var size := Vector2.ONE * SIZE * scale
	var origin := center.round() - size * 0.5
	if id == &"fruit":
		canvas.draw_texture_rect(APPLE, Rect2(origin, size), false)
		return

	# Un rectángulo por tramo del mismo color, siempre en píxeles enteros.
	var rows: Array = ICONS.get(id, [])
	for y in rows.size():
		var row: String = rows[y]
		var x := 0
		while x < SIZE:
			var start := x
			var symbol: String = row[x]
			x += 1
			while x < SIZE and row[x] == symbol:
				x += 1
			if symbol != ".":
				var position := origin + Vector2(start, y) * scale
				var span := Vector2(x - start, 1) * scale
				canvas.draw_rect(Rect2(position, span), PALETTE[symbol])
