extends SceneTree

func _initialize() -> void:
	create_timer(30.0).timeout.connect(func(): _fail("REF05 watchdog"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_EVOLUTION_MODELS")
	for kind: String in ["tower-mechanical","tower-industrial","lumber-mechanical","lumber-industrial"]:
		var tower: bool = kind.begins_with("tower")
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join("ref05_"+kind+".glb"),state)!=OK:
			_fail("import "+kind)
			return
		var model := doc.generate_scene(state) as Node3D
		if model==null:
			_fail("root "+kind)
			return
		root.add_child(model)
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		var control := model.find_child("recoil_slide" if tower else "work_pivot",true,false) as Node3D
		var anchor := model.find_child("muzzle_01" if tower else "work_anchor",true,false) as Node3D
		if selection==null or control==null or anchor==null or selection.global_position.length()>.002:
			_fail("anchors "+kind)
			return
		var modes: Array[String] = ["Idle"]
		if tower:
			modes.append("Attack")
		else:
			modes.append("Work")
			modes.append("Blocked")
		var player: AnimationPlayer = null
		for p in model.find_children("*","AnimationPlayer",true,false):
			var valid := true
			for mode in modes:
				if not p.has_animation(mode):valid=false
			if valid:
				player=p
				break
		if player==null:
			_fail("clips "+kind)
			return
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Light3D",true,false).is_empty() or not model.find_children("*","Camera3D",true,false).is_empty():
			_fail("scene "+kind)
			return
		var aim := model.find_child("aim_pivot",true,false) as Node3D
		var half: float = .55 if tower else .5
		var height: float = 1.45 if tower else 1.15
		for mode in modes:
			player.play(mode)
			player.seek(0,true)
			var rest := control.position
			var rotation := control.quaternion
			var movement := 0.0
			var length := player.get_animation(mode).length
			for i in range(31):
				player.seek(length*float(i)/30.0,true)
				movement=maxf(movement,rest.distance_to(control.position)+rotation.angle_to(control.quaternion))
				for mesh: MeshInstance3D in meshes:
					var rotating: bool = aim!=null and aim.is_ancestor_of(mesh)
					var transform := mesh.global_transform
					for surface in range(mesh.mesh.get_surface_count()):
						var vertices: PackedVector3Array = mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
						for vertex in vertices:
							var pos: Vector3 = transform*vertex
							if absf(pos.x)>half+.001 or absf(pos.z)>half+.001 or pos.y<-.002 or pos.y>height+.001 or (rotating and Vector2(pos.x,pos.z).length()>half+.001):
								_fail("bounds "+kind+" "+mode+" "+str(pos))
								return
			if movement<.008 or rest.distance_to(control.position)+rotation.angle_to(control.quaternion)>.02:
				_fail("motion/seam "+kind+" "+mode+" "+str(movement))
				return
			print("REF05_STATE_OK ",kind," ",mode," motion=",movement)
		root.remove_child(model)
		model.free()
	print("REF05_IMPORT_OK count=4")
	quit(0)
