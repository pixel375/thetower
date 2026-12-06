extends SceneTree

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	var root := OS.get_environment("P11_PROBE_ROOT")
	for target in [3000,6000,12000]:
		var path := root.path_join(str(target)).path_join("scout.glb")
		var doc := GLTFDocument.new()
		var state := GLTFState.new()
		if doc.append_from_file(path,state)!=OK:
			push_error("P11 import failed "+path)
			quit(1)
			return
		var node := doc.generate_scene(state)
		if node==null:
			push_error("P11 scene missing")
			quit(1)
			return
		var meshes := node.find_children("*","MeshInstance3D",true,false)
		if node is MeshInstance3D:
			meshes.push_front(node)
		var tris := 0
		var textured := false
		for mesh: MeshInstance3D in meshes:
			for i in range(mesh.mesh.get_surface_count()):
				var arrays := mesh.mesh.surface_get_arrays(i)
				var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
				var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
				tris += int((indices.size() if not indices.is_empty() else vertices.size())/3.0)
				var mat := mesh.mesh.surface_get_material(i) as StandardMaterial3D
				if mat!=null and mat.albedo_texture!=null and mat.normal_enabled and mat.normal_texture!=null:
					textured=true
		node.free()
		if meshes.size()!=1 or not textured or tris<target*.85 or tris>target*1.02:
			push_error("P11 native geometry/material check failed "+str(target)+" tris="+str(tris))
			quit(1)
			return
		print("P11_NATIVE_STATIC_OK target=",target," tris=",tris)
	print("P11_STATIC_IMPORT_OK count=3")
	quit()
