extends SceneTree

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	var directory := OS.get_environment("TOWER_REF_MODELS")
	for filename in ["p8_heavy-ballista.glb","p8_slowing-tower.glb","p8_anti-air-tower.glb"]:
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
		var aim := model.find_child("aim_pivot",true,false) as Node3D
		var muzzle := model.find_child("muzzle_01",true,false) as Node3D
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		if aim == null or muzzle == null or selection == null:
			_fail("missing sockets "+filename)
			return
		if not aim.is_ancestor_of(muzzle) or muzzle.global_position.z >= -0.2 or selection.global_position.length() > 0.002:
			_fail("axes/pivot "+filename)
			return
		var player: AnimationPlayer = null
		for p in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Attack") and p.has_animation("Idle"):
				player=p
				break
		if player == null:
			_fail("missing Idle/Attack "+filename)
			return
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("invalid render contents "+filename)
			return
		var stationary := {}
		for mesh: MeshInstance3D in meshes:
			if not aim.is_ancestor_of(mesh):
				stationary[mesh]=mesh.global_transform
		if stationary.is_empty():
			_fail("missing stationary structure "+filename)
			return
		var vertices:={}
		for mesh:MeshInstance3D in meshes:
			var points:=PackedVector3Array()
			for surface in range(mesh.mesh.get_surface_count()):
				var local_vertices:PackedVector3Array=mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
				points.append_array(local_vertices)
			if points.is_empty():
				_fail("empty mesh "+filename)
				return
			vertices[mesh]=points
		for clip_name:String in ["Idle","Attack"]:
			player.play(clip_name)
			player.seek(0,true)
			var rest:=muzzle.global_position
			var movement:=0.0
			var clip:=player.get_animation(clip_name)
			for frame in range(25):
				player.seek(clip.length*float(frame)/24.0,true)
				movement=maxf(movement,muzzle.global_position.distance_to(rest))
				for degrees in [0,45,90,135,180,225,270,315]:
					aim.rotation.y=deg_to_rad(float(degrees))
					for mesh:MeshInstance3D in meshes:
						if stationary.has(mesh) and not mesh.global_transform.is_equal_approx(stationary[mesh]):
							_fail("stationary base moved "+filename)
							return
						var bounds:AABB=mesh.global_transform*mesh.get_aabb()
						if not bounds.position.is_finite() or not bounds.end.is_finite() or bounds.position.x<-.551 or bounds.end.x>.551 or bounds.position.z<-.551 or bounds.end.z>.551 or bounds.position.y<-.002 or bounds.end.y>1.451:
							# Joined meshes can have a conservative AABB. Exact
							# imported vertices enforce the same geometry limits.
							var transform:Transform3D=mesh.global_transform
							var points:PackedVector3Array=vertices[mesh]
							for v in points:
								var point:Vector3=transform*v
								if not point.is_finite() or absf(point.x)>.551 or absf(point.z)>.551 or point.y<-.002 or point.y>1.451:
									_fail("imported animated envelope "+filename+" "+clip_name+" "+str(point))
									return
					aim.rotation.y=0.0
			if movement<(.025 if clip_name=="Attack" else .002) or muzzle.global_position.distance_to(rest)>.002:
				_fail("motion or seam "+filename+" "+clip_name+" "+str(movement))
				return
			print("P8_FAMILY_STATE_OK ",filename," ",clip_name," movement=",movement)
		print("P8_FAMILY_IMPORTED ",filename," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("P8_FAMILY_IMPORT_OK count=3")
	quit(0)

func _fail(message: String) -> void:
	push_error(message)
	quit(1)
