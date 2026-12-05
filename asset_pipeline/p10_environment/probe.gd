extends SceneTree
func _initialize() -> void:
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory := OS.get_environment("TOWER_REF_MODELS")
	var caps := {"entrance":Vector3(2.30,2.50,1.10),"rock":Vector3(1.80,2.20,1.80),"border":Vector3(3.00,.55,1.10)}
	for id: String in caps:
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
		var meshes:=model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("render contents "+filename)
			return
		var lo:=Vector3(INF,INF,INF)
		var hi:=Vector3(-INF,-INF,-INF)
		for mesh: MeshInstance3D in meshes:
			var a:AABB=mesh.global_transform*mesh.get_aabb()
			lo=lo.min(a.position)
			hi=hi.max(a.end)
			if id=="entrance" and a.position.x<.749 and a.end.x>-.749 and a.position.y<1.749:
				_fail("portal clearance "+str(a))
				return
		var cap:Vector3=caps[id]
		if not lo.is_finite() or not hi.is_finite() or absf(lo.y)>.003 or hi.y>cap.y+.003 or maxf(absf(lo.x),absf(hi.x))>cap.x*.5+.003 or maxf(absf(lo.z),absf(hi.z))>cap.z*.5+.003:
			_fail("bounds "+filename+" "+str(lo)+" "+str(hi))
			return
		if id=="entrance":
			var anchor:=model.find_child("route_anchor",true,false) as Node3D
			if anchor==null or anchor.global_position.length()>.002:
				_fail("route anchor")
				return
		print("P8_ENV_IMPORTED ",filename," min=",lo," max=",hi," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("P8_ENV_IMPORT_OK count=3")
	quit(0)
