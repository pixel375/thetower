extends SceneTree
func _initialize() -> void:
	call_deferred("_run")

func witness(path: String, fps: float) -> Dictionary:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path,state)!=OK:
		return {}
	var model := doc.generate_scene(state,fps) as Node3D
	if model==null:
		return {}
	root.add_child(model)
	var skeletons := model.find_children("*","Skeleton3D",true,false)
	var players := model.find_children("*","AnimationPlayer",true,false)
	if skeletons.size()!=1 or players.size()!=1:
		model.free()
		return {}
	var sk := skeletons[0] as Skeleton3D
	var player := players[0] as AnimationPlayer
	var result := {}
	for name in ["Idle","Attack"]:
		if not player.has_animation(name):
			model.free()
			return {}
		var anim := player.get_animation(name)
		anim.loop_mode=Animation.LOOP_NONE
		player.stop()
		sk.reset_bone_poses()
		player.play(name)
		var samples := []
		for i in range(65):
			player.seek(anim.length*float(i)/64.0,true)
			sk.force_update_all_bone_transforms()
			var poses := {}
			for b in range(sk.get_bone_count()):
				poses[String(sk.get_bone_name(b))]=sk.get_bone_pose(b)
			samples.append(poses)
		result[name]={"duration":anim.length,"samples":samples}
		player.stop()
	model.free()
	return result

func fail(message: String) -> void:
	push_error("RS_PILOT_COMPARE "+message)
	quit(1)

func _run() -> void:
	var original := witness(OS.get_environment("RS_PILOT_ORIGINAL"),30.0)
	var corrected := witness(OS.get_environment("RS_PILOT_CORRECTED"),60.0)
	if original.size()!=2 or corrected.size()!=2:
		fail("witness import")
		return
	var pos_error := 0.0
	var basis_error := 0.0
	for clip in ["Idle","Attack"]:
		var a: Dictionary = original[clip]
		var b: Dictionary = corrected[clip]
		var factor := 2.0 if clip=="Attack" else 1.0
		if absf(float(a.duration)/factor-float(b.duration))>0.001:
			fail("duration "+clip)
			return
		for i in range(65):
			var left: Dictionary = a.samples[i]
			var right: Dictionary = b.samples[i]
			if left.size()!=4 or right.size()!=4:
				fail("bone count")
				return
			for name in left:
				if not right.has(name):
					fail("bone roster")
					return
				var x: Transform3D = left[name]
				var y: Transform3D = right[name]
				if not x.is_finite() or not y.is_finite():
					fail("nonfinite pose")
					return
				pos_error=maxf(pos_error,x.origin.distance_to(y.origin))
				for axis in range(3):
					basis_error=maxf(basis_error,x.basis[axis].distance_to(y.basis[axis]))
	print("RS_PILOT_COMPARE_METRICS ",JSON.stringify({"position_mm":pos_error*1000,"basis_delta":basis_error,"samples_per_clip":65,"original_attack":original["Attack"]["duration"],"corrected_attack":corrected["Attack"]["duration"]}))
	if pos_error>0.0001 or basis_error>0.001:
		fail("pose equivalence")
		return
	print("RS_PILOT_COMPARE_OK")
	quit(0)
