extends SceneTree

func _initialize() -> void:
	create_timer(60.0).timeout.connect(func(): _fail("Handoff timeout"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var folder := OS.get_environment("TOWER_HANDOFF_ROOT")
	var pointer: Variant=JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("current.json")))
	if not pointer is Dictionary:
		_fail("Handoff pointer")
		return
	var gen := folder.path_join("generations").path_join(str(pointer.generation))
	var manifest: Variant=JSON.parse_string(FileAccess.get_file_as_string(gen.path_join("manifest.json")))
	if not manifest is Dictionary or manifest.models.size()!=33 or manifest.effects.size()!=8 or not manifest.prototype_only or manifest.release_art_approval:
		_fail("Handoff manifest")
		return
	var count := 0
	for entry: Dictionary in manifest.models:
		var path := gen.path_join(entry.model)
		if FileAccess.get_sha256(path)!=entry.sha256:
			_fail("Model hash "+entry.id)
			return
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(path,state)!=OK:
			_fail("Import "+entry.id)
			return
		var model := doc.generate_scene(state) as Node3D
		if model==null:
			_fail("Root "+entry.id)
			return
		root.add_child(model)
		if model.find_children("*","MeshInstance3D",true,false).is_empty():
			_fail("Empty geometry "+entry.id)
			return
		var found: Array[String]=[]
		for player: AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
			for name in player.get_animation_list():
				if name!="RESET" and not found.has(name):found.append(name)
		for name: String in entry.clips:
			if not found.has(name):
				_fail("Missing animation "+entry.id+" "+name)
				return
		root.remove_child(model)
		model.free()
		var icon := Image.new()
		if icon.load(gen.path_join(entry.icon))!=OK or icon.get_width()!=64 or icon.get_height()!=64 or FileAccess.get_sha256(gen.path_join(entry.icon))!=entry.icon_sha256:
			_fail("Icon "+entry.id)
			return
		count+=1
		print("HANDOFF_MODEL_OK ",entry.group,"/",entry.id)
	for effect: Dictionary in manifest.effects:
		var path := gen.path_join(effect.file)
		var image := Image.new()
		if FileAccess.get_sha256(path)!=effect.sha256 or image.load_svg_from_string(FileAccess.get_file_as_string(path))!=OK or image.get_width()!=64 or image.get_height()!=64:
			_fail("Effect "+effect.id)
			return
	print("P0_HANDOFF_IMPORT_OK count=",count," icons=",count," effects=8")
	quit(0)
