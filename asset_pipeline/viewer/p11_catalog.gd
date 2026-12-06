extends RefCounted
const MAX_GLB := 32*1024*1024
static func _json(path: String) -> Variant:
	var file := FileAccess.open(path,FileAccess.READ)
	if file==null or file.get_length()>1048576:
		return null
	var value: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	return value

static func load_batch() -> Array:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return []
		cache = home.path_join("tower-build-cache")
	var root := cache.path_join("p11-studio-catalog")
	var pointer: Variant = _json(root.path_join("current.json"))
	if not pointer is Dictionary or pointer.get("schema")!=1:
		return []
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var gen: Variant = pointer.get("generation")
	var sha: Variant = pointer.get("manifest_sha256")
	if not gen is String or hex.search(gen)==null or not sha is String or hex.search(sha)==null:
		return []
	var folder: String = root.path_join("generations").path_join(gen)
	var path := folder.path_join("manifest.json")
	if not FileAccess.file_exists(path) or FileAccess.get_sha256(path)!=sha:
		return []
	var manifest: Variant = _json(path)
	if not manifest is Dictionary or manifest.get("generation")!=gen or manifest.get("schema")!=1 or manifest.get("prototype_only")!=true:
		return []
	var models: Variant = manifest.get("models")
	if not models is Array or models.size()>64:
		return []
	var rows: Array = []
	var seen := {}
	var id_pattern := RegEx.new()
	id_pattern.compile("^[a-z0-9][a-z0-9_-]{0,63}$")
	for row in models:
		if not row is Dictionary:
			return []
		var id: Variant = row.get("id")
		var title: Variant = row.get("title")
		var hash_value: Variant = row.get("sha256")
		var clips: Variant = row.get("clips")
		if not id is String or id_pattern.search(id)==null or seen.has(id) or not title is String or not title.begins_with("P11 / ") or not hash_value is String or hex.search(hash_value)==null or not clips is Array:
			return []
		for clip in clips:
			if not clip is String or clip.is_empty():
				return []
		if row.get("file")!="models/"+id+".glb":
			return []
		var model_path := folder.path_join("models").path_join(id+".glb")
		var file := FileAccess.open(model_path,FileAccess.READ)
		if file==null or file.get_length()<20 or file.get_length()>MAX_GLB or file.get_length()!=row.get("bytes"):
			return []
		file.close()
		if FileAccess.get_sha256(model_path)!=hash_value:
			return []
		seen[id]=true
		rows.append({"id":id,"title":title,"path":model_path,"clips":clips})
	return rows
