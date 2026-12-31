extends SceneTree

# Ejecutar con el binario de depuración del editor, tras importar el proyecto.
# El registro no debe contener ERROR ni fallos de aserciones.
func _initialize() -> void:
	if not OS.is_debug_build():
		push_error("Las pruebas necesitan un ejecutable con aserciones habilitadas.")
		quit(1)
		return
	for suite in ["core_tests", "world_tests", "extraction_tests"]:
		print("Pruebas de ", suite)
		var tests := load("res://tests/%s.gd" % suite) as GDScript
		if not tests or not tests.can_instantiate():
			quit(1)
			return
		if not tests.run():
			quit(1)
			return
	print("Pruebas de lógica completadas")
	quit()
