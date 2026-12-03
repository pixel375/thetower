extends SceneTree
func _initialize() -> void:
	create_timer(25.0).timeout.connect(func(): _fail("Projectile probe timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory := OS.get_environment("TOWER_PROJECTILE_MODELS")
	for kind: String in ["arrow","cannonball","bullet","sniper-round","rocket","missile","mortar-shell","electrical-arc","laser-beam","railgun-projectile","poison-projectile","freezing-projectile","road-spikes","mechanical-trap"]:
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(directory.path_join("p5_"+kind+".glb"),state)!=OK:
			_fail("Import "+kind)
			return
		var model := doc.generate_scene(state) as Node3D
		if model==null:
			_fail("Root "+kind)
			return
		root.add_child(model)
		var meshes := model.find_children("*","MeshInstance3D",true,false)
		var anchor := model.find_child("selection_anchor",true,false) as Node3D
		if meshes.is_empty() or anchor==null or anchor.global_position.length()>.002 or not model.find_children("*","AnimationPlayer",true,false).is_empty():
			_fail("Structure "+kind)
			return
		for mesh: MeshInstance3D in meshes:
			for surface in range(mesh.mesh.get_surface_count()):
				var vertices: PackedVector3Array=mesh.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
				for v in vertices:
					var pt: Vector3=mesh.global_transform*v
					if absf(pt.x)>.502 or absf(pt.z)>.502 or pt.y<-.036 or pt.y>.651:
						_fail("Bounds "+kind+" "+str(pt))
						return
		print("P5_PROJECTILE_IMPORTED ",kind," meshes=",meshes.size())
		root.remove_child(model)
		model.free()
	print("P5_PROJECTILE_IMPORT_OK count=14")
	quit(0)
