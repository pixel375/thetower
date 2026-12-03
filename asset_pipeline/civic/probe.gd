extends SceneTree

func _initialize() -> void:
	create_timer(35.0).timeout.connect(func(): _fail("Civic probe watchdog"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_CIVIC_MODELS")
	for filename: String in ["a04_tower-research.glb","a04_commanders.glb"]:
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join(filename),state) != OK:
			_fail("import "+filename)
			return
		var model := doc.generate_scene(state) as Node3D
		if model == null:
			_fail("root "+filename)
			return
		root.add_child(model)
		var research: bool = filename.contains("tower-research")
		var half_width: float = 1.0
		var height: float = 2.901
		var names := ["test_wheel","indicator_sway"] if research else ["left_standard","right_standard"]
		var controls: Array[Node3D] = []
		for control_name in names:
			var control := model.find_child(control_name,true,false) as Node3D
			if control == null:
				_fail("missing control "+control_name)
				return
			controls.append(control)
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		var entry := model.find_child("entry_anchor",true,false) as Node3D
		if selection == null or entry == null or selection.global_position.length()>0.002:
			_fail("missing anchor "+filename)
			return
		var player: AnimationPlayer = null
		for p in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Idle"):
				player=p
				break
		if player == null:
			_fail("missing Idle "+filename)
			return
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or meshes.size()>24:
			_fail("invalid mesh count "+filename)
			return
		player.play("Idle")
		var clip := player.get_animation("Idle")
		player.seek(0,true)
		var rest: Array[Quaternion] = [controls[0].quaternion,controls[1].quaternion]
		var motion: Array[float] = [0.0,0.0]
		for frame in range(31):
			player.seek(clip.length*float(frame)/30.0,true)
			for i in range(2):
				motion[i]=maxf(motion[i],rest[i].angle_to(controls[i].quaternion))
			for mesh: MeshInstance3D in meshes:
				for surface in range(mesh.mesh.get_surface_count()):
					var vertices: PackedVector3Array = mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
					for v in vertices:
						var pos: Vector3 = mesh.global_transform * v
						if absf(pos.x)>half_width+0.001 or absf(pos.z)>half_width+0.001 or pos.y < -0.002 or pos.y>height:
							_fail("animated envelope "+filename+" "+str(pos))
							return
		for i in range(2):
			if motion[i]<0.02 or rest[i].angle_to(controls[i].quaternion)>0.015:
				_fail("missing idle movement or seam "+filename)
				return
		print("A04_CIVIC_IDLE_OK ",filename," motion=",motion," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("A04_CIVIC_IMPORT_OK count=2")
	quit(0)
