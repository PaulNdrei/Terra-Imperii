# Writes what Godot says about its licenses to a JSON file. `licenses.ts` starts it.
extends SceneTree

func _init() -> void:
	var file := FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE)
	if file == null:
		quit(1)
		return
	file.store_string(JSON.stringify({
		"license": Engine.get_license_text(),
		"copyright": Engine.get_copyright_info(),
		"licenses": Engine.get_license_info(),
	}))
	file.close()
	quit()
