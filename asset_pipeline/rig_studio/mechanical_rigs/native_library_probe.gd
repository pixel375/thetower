extends SceneTree
# Independent Godot import + CPU rigid-skin sampling. No rendering claim.
const SAMPLES := 33
const EPS := 0.0005

func _initialize() -> void:
	call_deferred("_run")

func fail(message: String) -> void:
	push_error("RS_LIBRARY_NATIVE_FAIL " + message)
	quit(1)

func normalized_name(value: String) -> String:
	return value.to_lower().replace(".", "_").replace("-", "_")

func bone_index(sk: Skeleton3D, value: String) -> int:
	var found := -1
	for i in range(sk.get_bone_count()):
		if normalized_name(String(sk.get_bone_name(i))) == normalized_name(value):
			if found != -1:
				return -1
			found = i
	return found

func transform_delta(a: Transform3D, b: Transform3D) -> float:
	var result := a.origin.distance_to(b.origin)
	for axis in range(3):
		result = maxf(result, a.basis[axis].distance_to(b.basis[axis]))
	return result

func _run() -> void:
	var family = JSON.parse_string(OS.get_environment("RS_LIBRARY_FAMILY"))
	if not family is Dictionary:
		fail("Missing family contract")
		return
	var id: String = family["id"]
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(OS.get_environment("RS_LIBRARY_GLB"),state) != OK:
		fail(id + " import")
		return
	var model := doc.generate_scene(state) as Node3D
	if model == null:
		fail(id + " no scene")
		return
	root.add_child(model)
	var skeletons := model.find_children("*","Skeleton3D",true,false)
	var meshes := model.find_children("*","MeshInstance3D",true,false)
	var players := model.find_children("*","AnimationPlayer",true,false)
	if skeletons.size()!=1 or meshes.size()!=1 or players.size()!=1:
		fail(id + " scene structure")
		return
	var sk := skeletons[0] as Skeleton3D
	var mesh := meshes[0] as MeshInstance3D
	var player := players[0] as AnimationPlayer
	var skin := mesh.skin
	if sk.get_bone_count()!=family["joints"].size() or skin==null or mesh.get_node_or_null(mesh.skeleton)!=sk:
		fail(id + " missing bones or mesh skin")
		return
	var root_bone := -1
	for joint: Dictionary in family["joints"]:
		var index := bone_index(sk,joint["name"])
		var parent := -1 if joint["parent"]==null else bone_index(sk,joint["parent"])
		if index<0 or (joint["parent"]!=null and parent<0) or sk.get_bone_parent(index)!=parent:
			fail(id + " hierarchy " + joint["name"])
			return
		if joint["parent"]==null:
			root_bone=index
	if root_bone<0 or skin.get_bind_count()!=sk.get_bone_count():
		fail(id + " root or bind count")
		return
	var fixed_root: bool = id in ["turret","industrial","rotary","piston"]
	var aim := bone_index(sk,"aim_pivot") if id=="turret" else -1
	var bind_bones: Array[int] = []
	var binds: Array[Transform3D] = []
	for i in range(skin.get_bind_count()):
		var bind_name := skin.get_bind_name(i)
		var bone := sk.find_bone(bind_name) if not String(bind_name).is_empty() else skin.get_bind_bone(i)
		var bind := skin.get_bind_pose(i)
		if bone<0 or bone>=sk.get_bone_count() or bone in bind_bones or not bind.is_finite():
			fail(id + " invalid skin bind")
			return
		bind_bones.append(bone)
		binds.append(bind)
	# Map exported rigid vertices to bind slots, and retain same-bone edge lengths.
	var vertices := PackedVector3Array()
	var slots := PackedInt32Array()
	var anchors := {}
	var lengths := PackedFloat32Array()
	for surface in range(mesh.mesh.get_surface_count()):
		var arrays := mesh.mesh.surface_get_arrays(surface)
		var vs: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var js: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
		var ws: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
		if vs.is_empty() or js.size()!=ws.size() or js.size()%vs.size()!=0:
			fail(id + " malformed native vertex arrays")
			return
		var stride := int(js.size()/float(vs.size()))
		if stride!=4 and stride!=8:
			fail(id + " unsupported native influences")
			return
		for v in range(vs.size()):
			var slot := -1
			var sum := 0.0
			for k in range(stride):
				var w := ws[v*stride+k]
				if not is_finite(w) or w<0 or w>1.00001:
					fail(id + " invalid native weight")
					return
				sum+=w
				if w>0.00001:
					if slot!=-1 or absf(w-1)>0.0001:
						fail(id + " nonrigid proxy influence")
						return
					slot=js[v*stride+k]
			if slot<0 or slot>=binds.size() or absf(sum-1)>0.0001 or not vs[v].is_finite():
				fail(id + " invalid native vertex")
				return
			if not anchors.has(slot):
				anchors[slot]=vertices.size()
			vertices.append(vs[v])
			slots.append(slot)
			lengths.append(vs[v].distance_to(vertices[anchors[slot]]))
	if anchors.size()!=binds.size() or vertices.size()>10000:
		fail(id + " vertex coverage")
		return
	var reports := {}
	for clip_name: String in family["required_clips"]:
		if not player.has_animation(clip_name):
			fail(id + " missing " + clip_name)
			return
		var anim := player.get_animation(clip_name)
		var expected := 2.0 if clip_name=="Idle" else 0.4 if clip_name=="Attack" else 32.0/30.0 if id=="quadruped" and clip_name=="Move" else 1.0
		if absf(anim.length-expected)>0.07:
			fail(id + " duration " + clip_name)
			return
		anim.loop_mode=Animation.LOOP_NONE
		player.stop()
		sk.reset_bone_poses()
		player.play(clip_name)
		var initial := PackedVector3Array()
		var initial_bones: Array[Transform3D] = []
		var max_motion := 0.0
		var max_seam := 0.0
		var max_rigid_error := 0.0
		var max_root_drift := 0.0
		var max_fixed_delta := 0.0
		for frame in range(SAMPLES):
			player.seek(anim.length*float(frame)/float(SAMPLES-1),true)
			sk.force_update_all_bone_transforms()
			var bone_poses: Array[Transform3D] = []
			for bone in range(sk.get_bone_count()):
				var t := sk.global_transform*sk.get_bone_global_pose(bone)
				if not t.is_finite():
					fail(id + " nonfinite pose")
					return
				bone_poses.append(t)
			if frame==0:
				initial_bones=bone_poses.duplicate()
			var delta := bone_poses[root_bone].origin-initial_bones[root_bone].origin
			max_root_drift=maxf(max_root_drift,Vector2(delta.x,delta.z).length())
			if fixed_root:
				max_fixed_delta=maxf(max_fixed_delta,transform_delta(bone_poses[root_bone],initial_bones[root_bone]))
			if aim>=0:
				max_fixed_delta=maxf(max_fixed_delta,transform_delta(bone_poses[aim],initial_bones[aim]))
			var matrices: Array[Transform3D] = []
			for i in range(binds.size()):
				matrices.append(bone_poses[bind_bones[i]]*binds[i])
			var posed := PackedVector3Array()
			for v in range(vertices.size()):
				var point := matrices[slots[v]]*vertices[v]
				if not point.is_finite():
					fail(id + " nonfinite deformed vertex")
					return
				posed.append(point)
			if frame==0:
				initial=posed.duplicate()
			for v in range(posed.size()):
				var travel := posed[v].distance_to(initial[v])
				max_motion=maxf(max_motion,travel)
				max_rigid_error=maxf(max_rigid_error,absf(posed[v].distance_to(posed[anchors[slots[v]]])-lengths[v]))
				if frame==SAMPLES-1:
					max_seam=maxf(max_seam,travel)
		var static_idle: bool = fixed_root and clip_name=="Idle"
		if (static_idle and max_motion>EPS) or (not static_idle and max_motion<0.0001):
			fail(id + " unexpected static/moving clip " + clip_name)
			return
		if max_seam>EPS or max_rigid_error>EPS or max_root_drift>EPS or max_fixed_delta>EPS:
			fail(id + " seam/rigidity/root/aim " + clip_name + " " + str([max_seam,max_rigid_error,max_root_drift,max_fixed_delta]))
			return
		reports[clip_name]={"samples":SAMPLES,"duration_seconds":anim.length,"vertices":vertices.size(),"max_vertex_motion_mm":max_motion*1000,"vertex_seam_mm":max_seam*1000,"rigid_error_mm":max_rigid_error*1000,"horizontal_root_drift_mm":max_root_drift*1000,"fixed_transform_delta":max_fixed_delta,"static_idle":static_idle}
		player.stop()
	model.free()
	print("RS_LIBRARY_NATIVE_OK ",JSON.stringify({"family":id,"bones":family["joints"].size(),"clips":reports}))
	quit(0)
