extends SceneTree
# Compare original and LOD imported geometry, clips and animated envelopes.
func _initialize() -> void:
	create_timer(65.0).timeout.connect(func(): _fail("LOD watchdog"))
	call_deferred("_run")

func _fail(message: String) -> void:
	push_error(message)
	quit(1)

func _load(path: String) -> Node3D:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path,state)!=OK:return null
	return doc.generate_scene(state) as Node3D

func _bounds(model: Node3D) -> AABB:
	var result := AABB()
	var first := true
	for m: MeshInstance3D in model.find_children("*","MeshInstance3D",true,false):
		var box: AABB=m.global_transform*m.get_aabb()
		if first:result=box;first=false
		else:result=result.merge(box)
	return result

func _near(a: AABB,b: AABB) -> bool:
	var tolerance := maxf(.035,a.size.length()*.065)
	return a.position.distance_to(b.position)<=tolerance and a.end.distance_to(b.end)<=tolerance

func _run() -> void:
	var folder := OS.get_environment("TOWER_LOD_BATCH")
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	var manifest: Variant=JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("manifest.json")))
	if not manifest is Dictionary:
		_fail("Manifest")
		return
	var checked := 0
	for entry: Dictionary in manifest.models:
		var source: Dictionary=entry.source
		var original := _load(cache.path_join(source.catalog).path_join("generations").path_join(source.generation).path_join("models").path_join(entry.asset+".glb"))
		var lod := _load(folder.path_join("models").path_join(entry.file))
		if original==null or lod==null:
			_fail("Import "+entry.file)
			return
		root.add_child(original)
		root.add_child(lod)
		var am := original.find_children("*","MeshInstance3D",true,false)
		var bm := lod.find_children("*","MeshInstance3D",true,false)
		var ap := original.find_children("*","AnimationPlayer",true,false)
		var bp := lod.find_children("*","AnimationPlayer",true,false)
		if am.size()!=bm.size() or ap.size()!=bp.size() or not _near(_bounds(original),_bounds(lod)):
			_fail("Model parity "+entry.file)
			return
		for i in range(ap.size()):
			var a: AnimationPlayer=ap[i]
			var b: AnimationPlayer=bp[i]
			if a.get_animation_list()!=b.get_animation_list():
				_fail("Clip parity "+entry.file)
				return
			for clip in a.get_animation_list():
				var length: float=a.get_animation(clip).length
				if absf(length-b.get_animation(clip).length)>.0001:
					_fail("Clip duration "+entry.file)
					return
				a.play(clip);b.play(clip)
				for frame in range(11):
					var t := length*frame/10.0
					a.seek(t,true);b.seek(t,true)
					if not _near(_bounds(original),_bounds(lod)):
						_fail("Animated bounds "+entry.file+" "+clip)
						return
		root.remove_child(original);original.free()
		root.remove_child(lod);lod.free()
		checked+=1
		print("LOD_IMPORTED ",entry.file)
	print("LOD_IMPORT_OK count=",checked)
	quit(0 if checked==12 else 1)
