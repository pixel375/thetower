extends SceneTree

func _initialize() -> void:
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_EXTRACTION_MODELS")
	for filename: String in ["ref02_lumber.glb","ref02_quarry.glb"]:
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
		var lumber: bool = filename.contains("lumber")
		var controls: Array[Node3D] = []
		var names := ["work_pivot","hook_sway","log_sled"] if lumber else ["work_pivot","pulley_drive","counterweight"]
		for control_name in names:
			var control := model.find_child(control_name,true,false) as Node3D
			if control == null:
				_fail("missing control "+control_name)
				return
			controls.append(control)
		var anchor := model.find_child("work_anchor",true,false) as Node3D
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		if anchor == null or selection == null or selection.global_position.length() > 0.002:
			_fail("missing sockets or root alignment "+filename)
			return
		var player: AnimationPlayer = null
		for p in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Work") and p.has_animation("Idle") and p.has_animation("Blocked"):
				player=p
				break
		if player == null:
			_fail("missing authored state clips "+filename)
			return
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or meshes.size()>24:
			_fail("missing or unconsolidated meshes "+filename)
			return
		if not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("unexpected scene lighting "+filename)
			return
		for clip_name: String in ["Idle","Work","Blocked"]:
			player.play(clip_name)
			var clip := player.get_animation(clip_name)
			player.seek(0,true)
			if clip.length < 2.8 or clip.length > 3.2:
				_fail("incorrect duration "+filename+" "+clip_name)
				return
			var rest_positions: Array[Vector3] = []
			var rest_rotations: Array[Quaternion] = []
			var movements: Array[float] = []
			var stroke_min: float = controls[0].position.y
			var stroke_max: float = stroke_min
			for control in controls:
				rest_positions.append(control.position)
				rest_rotations.append(control.quaternion)
				movements.append(0.0)
			for frame in range(91):
				player.seek(clip.length*float(frame)/90.0,true)
				stroke_min = minf(stroke_min,controls[0].position.y)
				stroke_max = maxf(stroke_max,controls[0].position.y)
				for i in range(controls.size()):
					var motion := rest_positions[i].distance_to(controls[i].position)+rest_rotations[i].angle_to(controls[i].quaternion)
					movements[i] = maxf(movements[i],motion)
				for mesh: MeshInstance3D in meshes:
					for surface in range(mesh.mesh.get_surface_count()):
						var vertices: PackedVector3Array = mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
						for v in vertices:
							var pos: Vector3 = mesh.global_transform * v
							if absf(pos.x)>0.501 or absf(pos.z)>0.501 or pos.y< -0.002 or pos.y>1.151:
								_fail("imported animated footprint "+filename+" "+clip_name+" "+str(pos))
								return
			for i in range(controls.size()):
				var seam := rest_positions[i].distance_to(controls[i].position)+rest_rotations[i].angle_to(controls[i].quaternion)
				if seam > 0.02 or movements[i] < 0.002:
					_fail("motion or loop seam "+filename+" "+clip_name+" "+str(movements))
					return
			if clip_name=="Work" and ((lumber and movements[0] < 0.5) or (not lumber and stroke_max-stroke_min < 0.145)):
				_fail("insufficient active stroke "+filename)
				return
			print("REF02_STATE_OK ",filename," ",clip_name," motion=",movements)
		root.remove_child(model)
		model.free()
	print("REF02_IMPORT_OK count=2")
	quit(0)
