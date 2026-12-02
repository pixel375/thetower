extends SceneTree

func _initialize() -> void:
	create_timer(25.0).timeout.connect(func(): _fail("REF04 probe watchdog: validation did not finish"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_ENVIRONMENT_MODELS")
	for kind: String in ["scout","grass","path","vegetation","rock","wood","stone","copper","iron"]:
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join("ref04_"+kind+".glb"),state) != OK:
			_fail("import "+kind)
			return
		var model := doc.generate_scene(state) as Node3D
		if model == null:
			_fail("root "+kind)
			return
		root.add_child(model)
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("invalid mesh scene "+kind)
			return
		var player: AnimationPlayer = null
		var wheels: Array[Node3D] = []
		var body: Node3D = null
		if kind=="scout":
			for p in model.find_children("*","AnimationPlayer",true,false):
				if p.has_animation("Idle") and p.has_animation("Move"):
					player=p
					break
			body=model.find_child("body_bob",true,false) as Node3D
			var selection := model.find_child("selection_anchor",true,false) as Node3D
			var hit := model.find_child("hit_anchor",true,false) as Node3D
			for n: String in ["wheel_L_rear","wheel_L_front","wheel_R_rear","wheel_R_front"]:
				var wheel := model.find_child(n,true,false) as Node3D
				if wheel==null:
					_fail("missing wheel "+n)
					return
				wheels.append(wheel)
			if player==null or body==null or selection==null or hit==null or selection.global_position.length()>.002:
				_fail("missing scout animation or anchors")
				return
		var states: Array[String] = []
		if kind=="scout":
			states.append("Idle")
			states.append("Move")
		else:
			states.append("Static")
		for mode: String in states:
			var frames := 1
			var rest_y := 0.0
			var motion := 0.0
			var wheel_rest: Array[Quaternion] = []
			var wheel_motion: Array[float] = [0.0,0.0,0.0,0.0]
			var duration: float = 0.0
			if player!=null:
				player.play(mode)
				player.seek(0,true)
				frames=31
				duration=player.get_animation(mode).length
				rest_y=body.position.y
				for wheel in wheels: wheel_rest.append(wheel.quaternion)
			for frame in range(frames):
				if player!=null:
					player.seek(duration*float(frame)/float(frames-1),true)
					motion=maxf(motion,absf(body.position.y-rest_y))
					for i in range(4): wheel_motion[i]=maxf(wheel_motion[i],wheel_rest[i].angle_to(wheels[i].quaternion))
				for mesh: MeshInstance3D in meshes:
					for surface in range(mesh.mesh.get_surface_count()):
						var vertices: PackedVector3Array = mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
						var transform: Transform3D = mesh.global_transform
						for v in vertices:
							var pos: Vector3 = transform*v
							if absf(pos.x)>.502 or absf(pos.z)>.502 or pos.y<-.036 or pos.y>1.001:
								_fail("bounds "+kind+" "+mode+" "+str(pos))
								return
			if player!=null:
				if motion<.005 or absf(body.position.y-rest_y)>.002:
					_fail("body motion/seam "+mode)
					return
				for i in range(4):
					if (mode=="Move" and wheel_motion[i]<2.0) or (mode=="Idle" and wheel_motion[i]>.002) or wheel_rest[i].angle_to(wheels[i].quaternion)>.015:
						_fail("wheel motion/seam "+mode)
						return
				print("REF04_SCOUT_STATE_OK ",mode," body_motion=",motion," wheels=",wheel_motion)
		print("REF04_IMPORTED ",kind," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("REF04_IMPORT_OK count=9")
	quit(0)
