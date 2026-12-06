extends SceneTree

func _initialize() -> void:
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _pose(model: Node3D) -> Array[Transform3D]:
	var result: Array[Transform3D] = []
	for node: Node in model.find_children("*","Node3D",true,false):
		if node is Node3D:
			result.append(node.transform)
		if node is Skeleton3D:
			for i in range(node.get_bone_count()):
				result.append(node.get_bone_pose(i))
	return result

func _different(a: Array[Transform3D], b: Array[Transform3D], tolerance: float) -> bool:
	if a.size()!=b.size():
		return true
	for i in range(a.size()):
		if not a[i].is_finite() or not b[i].is_finite() or a[i].origin.distance_to(b[i].origin)>tolerance:
			return true
		for axis in range(3):
			if a[i].basis[axis].distance_to(b[i].basis[axis])>tolerance:
				return true
	return false

func _run() -> void:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(OS.get_environment("P11_SCOUT_GLB"),state)!=OK:
		_fail("P11 GLB import failed")
		return
	var model := doc.generate_scene(state) as Node3D
	if model==null:
		_fail("P11 scene root missing")
		return
	root.add_child(model)
	if not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
		_fail("P11 unexpected camera/light")
		return
	var meshes := model.find_children("*","MeshInstance3D",true,false)
	if model is MeshInstance3D:
		meshes.push_front(model)
	var tris := 0
	var textured := false
	for mesh: MeshInstance3D in meshes:
		for i in range(mesh.mesh.get_surface_count()):
			var arr := mesh.mesh.surface_get_arrays(i)
			var indices: PackedInt32Array = arr[Mesh.ARRAY_INDEX]
			var vertices: PackedVector3Array = arr[Mesh.ARRAY_VERTEX]
			tris += int((indices.size() if not indices.is_empty() else vertices.size())/3.0)
			var mat := mesh.mesh.surface_get_material(i) as StandardMaterial3D
			if mat!=null and mat.albedo_texture!=null and mat.normal_enabled and mat.normal_texture!=null:
				textured=true
	if tris!=6000 or not textured:
		_fail("P11 native triangle/material mismatch")
		return
	var player: AnimationPlayer
	for p: AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
		if p.has_animation("Idle") and p.has_animation("Move"):
			player=p
			break
	if player==null:
		_fail("P11 native clips missing")
		return
	for clip_name in ["Idle","Move"]:
		var anim := player.get_animation(clip_name)
		var expected := 2.0 if clip_name=="Idle" else 32.0/30.0
		if absf(anim.length-expected)>0.07:
			_fail("P11 clip duration mismatch "+clip_name)
			return
		anim.loop_mode=Animation.LOOP_NONE
		player.play(clip_name)
		player.seek(0,true)
		var start := _pose(model)
		var changed := false
		for frame in range(1,17):
			player.seek(anim.length*float(frame)/16.0,true)
			var pose := _pose(model)
			if pose.is_empty():
				_fail("P11 pose missing")
				return
			for t in pose:
				if not t.is_finite():
					_fail("P11 nonfinite animated transform")
					return
			changed = changed or _different(start,pose,0.0001)
		var seam := _pose(model)
		if not changed or _different(start,seam,0.02):
			_fail("P11 missing motion or loop seam "+clip_name)
			return
		anim.loop_mode=Animation.LOOP_LINEAR
		player.stop()
		print("P11_ANIMATED_CLIP_OK ",clip_name," duration=",anim.length)
	# This intake is preview-only. CPU/GPU skinned vertex deformation,
	# runtime sockets, forward and foot contact are separate acceptance gates.
	model.free()
	print("P11_ANIMATED_IMPORT_OK clips=2")
	quit(0)
