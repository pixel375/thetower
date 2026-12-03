extends SceneTree

func _initialize() -> void:
	create_timer(55.0).timeout.connect(func(): _fail("Combat probe timeout"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _run() -> void:
	var directory := OS.get_environment("TOWER_EXPANSION_MODELS")
	var ids := ["cannon-tower","mortar-tower","battle-ship","gun-tower","flamethrower-tower","rocket-tower","machine-gun","poison-tower","sniper-tower","laser-tower","tesla-tower","railgun-tower","freezing-tower","booster-tower","road-defense-tower","coin-farm"]
	for id: String in ids:
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join("p2_"+id+".glb"),state)!=OK:
			_fail("Import "+id)
			return
		var model := doc.generate_scene(state) as Node3D
		if model==null:
			_fail("Root "+id)
			return
		root.add_child(model)
		var aim := model.find_child("aim_pivot",true,false) as Node3D
		var slide := model.find_child("recoil_slide",true,false) as Node3D
		var muzzle := model.find_child("muzzle_01",true,false) as Node3D
		var selection := model.find_child("selection_anchor",true,false) as Node3D
		if aim==null or slide==null or muzzle==null or selection==null or not aim.is_ancestor_of(slide) or not slide.is_ancestor_of(muzzle) or selection.global_position.length()>.002:
			_fail("Socket contract "+id)
			return
		var players := model.find_children("*","AnimationPlayer",true,false)
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if players.size()!=1 or meshes.is_empty():
			_fail("Model structure "+id)
			return
		var p: AnimationPlayer=players[0]
		if not p.has_animation("Idle") or not p.has_animation("Attack"):
			_fail("Clips "+id)
			return
		var vertices: Array=[]
		for mesh: MeshInstance3D in meshes:
			var points := PackedVector3Array()
			for i in range(mesh.mesh.get_surface_count()):
				points.append_array(mesh.mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX])
			vertices.append(points)
		for clip: String in ["Idle","Attack"]:
			p.play(clip)
			p.seek(0,true)
			var rest := slide.transform
			var motion := 0.0
			var length: float=p.get_animation(clip).length
			for frame in range(25):
				p.seek(length*frame/24.0,true)
				motion=maxf(motion,rest.origin.distance_to(slide.position)+rest.basis.get_rotation_quaternion().angle_to(slide.quaternion))
				for i in range(meshes.size()):
					var mesh: MeshInstance3D=meshes[i]
					var transform := mesh.global_transform
					for v: Vector3 in vertices[i]:
						var point: Vector3=transform*v
						if absf(point.x)>.551 or absf(point.z)>.551 or point.y<-.002 or point.y>1.451 or (aim.is_ancestor_of(mesh) and Vector2(point.x,point.z).length()>.551):
							_fail("Animated envelope "+id+" "+clip+" "+str(point))
							return
			if motion<.01 or rest.origin.distance_to(slide.position)>.015 or rest.basis.get_rotation_quaternion().angle_to(slide.quaternion)>.015:
				_fail("Motion or seam "+id+" "+clip)
				return
			print("P2_TOWER_CLIP_OK ",id," ",clip," motion=",motion)
		root.remove_child(model)
		model.free()
	print("P2_TOWER_IMPORT_OK count=16")
	quit(0)
