extends SceneTree
func _initialize() -> void:
	create_timer(120.0).timeout.connect(func(): _fail("Fit probe timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func xyz(v: Vector3) -> Array:
	return [v.x,v.y,v.z]
func _run() -> void:
	var input: Variant=JSON.parse_string(FileAccess.get_file_as_string(OS.get_environment("TOWER_FIT_INPUT")))
	if not input is Array or input.size()!=42:
		_fail("Fit input")
		return
	var output: Array=[]
	for entry: Dictionary in input:
		var path: String=entry["path"]
		if FileAccess.get_sha256(path)!=entry["sha256"]:
			_fail("Fit identity "+path)
			return
		var doc:=GLTFDocument.new()
		var state:=GLTFState.new()
		if doc.append_from_file(path,state)!=OK:
			_fail("Fit import "+path)
			return
		var model:=doc.generate_scene(state) as Node3D
		if model==null:
			_fail("Fit scene "+path)
			return
		root.add_child(model)
		var lo:=Vector3(INF,INF,INF)
		var hi:=Vector3(-INF,-INF,-INF)
		var fixed_points: Array[Vector3]=[]
		var moving_points: Array[Vector3]=[]
		var aim:=model.find_child("aim_pivot",true,false) as Node3D
		for mesh: MeshInstance3D in model.find_children("*","MeshInstance3D",true,false):
			var a:=mesh.get_aabb()
			for n in range(8):
				var point:=mesh.global_transform*(a.position+Vector3(a.size.x if n&1 else 0.0,a.size.y if n&2 else 0.0,a.size.z if n&4 else 0.0))
				lo=lo.min(point)
				hi=hi.max(point)
				if aim!=null and aim.is_ancestor_of(mesh):
					moving_points.append(point)
				else:
					fixed_points.append(point)
		var size:=hi-lo
		if not size.is_finite() or minf(size.x,minf(size.y,size.z))<=0.0001:
			_fail("Fit bounds "+path)
			return
		var center:=(lo+hi)*0.5
		var envelope:=Vector2(size.x,size.z)*0.5
		var base_extent:=Vector2.ZERO
		for point in fixed_points:
			base_extent=base_extent.max(Vector2(absf(point.x-center.x),absf(point.z-center.z)))
		var radius:=0.0
		if entry["group"]=="tower":
			if aim==null or moving_points.is_empty() or fixed_points.is_empty():
				_fail("Fit aim hierarchy "+path)
				return
			# Bound all possible rest-pose attachment yaw angles analytically.
			var pivot:=aim.global_position
			for point in moving_points:
				radius=maxf(radius,Vector2(point.x-pivot.x,point.z-pivot.z).length())
			envelope=base_extent.max(Vector2(absf(pivot.x-center.x)+radius,absf(pivot.z-center.z)+radius))
		output.append({"id":entry["id"],"sha256":entry["sha256"],"min":xyz(lo),"max":xyz(hi),"size":xyz(size),
			"fixed_half_extent":[base_extent.x,base_extent.y],"yaw_half_extent":[envelope.x,envelope.y],"attachment_radius":radius})
		root.remove_child(model)
		model.free()
	var f:=FileAccess.open(OS.get_environment("TOWER_FIT_OUTPUT"),FileAccess.WRITE)
	if f==null:
		_fail("Fit output")
		return
	f.store_string(JSON.stringify(output))
	f.close()
	print("FIT_NATIVE_OK count=",output.size())
	quit(0)
