extends SceneTree
func _initialize() -> void:
	var directory := OS.get_environment("TOWER_PROBE_MODELS")
	var files := DirAccess.get_files_at(directory)
	var count := 0
	for filename in files:
		if filename.get_extension() != "glb":
			continue
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join(filename), state) != OK:
			push_error("Failed import: " + filename)
			quit(1)
			return
		var scene := doc.generate_scene(state)
		if scene == null:
			quit(1)
			return
		var meshes := scene.find_children("*", "MeshInstance3D", true, false)
		var clips := 0
		for player in scene.find_children("*", "AnimationPlayer", true, false):
			clips += player.get_animation_list().size()
		scene.free()
		if meshes.is_empty() or clips == 0:
			push_error("Missing mesh or animation: " + filename)
			quit(1)
			return
		count += 1
	if count != 16:
		push_error("Expected 16 candidates, found %d" % count)
		quit(1)
		return
	print("CATALOG_IMPORT_OK count=16")
	quit(0)
