extends SceneTree
func _initialize() -> void:
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory:=OS.get_environment("TOWER_REF_MODELS")
	for id: String in ["raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station"]:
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
		var moving_part:=model.find_child("work_pivot",true,false) as Node3D
		var selection:=model.find_child("selection_anchor",true,false) as Node3D
		var anchor:=model.find_child("work_anchor",true,false) as Node3D
		if selection==null or anchor==null or selection.global_position.length()>.002:
			_fail("sockets "+filename)
			return
		var meshes:=model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("render contents "+filename)
			return
		if id in ["raw-warehouse","crafted-warehouse","liquid-storage-tank"]:
			var slo:=Vector3(INF,INF,INF)
			var shi:=Vector3(-INF,-INF,-INF)
			for mesh:MeshInstance3D in meshes:
				var a:AABB=mesh.global_transform*mesh.get_aabb()
				slo=slo.min(a.position)
				shi=shi.max(a.end)
			if moving_part!=null or not model.find_children("*","AnimationPlayer",true,false).is_empty() or not slo.is_finite() or not shi.is_finite() or absf(slo.y)>.003 or shi.y>1.753 or maxf(absf(slo.x),absf(shi.x))>.493 or maxf(absf(slo.z),absf(shi.z))>.493:
				_fail("static storage envelope "+filename+" "+str(slo)+" "+str(shi))
				return
			print("P8_POWER_STATIC_OK ",filename)
			root.remove_child(model)
			model.free()
			continue
		if moving_part==null:
			_fail("missing work pivot "+filename)
			return
		var player:AnimationPlayer
		for p:AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation("Idle") and p.has_animation("Work") and p.has_animation("Blocked"):
				player=p
				break
		if player==null:
			_fail("state clips "+filename)
			return
		var fixed:={}
		for mesh:MeshInstance3D in meshes:
			if not moving_part.is_ancestor_of(mesh):fixed[mesh]=mesh.global_transform
		if fixed.is_empty():
			_fail("missing fixed structure "+filename)
			return
		for clip_name: String in ["Idle","Work","Blocked"]:
			player.play(clip_name)
			player.seek(0,true)
			var rest:=moving_part.transform
			var moving:=false
			var clip:=player.get_animation(clip_name)
			var lo:=Vector3(INF,INF,INF)
			var hi:=Vector3(-INF,-INF,-INF)
			for frame in range(61):
				player.seek(clip.length*float(frame)/60.0,true)
				moving=moving or not moving_part.transform.is_equal_approx(rest)
				for mesh:MeshInstance3D in meshes:
					if fixed.has(mesh) and not mesh.global_transform.is_equal_approx(fixed[mesh]):
						_fail("fixed mesh moved "+filename)
						return
					# Actual imported vertices avoid overly conservative rotating AABBs.
					for surface in range(mesh.mesh.get_surface_count()):
						var verts:PackedVector3Array=mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
						for v in verts:
							var point:Vector3=mesh.global_transform*v
							lo=lo.min(point)
							hi=hi.max(point)
			if not moving or not moving_part.transform.is_equal_approx(rest) or not lo.is_finite() or not hi.is_finite() or absf(lo.y)>.003 or hi.y>1.753 or maxf(absf(lo.x),absf(hi.x))>.493 or maxf(absf(lo.z),absf(hi.z))>.493:
				_fail("state envelope/seam "+filename+" "+clip_name+" "+str(lo)+" "+str(hi))
				return
			print("P8_POWER_STATE_OK ",filename," ",clip_name)
		print("P8_POWER_IMPORTED ",filename," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("P8_POWER_IMPORT_OK count=9")
	quit(0)
