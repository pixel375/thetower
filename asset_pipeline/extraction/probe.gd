extends SceneTree

func _initialize() -> void:
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_EXTRACTION_MODELS")
	for filename in ["ref02_lumber.glb","ref02_quarry.glb"]:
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
		var pivot := model.find_child("work_pivot",true,false) as Node3D
		var anchor := model.find_child("work_anchor",true,false) as Node3D
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		if pivot == null or anchor == null or selection == null or selection.global_position.length() > 0.002:
			_fail("missing sockets or root alignment "+filename)
			return
		var player: AnimationPlayer = null
		for p in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Work"):
				player=p
				break
		if player == null:
			_fail("missing Work "+filename)
			return
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or meshes.size()>16:
			_fail("missing or unconsolidated meshes "+filename)
			return
		if not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("unexpected scene lighting "+filename)
			return
		player.play("Work")
		var clip := player.get_animation("Work")
		player.seek(0,true)
		var rest := pivot.quaternion
		var movement := 0.0
		for frame in range(61):
			player.seek(clip.length*float(frame)/60.0,true)
			movement=maxf(movement,rest.angle_to(pivot.quaternion))
			for mesh: MeshInstance3D in meshes:
				# Transform each imported vertex, not loose rotated AABB corners.
				for surface in range(mesh.mesh.get_surface_count()):
					var vertices: PackedVector3Array = mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
					for v in vertices:
						var pos: Vector3 = mesh.global_transform * v
						if absf(pos.x)>0.501 or absf(pos.z)>0.501 or pos.y< -0.002 or pos.y>1.151:
							_fail("imported animated footprint "+filename+" "+str(pos))
							return
		if movement<0.3 or rest.angle_to(pivot.quaternion)>0.015:
			_fail("motion or loop seam "+filename)
			return
		print("REF02_IMPORTED ",filename," work_motion_rad=",movement," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("REF02_IMPORT_OK count=2")
	quit(0)
