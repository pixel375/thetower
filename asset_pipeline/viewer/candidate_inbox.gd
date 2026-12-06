extends RefCounted
const MAX_GLB := 32*1024*1024
static func read_json(path: String) -> Variant:
	var f := FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()>2*1024*1024:
		return null
	var d: Variant = JSON.parse_string(f.get_as_text())
	f.close()
	return d

# JSON numbers can arrive as floats. Validate exact values before converting.
static func bake_rate(value: Variant) -> int:
	if not (value is int or value is float):
		return 0
	var rate := float(value)
	if not is_finite(rate) or (rate!=30.0 and rate!=60.0 and rate!=120.0):
		return 0
	return int(rate)

static func rejected(reason: String) -> Array:
	print("RS_INBOX_REJECTED ",reason)
	return []

static func load_batch() -> Array:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return []
		cache=home.path_join("tower-build-cache")
	var root := cache.path_join("rig-candidate-inbox")
	var index_path := root.path_join("index.json")
	if not FileAccess.file_exists(index_path):
		return []
	var index: Variant = read_json(index_path)
	if not index is Dictionary or index.get("schema")!=1 or not index.get("entries") is Array or index["entries"].size()>32:
		return rejected("index schema or entry count")
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var out: Array = []
	var seen := {}
	for entry in index["entries"]:
		if not entry is Dictionary:
			return rejected("entry type")
		var gen: Variant = entry.get("generation")
		var sha: Variant = entry.get("manifest_sha256")
		if not gen is String or hex.search(gen)==null or seen.has(gen) or not sha is String or hex.search(sha)==null:
			return rejected("entry identity")
		seen[gen]=true
		var folder := root.path_join("generations").path_join(gen)
		var manifest_path := folder.path_join("manifest.json")
		if not FileAccess.file_exists(manifest_path) or FileAccess.get_sha256(manifest_path)!=sha:
			return rejected("manifest hash")
		var m: Variant = read_json(manifest_path)
		if not m is Dictionary or m.get("schema")!=1 or m.get("generation")!=gen or m.get("prototype_only")!=true or m.get("runtime_approved")!=false or m.get("visual_approval")!=false:
			return rejected("manifest identity or approval flags")
		if not m.get("structural") is Dictionary or m["structural"].get("pass")!=true or not m.get("native") is Dictionary or not m.get("stats") is Dictionary:
			return rejected("validation receipt")
		var clips: Variant = m["stats"].get("clips")
		var native_clips: Variant = m["native"].get("clips")
		var rate := bake_rate(m.get("bake_fps"))
		if rate==0 or bake_rate(m["native"].get("bake_fps"))!=rate:
			return rejected("bake FPS")
		if not clips is Array or clips.is_empty() or not native_clips is Dictionary or native_clips.size()!=clips.size():
			return rejected("clip roster")
		for c in clips:
			if not c is String or not native_clips.has(c):
				return rejected("clip identity")
		var path := folder.path_join("model.glb")
		var f := FileAccess.open(path,FileAccess.READ)
		if f==null or f.get_length()<28 or f.get_length()>MAX_GLB or f.get_length()!=m.get("bytes"):
			return rejected("model size")
		f.close()
		if not m.get("sha256") is String or hex.search(m["sha256"])==null or FileAccess.get_sha256(path)!=m["sha256"] or not m.get("id") is String:
			return rejected("model hash or identity")
		out.append({"id":gen,"title":m["id"]+" / "+String(m.get("origin","candidate"))+" / "+gen.left(8),"path":path,"clips":clips,"bake_fps":rate})
	return out
