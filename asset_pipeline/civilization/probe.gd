extends SceneTree
func _initialize() -> void:
	create_timer(65.0).timeout.connect(func(): _fail("World probe timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var folder := OS.get_environment("TOWER_CIVILIZATION_MODELS")
	var ids := ["hq-t2","hq-t3","hq-t4","basic-generator","oil-power-plant","solar-panel-station","wind-turbine","hydroelectric-power-plant","fusion-reactor"]
	for index in range(ids.size()):
		var id: String=ids[index]
		var hq := id.begins_with("hq-")
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(folder.path_join("p4_"+id+".glb"),state)!=OK:
			_fail("Import "+id)
			return
		var model := doc.generate_scene(state) as Node3D
		if model==null:
			_fail("Root "+id)
			return
		root.add_child(model)
		var pivot := model.find_child("work_control",true,false) as Node3D
		var anchor := model.find_child("selection_anchor",true,false) as Node3D
		var socket := model.find_child("entry_anchor",true,false) as Node3D
		var players := model.find_children("*","AnimationPlayer",true,false)
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		if pivot==null or anchor==null or socket==null or anchor.global_position.length()>.002 or players.size()!=1 or meshes.is_empty():
			_fail("Structure "+id)
			return
		var p: AnimationPlayer=players[0]
		var points: Array=[]
		for mesh: MeshInstance3D in meshes:
			var v := PackedVector3Array()
			for i in range(mesh.mesh.get_surface_count()):
				v.append_array(mesh.mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX])
			points.append(v)
		var expected := ["Idle"] if hq else ["Idle","Work","Blocked"]
		for clip: String in expected:
			if not p.has_animation(clip):
				_fail("Missing clip "+id+" "+clip)
				return
			p.play(clip);p.seek(0,true)
			var rest := pivot.quaternion
			var motion := 0.0
			for frame in range(25):
				p.seek(p.get_animation(clip).length*frame/24.0,true)
				motion=maxf(motion,rest.angle_to(pivot.quaternion))
				for i in range(meshes.size()):
					var mesh: MeshInstance3D=meshes[i]
					var xf := mesh.global_transform
					for v: Vector3 in points[i]:
						var pt: Vector3=xf*v
						if absf(pt.x)>(1.001 if hq else .501) or absf(pt.z)>(1.001 if hq else .501) or pt.y<-.002 or pt.y>(2.901 if hq else 1.351):
							_fail("Envelope "+id+" "+clip+" "+str(pt))
							return
			if motion<.01 or rest.angle_to(pivot.quaternion)>.02:
				_fail("Motion/seam "+id+" "+clip)
				return
			print("P4_CIVILIZATION_CLIP_OK ",id," ",clip," motion=",motion)
		root.remove_child(model);model.free()
	print("P4_CIVILIZATION_IMPORT_OK count=9")
	quit(0)
