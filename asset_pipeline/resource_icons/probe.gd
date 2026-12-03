extends SceneTree
func _initialize() -> void:
	call_deferred("_run")
func _run() -> void:
	var directory := OS.get_environment("TOWER_RESOURCE_ICON_DIR")
	var file := FileAccess.open(directory.path_join("manifest.json"),FileAccess.READ)
	if file==null:
		quit(1)
		return
	var parsed: Variant=JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema")!=1 or parsed["icons"].size()!=37:
		quit(1)
		return
	var seen: Dictionary={}
	for entry: Dictionary in parsed["icons"]:
		var path := directory.path_join(entry["file"])
		if FileAccess.get_sha256(path)!=entry["sha256"] or seen.has(entry["id"]):
			push_error("Icon identity mismatch")
			quit(1)
			return
		var svg := FileAccess.get_file_as_string(path)
		for scale: float in [0.5,1.0]:
			var image := Image.new()
			if image.load_svg_from_string(svg,scale)!=OK or image.get_width()!=int(64*scale) or image.get_height()!=int(64*scale) or image.get_used_rect().size.x<8 or image.get_used_rect().size.y<8:
				push_error("Invalid icon "+entry["id"])
				quit(1)
				return
		seen[entry["id"]]=true
	print("P5_RESOURCE_IMPORT_OK count=37 sizes=32,64")
	quit(0)
