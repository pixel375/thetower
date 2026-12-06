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

func _bone(s: Skeleton3D, name: String) -> int:
	# Godot may normalize punctuation in imported bone names. Match unique names only.
	var target := name.to_lower().replace(".", "_")
	var found := -1
	for i in range(s.get_bone_count()):
		if String(s.get_bone_name(i)).to_lower().replace(".", "_") == target:
			if found != -1:
				return -1
			found = i
	return found

func _world(s: Skeleton3D, i: int) -> Vector3:
	return s.global_transform * s.get_bone_global_pose(i).origin

func _travel(model: Node3D, player: AnimationPlayer) -> bool:
	var skeletons := model.find_children("*","Skeleton3D",true,false)
	if skeletons.size()!=1:
		_fail("RS native expected exactly one skeleton")
		return false
	var sk := skeletons[0] as Skeleton3D
	if sk.get_bone_count()!=13:
		_fail("RS native expected 13 bones")
		return false
	var body := _bone(sk,"chassis")
	if body<0:
		_fail("RS native chassis missing")
		return false
	var leg_names := {"FL":"front.L","FR":"front.R","RL":"rear.L","RR":"rear.R"}
	var legs := {}
	for id in leg_names:
		var prefix: String = leg_names[id]
		var h := _bone(sk,prefix+".hip")
		var k := _bone(sk,prefix+".knee")
		var f := _bone(sk,prefix+".ankle")
		if h<0 or k<0 or f<0 or sk.get_bone_parent(h)!=body or sk.get_bone_parent(k)!=h or sk.get_bone_parent(f)!=k:
			_fail("RS native leg topology mismatch "+id)
			return false
		legs[id]=[h,k,f]
	var clip := player.get_animation("Move")
	clip.loop_mode=Animation.LOOP_NONE
	player.play("Move")
	var mins := {}
	var maxs := {}
	var start := {}
	var min_bend := 180.0
	var seam := 0.0
	var direction := (-model.global_transform.basis.z).normalized()
	for frame in range(129):
		player.seek(clip.length*float(frame)/128.0,true)
		sk.force_update_all_bone_transforms()
		for id in legs:
			var ids: Array = legs[id]
			var h := _world(sk,ids[0])
			var k := _world(sk,ids[1])
			var f := _world(sk,ids[2])
			var along := (f-_world(sk,body)).dot(direction)
			var bend := 180.0-rad_to_deg((h-k).angle_to(f-k))
			if not h.is_finite() or not k.is_finite() or not f.is_finite() or not is_finite(bend):
				_fail("RS native invalid pose")
				return false
			min_bend=minf(min_bend,bend)
			if frame==0:
				mins[id]=along
				maxs[id]=along
				start[id]=f
			else:
				mins[id]=minf(mins[id],along)
				maxs[id]=maxf(maxs[id],along)
			if frame==128:
				seam=maxf(seam,f.distance_to(start[id])*1000.0)
	var travel := {}
	for id in legs:
		travel[id]=(float(maxs[id])-float(mins[id]))*1000.0
	print("RS_NATIVE_TRAVEL ",JSON.stringify({"samples":129,"travel_mm":travel,"min_bend_deg":min_bend,"ankle_seam_mm":seam}))
	player.stop()
	return true

# Optional local pose witness for precise cross-import comparisons. No user asset upload.
func _sample_local(model: Node3D, player: AnimationPlayer, output: String) -> bool:
	var skeletons := model.find_children("*","Skeleton3D",true,false)
	if skeletons.size()!=1:
		_fail("RS pose witness skeleton")
		return false
	var sk := skeletons[0] as Skeleton3D
	var report := {}
	for clip_name in ["Idle","Move"]:
		var anim := player.get_animation(clip_name)
		anim.loop_mode=Animation.LOOP_NONE
		player.stop()
		sk.reset_bone_poses()
		player.play(clip_name)
		var samples := []
		var sample_count := 61 if clip_name=="Idle" else 33
		for frame in range(sample_count):
			player.seek(anim.length*float(frame)/float(sample_count-1),true)
			sk.force_update_all_bone_transforms()
			var poses := {}
			for i in range(sk.get_bone_count()):
				var n := String(sk.get_bone_name(i)).to_lower().replace(".","_")
				var p := sk.get_bone_pose_position(i)
				var q := sk.get_bone_pose_rotation(i)
				var s := sk.get_bone_pose_scale(i)
				if poses.has(n) or not p.is_finite() or not q.is_finite() or not s.is_finite():
					_fail("RS pose witness invalid transform")
					return false
				poses[n]=[p.x,p.y,p.z,q.x,q.y,q.z,q.w,s.x,s.y,s.z]
			samples.append(poses)
		report[clip_name]={"duration":anim.length,"samples":samples}
		player.stop()
	var file := FileAccess.open(output,FileAccess.WRITE)
	if file==null:
		_fail("RS pose witness write")
		return false
	file.store_string(JSON.stringify(report))
	file.close()
	return true

func _run() -> void:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(OS.get_environment("P11_SCOUT_GLB"),state)!=OK:
		_fail("P11 GLB import failed")
		return
	var bake_fps := 60.0 if OS.get_environment("RS_TIMING_MATCHED_BAKE")=="1" else 30.0
	var model := doc.generate_scene(state,bake_fps) as Node3D
	print("RS_NATIVE_BAKE_FPS ",bake_fps)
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
		var expected := 2.0 if clip_name=="Idle" else 16.0/30.0 if OS.get_environment("RS_TIMING_CANDIDATE")=="1" else 32.0/30.0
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
	if not _travel(model,player):
		return
	var witness := OS.get_environment("RS_POSE_WITNESS")
	if not witness.is_empty() and not _sample_local(model,player,witness):
		return
	model.free()
	print("P11_ANIMATED_IMPORT_OK clips=2")
	quit(0)
