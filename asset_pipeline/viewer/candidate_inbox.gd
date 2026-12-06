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

static func cache_path() -> String:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return ""
		cache=home.path_join("tower-build-cache")
	return cache

static func load_batch(cache_override: String = "") -> Array:
	var cache := cache_override if not cache_override.is_empty() else cache_path()
	if cache.is_empty():
		return []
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
		out.append({"id":gen,"title":m["id"]+" / "+String(m.get("origin","candidate"))+" / "+gen.left(8),"path":path,"clips":clips,"bake_fps":rate,"validation":{"family":m.get("family"),"origin":m.get("origin"),"source_sha256":m.get("source_sha256"),"sha256":m["sha256"],"generation":gen,"structural":m["structural"],"native":m["native"],"scope":m.get("scope"),"prototype_only":true,"runtime_approved":false,"visual_approval":false}})
	return out

# The completed engineering demonstrator is kept independent of user submissions.
static func pilot_file(folder: String, name: String, records: Dictionary) -> bool:
	var record: Variant = records.get(name)
	if not record is Dictionary:
		return false
	var path := folder.path_join(name)
	var f := FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()!=record.get("bytes"):
		return false
	f.close()
	return FileAccess.get_sha256(path)==record.get("sha256")

static func load_pilot() -> Array:
	var cache := cache_path()
	if cache.is_empty():
		return []
	var base := cache.path_join("rig-production-pilot")
	var pointer: Variant = read_json(base.path_join("current.json"))
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	if not pointer is Dictionary or pointer.get("schema")!=1:
		return []
	var gen: Variant = pointer.get("generation")
	var sha: Variant = pointer.get("manifest_sha256")
	if not gen is String or hex.search(gen)==null or not sha is String or hex.search(sha)==null:
		return rejected("pilot pointer")
	var folder := base.path_join("generations").path_join(gen)
	var manifest_path := folder.path_join("pilot-manifest.json")
	if not FileAccess.file_exists(manifest_path) or FileAccess.get_sha256(manifest_path)!=sha:
		return rejected("pilot manifest hash")
	var m: Variant = read_json(manifest_path)
	if not m is Dictionary or m.get("schema")!=1 or m.get("generation")!=gen or m.get("prototype_only")!=true or m.get("runtime_approved")!=false or m.get("visual_approval")!=false:
		return rejected("pilot manifest identity")
	var records: Variant = m.get("files")
	var cmp: Variant = m.get("comparison")
	if not records is Dictionary or not cmp is Dictionary:
		return rejected("pilot receipt")
	for name in ["turret.blend","turret.glb","turret-timing.glb","review-cache/rig-candidate-inbox/index.json"]:
		if not pilot_file(folder,name,records):
			return rejected("pilot file "+name)
	var rows := load_batch(folder.path_join("review-cache"))
	if rows.size()!=2:
		return rejected("pilot roster")
	var original_hash: String = records["turret.glb"]["sha256"]
	var corrected_hash: String = records["turret-timing.glb"]["sha256"]
	if original_hash==corrected_hash:
		return rejected("pilot duplicate bytes")
	var original: Dictionary = {}
	var corrected: Dictionary = {}
	for row in rows:
		var prefix := "review-cache/rig-candidate-inbox/generations/"+String(row["id"])+"/"
		if not pilot_file(folder,prefix+"manifest.json",records) or not pilot_file(folder,prefix+"model.glb",records):
			return rejected("pilot nested receipt")
		var v: Dictionary = row["validation"]
		if v.get("family")!="turret" or row["clips"]!=["Attack","Idle"]:
			return rejected("pilot family or clips")
		if v["sha256"]==original_hash and row["bake_fps"]==30 and v["source_sha256"]==null:
			original=row
		elif v["sha256"]==corrected_hash and row["bake_fps"]==60 and v["source_sha256"]==original_hash:
			corrected=row
	if original.is_empty() or corrected.is_empty():
		return rejected("pilot source linkage")
	for row in [original,corrected]:
		row["validation"]["pilot_generation"]=gen
		row["validation"]["pilot_comparison"]=cmp
		row["validation"]["pilot_native"]=m.get("native")
		row["validation"]["scope"]="Scripted engineering demonstrator, not P11 production art or actual Codex execution."
	original["title"]="Technical turret / Original"
	corrected["title"]="Technical turret / 2× Attack"
	return [original,corrected]
