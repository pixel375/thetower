extends SceneTree
# Actual textured Scout: CPU linear-blend skin audit, not GPU/visual approval.
const N := 129
const LEGS := ["front_l_ankle","front_r_ankle","rear_l_ankle","rear_r_ankle"]
var vertices := PackedVector3Array()
var slots: Array[PackedInt32Array] = []
var weights: Array[PackedFloat32Array] = []
var bind_bones: Array[int] = []
var binds: Array[Transform3D] = []
var foot_vertices := {}
var rest_world := PackedVector3Array()

func _initialize() -> void:
	call_deferred("_run")

func fail(message: String) -> void:
	push_error("P11_DEFORMATION_FAIL "+message)
	quit(1)

func normalized_name(value: String) -> String:
	return value.to_lower().replace(".","_").replace("-","_")

func deformed(sk: Skeleton3D) -> PackedVector3Array:
	var matrices: Array[Transform3D] = []
	for i in range(binds.size()):
		matrices.append(sk.global_transform*sk.get_bone_global_pose(bind_bones[i])*binds[i])
	var out := PackedVector3Array()
	out.resize(vertices.size())
	for i in range(vertices.size()):
		var point := Vector3.ZERO
		for k in range(slots[i].size()):
			if weights[i][k]>0.0:
				point+=(matrices[slots[i][k]]*vertices[i])*weights[i][k]
		out[i]=point
	return out

func _run() -> void:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(OS.get_environment("P11_DEFORMATION_GLB"),state)!=OK:
		fail("GLB import")
		return
	var model := doc.generate_scene(state,30.0) as Node3D
	if model==null:
		fail("scene")
		return
	root.add_child(model)
	var sks := model.find_children("*","Skeleton3D",true,false)
	var ms := model.find_children("*","MeshInstance3D",true,false)
	var ps := model.find_children("*","AnimationPlayer",true,false)
	if sks.size()!=1 or ms.size()!=1 or ps.size()!=1:
		fail("Scout scene contract")
		return
	var sk := sks[0] as Skeleton3D
	var mesh := ms[0] as MeshInstance3D
	var player := ps[0] as AnimationPlayer
	var skin := mesh.skin
	if sk.get_bone_count()!=13 or skin==null or mesh.get_node_or_null(mesh.skeleton)!=sk or skin.get_bind_count()!=13:
		fail("Scout skin contract")
		return
	for i in range(skin.get_bind_count()):
		var name := skin.get_bind_name(i)
		var bone := sk.find_bone(name) if not String(name).is_empty() else skin.get_bind_bone(i)
		var pose := skin.get_bind_pose(i)
		if bone<0 or bone>=13 or bone in bind_bones or not pose.is_finite():
			fail("skin bind")
			return
		bind_bones.append(bone)
		binds.append(pose)
	var leg_members := {}
	for leg in LEGS:
		leg_members[leg]=[]
	var triangles := 0
	for surface in range(mesh.mesh.get_surface_count()):
		var arr := mesh.mesh.surface_get_arrays(surface)
		var vs: PackedVector3Array = arr[Mesh.ARRAY_VERTEX]
		var js: PackedInt32Array = arr[Mesh.ARRAY_BONES]
		var ws: PackedFloat32Array = arr[Mesh.ARRAY_WEIGHTS]
		var ids: PackedInt32Array = arr[Mesh.ARRAY_INDEX]
		triangles+=int((ids.size() if not ids.is_empty() else vs.size())/3.0)
		if vs.is_empty() or js.size()!=ws.size() or js.size()%vs.size()!=0:
			fail("vertex array")
			return
		var stride := int(js.size()/float(vs.size()))
		if stride not in [4,8]:
			fail("weight stride")
			return
		for i in range(vs.size()):
			var ix := PackedInt32Array()
			var wts := PackedFloat32Array()
			var sum := 0.0
			var dominant := -1
			var max_weight := 0.0
			for k in range(stride):
				var w := ws[i*stride+k]
				var j := js[i*stride+k]
				if not is_finite(w) or w<0 or w>1.00001 or (w>0 and (j<0 or j>=binds.size())):
					fail("invalid influence")
					return
				sum+=w
				if w>0:
					ix.append(j)
					wts.append(w)
				if w>max_weight:
					max_weight=w
					dominant=j
			if not vs[i].is_finite() or absf(sum-1)>0.001 or dominant<0:
				fail("vertex or normalized weights")
				return
			var bone_name := normalized_name(String(sk.get_bone_name(bind_bones[dominant])))
			if max_weight>=0.5 and leg_members.has(bone_name):
				leg_members[bone_name].append(vertices.size())
			vertices.append(vs[i])
			slots.append(ix)
			weights.append(wts)
			rest_world.append(mesh.global_transform*vs[i])
	if triangles!=6000 or vertices.size()>50000:
		fail("Scout triangle/vertex limit")
		return
	player.stop()
	sk.reset_bone_poses()
	sk.force_update_all_bone_transforms()
	var rest := deformed(sk)
	var bind_error := 0.0
	for i in range(rest.size()):
		if not rest[i].is_finite():
			fail("nonfinite rest vertex")
			return
		bind_error=maxf(bind_error,rest[i].distance_to(rest_world[i]))
	print("P11_DEFORMATION_BIND_MM ",bind_error*1000.0)
	if bind_error>0.003:
		fail("rest bind reconstruction exceeds 3 mm")
		return
	# Fixed rest-sole proxy: ankle-dominant vertices within 5 mm of each
	# ankle group's lowest reconstructed rest point. Not a collision sole.
	for leg in LEGS:
		var members: Array = leg_members[leg]
		if members.is_empty():
			fail("missing ankle-dominant vertices "+leg)
			return
		var low := INF
		for i in members:
			low=minf(low,rest[i].y)
		var chosen := PackedInt32Array()
		for i in members:
			if rest[i].y<=low+0.005:
				chosen.append(i)
		foot_vertices[leg]=chosen
	var reports := {}
	for clip_name in ["Idle","Move"]:
		if not player.has_animation(clip_name):
			fail("missing clip")
			return
		var anim := player.get_animation(clip_name)
		anim.loop_mode=Animation.LOOP_NONE
		player.stop()
		sk.reset_bone_poses()
		player.play(clip_name)
		var lower := Vector3(INF,INF,INF)
		var upper := Vector3(-INF,-INF,-INF)
		var first := PackedVector3Array()
		var seam := 0.0
		var ground_frames := 0
		var feet := {}
		for leg in LEGS:
			feet[leg]={"sole_proxy_vertices":foot_vertices[leg].size(),"min_y_mm":INF,"max_y_mm":-INF,"near_ground_frames":0,"min_z_mm":INF,"max_z_mm":-INF}
		for frame in range(N):
			player.seek(anim.length*float(frame)/float(N-1),true)
			sk.force_update_all_bone_transforms()
			var pose := deformed(sk)
			if frame==0:
				first=pose.duplicate()
			var frame_low := INF
			for i in range(pose.size()):
				var v := pose[i]
				if not v.is_finite():
					fail("nonfinite deformed vertex")
					return
				lower=lower.min(v)
				upper=upper.max(v)
				frame_low=minf(frame_low,v.y)
				if frame==N-1:
					seam=maxf(seam,v.distance_to(first[i]))
			if frame_low< -0.003:
				ground_frames+=1
			for leg in LEGS:
				var ids: PackedInt32Array = foot_vertices[leg]
				var y := INF
				var center := Vector3.ZERO
				for i in ids:
					y=minf(y,pose[i].y)
					center+=pose[i]
				center/=float(ids.size())
				var row: Dictionary = feet[leg]
				row["min_y_mm"]=minf(row["min_y_mm"],y*1000.0)
				row["max_y_mm"]=maxf(row["max_y_mm"],y*1000.0)
				row["min_z_mm"]=minf(row["min_z_mm"],center.z*1000.0)
				row["max_z_mm"]=maxf(row["max_z_mm"],center.z*1000.0)
				if absf(y)<=0.003:
					row["near_ground_frames"]+=1
		for leg in LEGS:
			var row: Dictionary = feet[leg]
			row["fore_aft_range_mm"]=float(row["max_z_mm"])-float(row["min_z_mm"])
		reports[clip_name]={"samples":N,"duration_seconds":anim.length,"min_xyz_m":[lower.x,lower.y,lower.z],"max_xyz_m":[upper.x,upper.y,upper.z],"vertex_loop_seam_mm":seam*1000.0,"frames_below_ground_3mm":ground_frames,"feet":feet,"within_provisional_envelope":lower.x>=-0.364 and upper.x<=0.364 and lower.z>=-0.364 and upper.z<=0.364 and lower.y>=-0.003 and upper.y<=0.724}
		player.stop()
	model.free()
	print("P11_DEFORMATION_OK ",JSON.stringify({"vertices":vertices.size(),"triangles":triangles,"rest_bind_error_mm":bind_error*1000.0,"clips":reports}))
	quit(0)
