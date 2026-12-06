extends SceneTree
func _initialize() -> void:
	call_deferred("_run")

func fail(message: String) -> void:
	push_error("RS_INTAKE "+message)
	quit(1)

func _run() -> void:
	var fps := OS.get_environment("RS_INTAKE_FPS").to_int()
	var expected: Variant = JSON.parse_string(OS.get_environment("RS_INTAKE_CLIPS"))
	if not expected is Array or fps not in [30,60,120]:
		fail("configuration")
		return
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(OS.get_environment("RS_INTAKE_GLB"),state)!=OK:
		fail("import")
		return
	var model := doc.generate_scene(state,float(fps)) as Node3D
	if model==null:
		fail("scene")
		return
	root.add_child(model)
	var skeletons := model.find_children("*","Skeleton3D",true,false)
	var meshes := model.find_children("*","MeshInstance3D",true,false)
	var players := model.find_children("*","AnimationPlayer",true,false)
	if skeletons.size()!=1 or meshes.is_empty() or players.size()!=1 or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
		fail("scene structure")
		return
	var sk := skeletons[0] as Skeleton3D
	var player := players[0] as AnimationPlayer
	var bound := 0
	for mesh: MeshInstance3D in meshes:
		if mesh.skin!=null and mesh.get_node_or_null(mesh.skeleton)==sk:
			bound+=1
	if bound==0 or sk.get_bone_count()<1 or sk.get_bone_count()>512:
		fail("missing skin or bone limit")
		return
	var names: Array = []
	for name in player.get_animation_list():
		if name!="RESET":
			names.append(String(name))
	names.sort()
	if names!=expected:
		fail("clip roster "+str(names))
		return
	var clips := {}
	for name: String in names:
		var anim := player.get_animation(name)
		if not is_finite(anim.length) or anim.length<=0 or anim.length>120:
			fail("clip duration "+name)
			return
		anim.loop_mode=Animation.LOOP_NONE
		player.stop()
		sk.reset_bone_poses()
		player.play(name)
		var initial: Array[Transform3D] = []
		var delta := 0.0
		for i in range(33):
			player.seek(anim.length*float(i)/32.0,true)
			sk.force_update_all_bone_transforms()
			for b in range(sk.get_bone_count()):
				var pose := sk.get_bone_pose(b)
				if not pose.is_finite():
					fail("nonfinite pose")
					return
				if i==0:
					initial.append(pose)
				else:
					delta=maxf(delta,pose.origin.distance_to(initial[b].origin))
					for axis in range(3):
						delta=maxf(delta,pose.basis[axis].distance_to(initial[b].basis[axis]))
		clips[name]={"duration_seconds":anim.length,"samples":33,"max_local_transform_delta":delta}
		player.stop()
	model.free()
	print("RS_INTAKE_NATIVE_OK ",JSON.stringify({"clips":clips,"bake_fps":fps,"bound_meshes":bound}))
	quit(0)
