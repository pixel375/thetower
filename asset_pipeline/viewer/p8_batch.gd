extends RefCounted
# Exact reviewed P8 generations, no dependency on mutable current pointers.
# Atomic all-or-nothing batch, no writes to game or user files.
const PINS = [["p8-starter-catalog","9d34f686b99ad286034dbd871d1837d81f9337e681e5c2dd84770d37e6a569ce",["starter_A","starter_B"],"tower"],["p8-tower-family-catalog","9965a3193a831a63cfeece516b8bd998beda398c8e5e26d0bb56bd9b107e1a08",["heavy-ballista","slowing-tower","anti-air-tower"],"tower"],["p8-environment-catalog","c007441952091f564e74580d924b20dd14f8c11ab22f36ea31a800f0e2345979",["entrance","rock","border"],"environment"],["p8-landmark-catalog","2c8068c81c754c7ada3b9614c21d2d585df7df5f21b42f9dbba457e2e95d602f",["hq","hq-t2","hq-t3","hq-t4","tower-research","commanders"],"settlement"],["p8-industry-catalog","02ec13ff7eb15819538c761658cdc10bae78878b0d8252afa94ef7ee22332c69",["lumber","quarry","copper-mine","iron-mine","coal-mine","oil-pump","workshop","stone-processing-plant"],"settlement"],["p8-power-catalog","038776ca4ef7dcf7a4f0265ae1e1a15fae26d797ad5a354c3b9de8d5be50d494",["raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station"],"settlement"],["p8-unit-catalog","5b0f8e6a8363997b1b8709a9a6a9188241c2a9d410b627c768348648a25a6d7e",["scout","guard","mini-guardian","final-guardian","winged-scout","swift-flier","starter-commander"],"enemy"]]
const COUNT = 38
const MAX_GLB = 32 * 1024 * 1024

static func load_batch() -> Array:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return []
		cache = home.path_join("tower-build-cache")
	var rows: Array = []
	var seen := {}
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	for pin in PINS:
		var gen: String = cache.path_join(pin[0]).path_join("generations").path_join(pin[1])
		var file := FileAccess.open(gen.path_join("manifest.json"), FileAccess.READ)
		if file == null or file.get_length() > 1048576:
			return []
		var manifest: Variant = JSON.parse_string(file.get_as_text())
		file.close()
		if not manifest is Dictionary or manifest.get("schema") != 1 or manifest.get("generation") != pin[1]:
			return []
		var entries: Variant = manifest.get("models")
		if not entries is Array or entries.size() != pin[2].size():
			return []
		for i in range(entries.size()):
			var entry: Variant = entries[i]
			var id: String = pin[2][i]
			var filename := "p8_" + id + ".glb"
			if not entry is Dictionary or entry.get("file") != filename or seen.has(id):
				return []
			var sha: Variant = entry.get("sha256")
			var clips: Variant = entry.get("animations")
			if not sha is String or hex.search(sha) == null or not clips is Array:
				return []
			for clip in clips:
				if not clip is String:
					return []
			var path := gen.path_join("models").path_join(filename)
			var model := FileAccess.open(path, FileAccess.READ)
			if model == null or model.get_length() < 20 or model.get_length() > MAX_GLB or model.get_length() != entry.get("bytes"):
				return []
			model.close()
			if FileAccess.get_sha256(path) != sha:
				return []
			seen[id] = true
			var title := id.replace("-"," ").capitalize()
			if id == "starter_A":
				title = "Starter A - Open timber"
			elif id == "starter_B":
				title = "Starter B - Masonry"
			rows.append({"id":id,"path":path,"title":"P8 / "+str(pin[3]).capitalize()+" / "+title,"clips":clips,"sha256":sha})
	if rows.size() != COUNT:
		return []
	return rows
