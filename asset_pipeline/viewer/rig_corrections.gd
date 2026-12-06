extends RefCounted
const MAX_GLB := 32*1024*1024

static func read_json(path: String) -> Variant:
	var f := FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()>2*1024*1024:
		return null
	var d: Variant = JSON.parse_string(f.get_as_text())
	f.close()
	return d

static func load_batch(original_rows: Array) -> Array:
	var baseline: Dictionary = {}
	for row in original_rows:
		if row["id"]=="scout-r2":
			baseline=row
	if baseline.is_empty():
		return []
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return []
		cache=home.path_join("tower-build-cache")
	var base := cache.path_join("rig-studio-build")
	var pointer: Variant = read_json(base.path_join("current.json"))
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	if not pointer is Dictionary or pointer.get("schema")!=1:
		return []
	var gen: Variant = pointer.get("generation")
	var sha: Variant = pointer.get("manifest_sha256")
	if not gen is String or hex.search(gen)==null or not sha is String or hex.search(sha)==null:
		return []
	var folder := base.path_join("generations").path_join(gen)
	var manifest_path := folder.path_join("manifest.json")
	if not FileAccess.file_exists(manifest_path) or FileAccess.get_sha256(manifest_path)!=sha:
		return []
	var m: Variant = read_json(manifest_path)
	if not m is Dictionary or m.get("schema")!=1 or m.get("generation")!=gen or m.get("prototype_only")!=true:
		return []
	if m.get("review_source_sha256")!=FileAccess.get_sha256(baseline["path"]):
		return []
	var native: Variant = m.get("native_candidate")
	var files: Variant = m.get("review_files")
	if not native is Dictionary or not files is Dictionary or not native.get("correction_validation") is Dictionary:
		return []
	var out: Array = [baseline]
	var receipts: Dictionary = native["correction_validation"]
	for kind in ["pivot","timing","motion"]:
		var receipt: Variant = native.get("pivot_validation") if kind=="pivot" else receipts.get(kind)
		var filename: String = kind+".glb"
		var info: Variant = files.get(filename)
		if not receipt is Dictionary or not info is Dictionary:
			return []
		var rate := 60 if kind=="timing" else 30
		if kind!="pivot":
			var cmp: Variant = receipt.get("comparison")
			if not cmp is Dictionary or cmp.get("passes_pose_gate")!=true or receipt.get("import_bake_fps")!=rate:
				return []
		var path := folder.path_join("review").path_join(filename)
		var f := FileAccess.open(path,FileAccess.READ)
		if f==null or f.get_length()<20 or f.get_length()>MAX_GLB or f.get_length()!=receipt.get("bytes"):
			return []
		f.close()
		var hash_value: Variant = receipt.get("sha256")
		if not hash_value is String or hex.search(hash_value)==null or FileAccess.get_sha256(path)!=hash_value or info.get("sha256")!=hash_value or info.get("bytes")!=receipt.get("bytes"):
			return []
		out.append({"id":"scout-"+kind,"title":"Scout / "+kind.capitalize()+" correction (preview)","path":path,"clips":["Idle","Move"],"bake_fps":rate})
	return out
