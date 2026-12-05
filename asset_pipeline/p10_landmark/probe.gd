extends SceneTree
func _initialize() -> void:
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory:=OS.get_environment("TOWER_REF_MODELS")
	for id: String in ["hq","hq-t2","hq-t3","hq-t4","tower-research","commanders"]:
		var filename: String="p8_"+id+".glb"
		var doc:=GLTFDocument.new()
		var state:=GLTFState.new()
		if doc.append_from_file(directory.path_join(filename),state)!=OK:
			_fail("import "+filename)
			return
		var model:=doc.generate_scene(state) as Node3D
		if model==null:
			_fail("root "+filename)
			return
		root.add_child(model)
		var idle:=model.find_child("idle_pivot",true,false) as Node3D
		var selection:=model.find_child("selection_anchor",true,false) as Node3D
		if idle==null or selection==null or selection.global_position.length()>.002:
			_fail("sockets "+filename)
			return
		var meshes:=model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("render contents "+filename)
			return
		var player:AnimationPlayer
		for p:AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Idle"):
				player=p
				break
		if player==null:
			_fail("Idle "+filename)
			return
		var fixed:={}
		for mesh:MeshInstance3D in meshes:
			if not idle.is_ancestor_of(mesh):fixed[mesh]=mesh.global_transform
		if fixed.is_empty():
			_fail("missing fixed building "+filename)
			return
		player.play("Idle")
		player.seek(0,true)
		var rest:=idle.transform
		var moving:=false
		var clip:=player.get_animation("Idle")
		var lo:=Vector3(INF,INF,INF)
		var hi:=Vector3(-INF,-INF,-INF)
		for frame in range(61):
			player.seek(clip.length*float(frame)/60.0,true)
			moving=moving or not idle.transform.is_equal_approx(rest)
			for mesh:MeshInstance3D in meshes:
				if fixed.has(mesh) and not mesh.global_transform.is_equal_approx(fixed[mesh]):
					_fail("fixed mesh moved "+filename)
					return
				var a:AABB=mesh.global_transform*mesh.get_aabb()
				lo=lo.min(a.position)
				hi=hi.max(a.end)
		if not moving or not idle.transform.is_equal_approx(rest) or not lo.is_finite() or not hi.is_finite() or absf(lo.y)>.003 or hi.y>2.803 or maxf(absf(lo.x),absf(hi.x))>.993 or maxf(absf(lo.z),absf(hi.z))>.993:
			_fail("animated envelope or seam "+filename+" "+str(lo)+" "+str(hi))
			return
		print("P8_LANDMARK_IMPORTED ",filename," min=",lo," max=",hi," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("P8_LANDMARK_IMPORT_OK count=6")
	quit(0)
