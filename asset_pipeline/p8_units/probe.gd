extends SceneTree
func _initialize() -> void:
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	print("P8_UNITS_PROBE_START")
	var directory:=OS.get_environment("TOWER_REF_MODELS")
	var sizes:={"scout":.72,"guard":1.0,"mini-guardian":1.28,"final-guardian":1.55,"winged-scout":.74,"swift-flier":.68,"starter-commander":1.1}
	for id:String in sizes:
		var commander:bool=id=="starter-commander"
		var flying:bool=id in ["winged-scout","swift-flier"]
		var nominal:float=sizes[id]
		var width:float=nominal*2.4 if flying else nominal
		var height:float=1.45 if commander else nominal
		var filename:String="p8_"+id+".glb"
		print("P8_UNITS_PROBE_MODEL ",filename)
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
		var selection:=model.find_child("selection_anchor",true,false) as Node3D
		var aim:=model.find_child("aim_pivot",true,false) as Node3D
		var muzzle:=model.find_child("muzzle_01",true,false) as Node3D
		var motion:=model.find_child("recoil_slide" if commander else "motion_pivot",true,false) as Node3D
		if selection==null or selection.global_position.length()>.002 or motion==null:
			_fail("sockets "+filename)
			return
		if commander and (aim==null or muzzle==null or not aim.is_ancestor_of(muzzle) or muzzle.global_position.z>=-.2):
			_fail("commander aiming sockets")
			return
		if not commander and model.find_child("effect_anchor",true,false)==null:
			_fail("enemy effect anchor "+filename)
			return
		var meshes:=model.find_children("*","MeshInstance3D",true,false)
		if meshes.is_empty() or not model.find_children("*","Camera3D",true,false).is_empty() or not model.find_children("*","Light3D",true,false).is_empty():
			_fail("render contents "+filename)
			return
		var required:Array[String]=["Idle","Move"]
		if commander:
			required[1]="Attack"
		var angles:Array[int]=[0]
		if commander:
			angles.assign([0,45,90,135,180,225,270,315])
		var player:AnimationPlayer
		for p:AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
			if p.has_animation(required[0]) and p.has_animation(required[1]):
				player=p
				break
		if player==null:
			_fail("clips "+filename)
			return
		var fixed:={}
		if commander:
			for mesh:MeshInstance3D in meshes:
				if not aim.is_ancestor_of(mesh):fixed[mesh]=mesh.global_transform
			if fixed.is_empty():
				_fail("no fixed commander structure")
				return
		# Cache local vertices once. Animation moves nodes, not mesh surfaces.
		# This retains exactly the same vertex-level fallback and sampling.
		var vertices:={}
		for mesh:MeshInstance3D in meshes:
			var points:=PackedVector3Array()
			for surface in range(mesh.mesh.get_surface_count()):
				var local_vertices:PackedVector3Array=mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
				points.append_array(local_vertices)
			if points.is_empty():
				_fail("empty vertex surface "+filename)
				return
			vertices[mesh]=points
		for clip_name:String in required:
			print("P8_UNITS_PROBE_CLIP ",filename," ",clip_name)
			player.play(clip_name)
			player.seek(0,true)
			var rest:=motion.transform
			var moving:=false
			var clip:=player.get_animation(clip_name)
			for frame in range(61):
				player.seek(clip.length*float(frame)/60.0,true)
				moving=moving or not motion.transform.is_equal_approx(rest)
				for degrees:int in angles:
					if commander:aim.rotation.y=deg_to_rad(float(degrees))
					for mesh:MeshInstance3D in meshes:
						if fixed.has(mesh) and not mesh.global_transform.is_equal_approx(fixed[mesh]):
							_fail("commander base moved")
							return
						var a:AABB=mesh.global_transform*mesh.get_aabb()
						if not a.position.is_finite() or not a.end.is_finite() or a.position.y<(-.028 if flying else -.003) or a.end.y>height+.004 or maxf(absf(a.position.x),absf(a.end.x))>width*.5+.004 or maxf(absf(a.position.z),absf(a.end.z))>width*.5+.004:
							# AABB may be conservative on rotating parts; check actual vertices.
							var verts:PackedVector3Array=vertices[mesh]
							var transform:Transform3D=mesh.global_transform
							for v in verts:
								var point:Vector3=transform*v
								if not point.is_finite() or point.y<(-.028 if flying else -.003) or point.y>height+.004 or absf(point.x)>width*.5+.004 or absf(point.z)>width*.5+.004:
									_fail("animated envelope "+filename+" "+clip_name+" "+str(point))
									return
					if commander:aim.rotation.y=0
			if not moving or not motion.transform.is_equal_approx(rest):
				_fail("motion or seam "+filename+" "+clip_name)
				return
			print("P8_UNITS_STATE_OK ",filename," ",clip_name)
		root.remove_child(model)
		model.free()
		print("P8_UNITS_IMPORTED ",filename)
	print("P8_UNITS_IMPORT_OK count=7")
	quit(0)
